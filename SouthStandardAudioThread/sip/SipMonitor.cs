using PacketDotNet;
using SharpPcap;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace SouthStandardAudioThread.sip
{
    /// <summary>
    /// SIP 信令监听器 — 在本地网卡抓包，检测 INVITE/BYE 触发通话开始/结束事件。
    /// Win7/Win10/Win11 兼容，需要安装 Npcap 驱动。
    /// </summary>
    public class SipMonitor : IDisposable
    {
        public event Action<string>? CallStarted; // 参数: Call-ID
        public event Action<string>? CallEnded;   // 参数: Call-ID

        private readonly HashSet<string> _activeCallIds = new HashSet<string>();
        private readonly List<ICaptureDevice> _devices = new List<ICaptureDevice>();
        private int _sipPacketCount;
        private Thread? _captureThread;
        private volatile bool _running;

        /// <summary>Npcap 是否可用</summary>
        public static bool IsNpcapAvailable
        {
            get
            {
                try
                {
                    var devices = CaptureDeviceList.Instance;
                    return devices.Count > 0;
                }
                catch (DllNotFoundException)
                {
                    return false;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>启动监听所有活跃网卡的 SIP 信令</summary>
        public void Start()
        {
            if (_running) return;
            _running = true;
            _captureThread = new Thread(CaptureLoop)
            {
                Name = "SipMonitor",
                IsBackground = true
            };
            _captureThread.Start();
        }

        /// <summary>停止监听</summary>
        public void Stop()
        {
            _running = false;
        }

        private void CaptureLoop()
        {
            try
            {
                var allDevices = CaptureDeviceList.Instance;
                if (allDevices == null || allDevices.Count == 0)
                {
                    Debug.WriteLine("[SipMonitor] No capture devices found");
                    return;
                }

                // 打开所有以太网/WiFi 设备
                foreach (var device in allDevices)
                {
                    if (!_running) break;
                    try
                    {
                        // 跳过回环和虚拟机网卡
                        string name = device.Description ?? device.Name ?? "";
                        if (name.Contains("Loopback") || name.Contains("VMware") || name.Contains("VirtualBox") || name.Contains("loopback"))
                            continue;

                        device.Open(DeviceMode.Promiscuous, 500);
                        // 不限制端口和协议，在代码里识别 SIP 消息
                        device.Filter = "tcp or udp";
                        device.OnPacketArrival += OnPacketArrival;
                        device.StartCapture();
                        _devices.Add(device);
                        Debug.WriteLine($"[SipMonitor] Opened device: {device.Name} ({device.Description})");
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[SipMonitor] Failed to open device {device.Name}: {ex.Message}");
                        try { device.Close(); } catch { }
                    }
                }

                if (_devices.Count == 0)
                {
                    Debug.WriteLine("[SipMonitor] No usable capture devices");
                    return;
                }

                Debug.WriteLine($"[SipMonitor] Listening on {_devices.Count} device(s) for SIP (all UDP)");

                // 定期心跳日志
                int heartbeat = 0;
                while (_running)
                {
                    Thread.Sleep(10000); // 每 10 秒
                    if (!_running) break;
                    heartbeat++;
                    Debug.WriteLine($"[SipMonitor] Heartbeat #{heartbeat}, SIP packets seen: {_sipPacketCount}, active Call-IDs: {_activeCallIds.Count}");
                }
            }
            catch (DllNotFoundException)
            {
                Debug.WriteLine("[SipMonitor] Npcap not installed (wpcap.dll not found)");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SipMonitor] Capture loop error: {ex}");
            }
            finally
            {
                // 异步关闭设备，不阻塞
                ThreadPool.QueueUserWorkItem(_ => ShutdownDevices());
            }
        }

        private void ShutdownDevices()
        {
            foreach (var device in _devices)
            {
                try
                {
                    device.StopCapture();
                    device.OnPacketArrival -= OnPacketArrival;
                    device.Close();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[SipMonitor] Error closing device: {ex.Message}");
                }
            }
            _devices.Clear();
        }

        private void OnPacketArrival(object sender, CaptureEventArgs e)
        {
            try
            {
                var rawData = e.Packet.Data;
                if (rawData == null || rawData.Length < 40) return;

                // 解析 Ethernet → IP → UDP/TCP
                var packet = Packet.ParsePacket(LinkLayers.Ethernet, rawData);
                if (packet == null) return;

                byte[]? payload = null;
                string proto = "?";

                var udpPacket = packet.Extract<UdpPacket>();
                if (udpPacket != null)
                {
                    payload = udpPacket.PayloadData;
                    proto = $"UDP {udpPacket.SourcePort}→{udpPacket.DestinationPort}";
                }
                else
                {
                    var tcpPacket = packet.Extract<TcpPacket>();
                    if (tcpPacket != null)
                    {
                        payload = tcpPacket.PayloadData;
                        proto = $"TCP {tcpPacket.SourcePort}→{tcpPacket.DestinationPort}";
                    }
                }

                if (payload == null || payload.Length < 10) return;

                // 尝试解码，看是否像 SIP 消息
                string text;
                try { text = Encoding.UTF8.GetString(payload); }
                catch { return; }

                // 只处理 SIP 消息（第一行以 SIP/ 开头或包含 sip:）
                if (!text.StartsWith("INVITE", StringComparison.OrdinalIgnoreCase) &&
                    !text.StartsWith("BYE", StringComparison.OrdinalIgnoreCase) &&
                    !text.StartsWith("SIP/2.0", StringComparison.OrdinalIgnoreCase) &&
                    !text.StartsWith("ACK", StringComparison.OrdinalIgnoreCase) &&
                    !text.StartsWith("CANCEL", StringComparison.OrdinalIgnoreCase) &&
                    !text.StartsWith("REGISTER", StringComparison.OrdinalIgnoreCase) &&
                    !text.StartsWith("OPTIONS", StringComparison.OrdinalIgnoreCase))
                    return;

                Debug.WriteLine($"[SipMonitor] SIP packet {proto} len={payload.Length}");
                Interlocked.Increment(ref _sipPacketCount);

                ParseSipMessage(text);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SipMonitor] Packet error: {ex.Message}");
            }
        }

        private void ParseSipMessage(string text)
        {
            // 提取第一行（Request-Line 或 Status-Line）
            int firstLineEnd = text.IndexOf('\r');
            if (firstLineEnd < 0) firstLineEnd = text.IndexOf('\n');
            if (firstLineEnd < 5) return;
            string firstLine = text.Substring(0, firstLineEnd).Trim();

            // 提取 Call-ID 头部
            string callId = ExtractHeader(text, "Call-ID:");
            if (string.IsNullOrEmpty(callId)) return;

            bool isInvite = firstLine.StartsWith("INVITE", StringComparison.OrdinalIgnoreCase);
            bool isBye = firstLine.StartsWith("BYE", StringComparison.OrdinalIgnoreCase);
            bool isCancel = firstLine.StartsWith("CANCEL", StringComparison.OrdinalIgnoreCase);

            if (!isInvite && !isBye && !isCancel) return;

            string from = ExtractHeader(text, "From:");
            string to = ExtractHeader(text, "To:");

            lock (_activeCallIds)
            {
                if (isInvite)
                {
                    if (_activeCallIds.Add(callId))
                    {
                        Debug.WriteLine($"[SipMonitor] INVITE Call-ID={callId} From={from} To={to}");
                        CallStarted?.Invoke(callId);
                    }
                    else
                    {
                        Debug.WriteLine($"[SipMonitor] INVITE duplicate ignored Call-ID={callId}");
                    }
                }
                else if (isCancel)
                {
                    // CANCEL = 接通前挂断，等同于结束
                    if (_activeCallIds.Remove(callId))
                    {
                        Debug.WriteLine($"[SipMonitor] CANCEL Call-ID={callId} From={from} To={to}");
                        CallEnded?.Invoke(callId);
                    }
                    else
                    {
                        Debug.WriteLine($"[SipMonitor] CANCEL for unknown Call-ID={callId}");
                        CallEnded?.Invoke(callId);
                    }
                }
                else if (isBye)
                {
                    if (_activeCallIds.Remove(callId))
                    {
                        Debug.WriteLine($"[SipMonitor] BYE Call-ID={callId} From={from} To={to}");
                        CallEnded?.Invoke(callId);
                    }
                    else
                    {
                        Debug.WriteLine($"[SipMonitor] BYE for unknown Call-ID={callId}");
                        // 即使不在集合里也触发结束（可能 INVITE 在启动前就发出了）
                        CallEnded?.Invoke(callId);
                    }
                }
            }
        }

        private static string ExtractHeader(string text, string headerName)
        {
            // SIP 头部格式: "HeaderName: value\r\n"
            int idx = text.IndexOf(headerName, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return "";

            int valueStart = idx + headerName.Length;
            // 跳过冒号后的空格
            while (valueStart < text.Length && (text[valueStart] == ' ' || text[valueStart] == '\t'))
                valueStart++;

            int valueEnd = text.IndexOf('\r', valueStart);
            if (valueEnd < 0) valueEnd = text.IndexOf('\n', valueStart);
            if (valueEnd < 0) valueEnd = text.Length;

            // 去掉参数（如 ;tag=xxx）
            string value = text.Substring(valueStart, valueEnd - valueStart).Trim();
            int semiIdx = value.IndexOf(';');
            if (semiIdx > 0) value = value.Substring(0, semiIdx).Trim();

            // 去掉尖括号 < >
            value = value.Trim('<', '>', ' ');
            return value;
        }

        #region IDisposable

        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            // 不 Join 线程，线程退出后会自己通过 ThreadPool 清理设备
            _captureThread = null;
            lock (_activeCallIds) { _activeCallIds.Clear(); }
        }

        #endregion
    }
}
