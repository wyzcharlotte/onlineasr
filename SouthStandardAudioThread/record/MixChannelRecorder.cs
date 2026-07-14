using NAudio.CoreAudioApi;
using NAudio.Wave;
using SouthStandardAudioThread.asr;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace SouthStandardAudioThread.record
{
    internal class MixChannelRecorder
    {
        public event Action<TimeSpan> RecordingTimeUpdated;
        public event Action<bool> RecordingStateChanged;
        public event Action<string, string, string> AstMessageUpdated;
        public event Action<string, AudioChunk> RecordingAudioChunkUpdated;
        public event Action<SpeechSegment>? SegmentDetected;
        public event Action<SpeechSegment>? SpeechStarted;

        private WaveFormat _recWaveFormat;
        private WaveFormat _mixWaveFormat;

        private ManualResetEvent _evtStopThread = new ManualResetEvent(false);
        private ManualResetEvent _captureStarted = new ManualResetEvent(false);

        private Thread? _bgmThread;
        private Thread? _leftThread;
        private Thread? _rightThread;
        private Thread? _mixThread;

        private ConcurrentQueue<AudioChunk> _leftAudioChunkQueue = new();
        private ConcurrentQueue<AudioChunk> _rightAudioChunkQueue = new();
        private ConcurrentQueue<AudioChunk> _asrLeftAudioChunkQueue = new();
        private ConcurrentQueue<AudioChunk> _asrRightAudioChunkQueue = new();

        private Thread? _asrLeftThread;
        private Thread? _asrRightThread;

        // 持有采集设备引用，确保 Stop() 能强制释放
        private IDisposable? _leftCapture;
        private IDisposable? _rightCapture;

        // mono 模式音频缓冲（用于说话人分离）
        private readonly MemoryStream _monoAudioBuffer = new();
        private readonly object _monoAudioLock = new();
        private long _monoAudioBytesWritten;

        // 实时说话人分离回调（仅 mono 模式，PCM 16kHz 16bit mono）
        public Action<byte[]>? OnMonoAudio;

        // ── 噪声门（仅双声道模式，左右独立标定） ──
        private readonly NoiseGate _noiseGateLeft = new NoiseGate(thresholdPercent: 0.5f);
        private readonly NoiseGate _noiseGateRight = new NoiseGate(thresholdPercent: 0.5f);

        /// <summary>同步设置左右声道噪声门阈值（0.01~1）</summary>
        public float NoiseGateThreshold
        {
            set { _noiseGateLeft.Threshold = value; _noiseGateRight.Threshold = value; }
        }

        /// <summary>同步设置标定秒数（1~60）</summary>
        public float NoiseGateCalibrationSec
        {
            set { _noiseGateLeft.CalibrationSeconds = value; _noiseGateRight.CalibrationSeconds = value; }
        }

        // 强制断句（说话人切换时，让 ASR 服务端结束当前 VAD 段）
        public Action? ForceSegmentBreak;

        // 客户端 VAD（仅 mono 模式）
        private VadDetector? _vadDetector;
        private string? _vadModelPath;
        private string? _vadDiagFolder;

        // ASR 忽略开头秒数（这段时间内音频不送给识别模型）
        private float _asrIgnoreSeconds;

        private bool _isRecording;

        public MixChannelRecorder()
        {
            _recWaveFormat = new WaveFormat(16000, 16, 1);
            _mixWaveFormat = new WaveFormat(16000, 16, 2);
        }

        /// <summary>
        /// 返回 mono 音频缓冲的当前总时长（毫秒）。仅 mono 模式有效。
        /// </summary>
        public int GetMonoAudioDurationMs()
        {
            lock (_monoAudioLock)
                return (int)(_monoAudioBytesWritten / 32);
        }

        /// <summary>
        /// 从 mono 音频缓冲中按时戳切片（毫秒），返回 PCM short[]。
        /// 仅 mono 模式有效。
        /// </summary>
        public short[]? GetMonoAudioSlice(int startMs, int endMs)
        {
            lock (_monoAudioLock)
            {
                long totalMs = _monoAudioBytesWritten / 32; // 16kHz 16bit mono = 32 bytes/ms
                if (startMs < 0 || endMs > totalMs || startMs >= endMs)
                    return null;

                int startByte = startMs * 32;
                int endByte = endMs * 32;
                int length = endByte - startByte;

                var result = new short[length / 2];
                byte[] buffer = _monoAudioBuffer.ToArray();
                Buffer.BlockCopy(buffer, startByte, result, 0, length);
                return result;
            }
        }

        public bool IsRunning()
        {
            return _isRecording;
        }

        // ─────────────────── 启动 ───────────────────

        public void Start(MMDevice leftDevice, MMDevice rightDevice, string mixPath, string leftPath, string rightPath, AsrServer? svcAsr)
        {
            if (_isRecording) return;

            _isRecording = true;
            _evtStopThread.Reset();
            _captureStarted.Reset();
            _noiseGateLeft.Reset();
            _noiseGateRight.Reset();
            RecordingStateChanged?.Invoke(true);

            _bgmThread = new Thread(BgmThread) { Name = "Bgm", Priority = ThreadPriority.AboveNormal };
            _leftThread = CreateChannelThread(leftDevice, "left", LeftDataAvailable)
                ?? throw new InvalidOperationException("无法获取左声道音频设备");
            _rightThread = CreateChannelThread(rightDevice, "right", RightDataAvailable)
                ?? throw new InvalidOperationException("无法获取右声道音频设备");
            _mixThread = new Thread(() => MixThread(mixPath, leftPath, rightPath)) { Name = "Mix" };

            _bgmThread.Start();
            _leftThread.Start();
            _rightThread.Start();
            _mixThread.Start();

            if (svcAsr != null)
            {
                _asrLeftThread = new Thread(() => AsrThread(svcAsr, "left", _asrLeftAudioChunkQueue)) { Name = "AsrLeft" };
                _asrRightThread = new Thread(() => AsrThread(svcAsr, "right", _asrRightAudioChunkQueue)) { Name = "AsrRight" };
                _asrLeftThread.Start();
                _asrRightThread.Start();
            }
        }

        public void StartMono(MMDevice device, string mixPath, AsrServer? svcAsr, string? vadModelPath = null, float vadIgnoreSeconds = 3f, string? diagFolder = null, float asrIgnoreSeconds = 0f)
        {
            if (_isRecording) return;

            _isRecording = true;
            _evtStopThread.Reset();
            _captureStarted.Reset();
            _asrIgnoreSeconds = asrIgnoreSeconds;
            RecordingStateChanged?.Invoke(true);

            _vadModelPath = vadModelPath;
            _vadDiagFolder = diagFolder;
            try
            {
                VadLog($"VAD init (energy-based) ignoreSec={vadIgnoreSeconds}");
                _vadDetector = new VadDetector(log: VadLog);
                _vadDetector.IgnoreSeconds = vadIgnoreSeconds;
                _vadDetector.SegmentEnded += seg =>
                {
                    VadLog($"VAD segment: {seg.StartMs}-{seg.EndMs}ms");
                    SegmentDetected?.Invoke(seg);
                };
                _vadDetector.SpeechStarted += seg =>
                {
                    VadLog($"VAD speech started at {seg.StartMs}ms");
                    SpeechStarted?.Invoke(seg);
                };
                VadLog("VAD init OK");
            }
            catch (Exception ex)
            {
                VadLog($"VAD init FAILED: {ex}");
                _vadDetector = null;
            }

            _bgmThread = new Thread(BgmThread) { Name = "Bgm", Priority = ThreadPriority.AboveNormal };
            _leftThread = CreateChannelThread(device, "mono", MonoDataAvailable)
                ?? throw new InvalidOperationException("无法获取单声道音频设备");
            _mixThread = new Thread(() => MixThread(mixPath, null, null)) { Name = "Mix" };

            _bgmThread.Start();
            _leftThread.Start();
            _mixThread.Start();

            if (svcAsr != null)
            {
                _asrLeftThread = new Thread(() => AsrThread(svcAsr, "mono", _asrLeftAudioChunkQueue)) { Name = "AsrMono" };
                _asrLeftThread.Start();
            }
        }

        // ─────────────────── 停止 ───────────────────

        public void Stop()
        {
            if (!_isRecording) return;

            _evtStopThread.Set();

            const int TIMEOUT = 5000;
            _leftThread?.Join(TIMEOUT);
            _rightThread?.Join(TIMEOUT);
            _mixThread?.Join(TIMEOUT);
            _bgmThread?.Join(TIMEOUT);
            _asrLeftThread?.Join(TIMEOUT);
            _asrRightThread?.Join(TIMEOUT);

            // 强力释放采集设备，防止线程超时后设备未释放
            ForceDisposeCapture(ref _leftCapture);
            ForceDisposeCapture(ref _rightCapture);

            ClearQueue(_leftAudioChunkQueue);
            ClearQueue(_rightAudioChunkQueue);
            ClearQueue(_asrLeftAudioChunkQueue);
            ClearQueue(_asrRightAudioChunkQueue);
            ClearMonoAudio();

            _vadDetector?.Dispose();
            _vadDetector = null;

            _isRecording = false;
            RecordingStateChanged?.Invoke(false);
        }

        private static void ForceDisposeCapture(ref IDisposable? capture)
        {
            try { capture?.Dispose(); } catch { }
            capture = null;
        }

        private void SetCapture(string channel, IDisposable? capture)
        {
            if (channel == "left" || channel == "mono")
                _leftCapture = capture;
            else
                _rightCapture = capture;
        }

        public void Dispose() => Stop();

        // ─────────────────── 线程工厂 ───────────────────

        private Thread? CreateChannelThread(MMDevice device, string channel, EventHandler<WaveInEventArgs> handler)
        {
            // 必须在主线程读取 COM 属性，设备对象不能跨线程使用
            string deviceId = device.ID;
            Thread thread = device.DataFlow switch
            {
                DataFlow.Capture => new Thread(() => InputThread(deviceId, channel, handler)) { Name = "Input" },
                DataFlow.Render => new Thread(() => OutputThread(deviceId, channel, handler)) { Name = "Output" },
                _ => null
            };
            if (thread != null)
                thread.Priority = ThreadPriority.AboveNormal;
            return thread;
        }

        // ─────────────────── BGM 线程（防音频设备休眠） ───────────────────

        private void BgmThread()
        {
            WaveOut? player = null;
            try
            {
                _captureStarted.WaitOne();

                var provider = new SilenceProvider(new WaveFormat(44100, 16, 2));
                player = new WaveOut();
                player.Init(provider);
                player.Play();

                _evtStopThread.WaitOne();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Bgm] {ex.Message}");
            }
            finally
            {
                player?.Dispose();
            }
        }

        // ─────────────────── 音频采集线程 ───────────────────

        private void InputThread(string deviceId, string channel, EventHandler<WaveInEventArgs> handler)
        {
            // 主方案：WasapiCapture 按设备 GUID 直连，不会匹配错设备
            MMDevice? device = null;
            WasapiCapture? wasapi = null;
            try
            {
                using var enumerator = new MMDeviceEnumerator();
                device = enumerator.GetDevice(deviceId);
                wasapi = new WasapiCapture(device);
                wasapi.WaveFormat = _recWaveFormat;
                wasapi.DataAvailable += handler;
                wasapi.StartRecording();
                SetCapture(channel, wasapi);
                _captureStarted.Set();
                _evtStopThread.WaitOne();
                return;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WasapiCapture:{channel}] {ex.Message}");
                wasapi?.Dispose();
                device?.Dispose();
            }

            // 回退：WaveInEvent 兼容 Win7 或特殊驱动
            WaveInEvent? waveIn = null;
            try
            {
                int devNumber = 0;
                string? targetName = null;
                try
                {
                    using var enumerator = new MMDeviceEnumerator();
                    var mmDev = enumerator.GetDevice(deviceId);
                    targetName = mmDev.FriendlyName;
                }
                catch { }

                if (!string.IsNullOrEmpty(targetName))
                {
                    for (int i = 0; i < WaveInEvent.DeviceCount; i++)
                    {
                        var caps = WaveInEvent.GetCapabilities(i);
                        if (caps.ProductName == targetName) { devNumber = i; break; }
                    }
                }

                waveIn = new WaveInEvent();
                waveIn.DeviceNumber = devNumber;
                waveIn.WaveFormat = _recWaveFormat;
                waveIn.BufferMilliseconds = 100;
                waveIn.DataAvailable += handler;
                waveIn.StartRecording();
                SetCapture(channel, waveIn);
                _captureStarted.Set();
                _evtStopThread.WaitOne();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Capture:{channel}] {ex.Message}");
            }
            finally
            {
                waveIn?.StopRecording();
                waveIn?.Dispose();
            }
        }

        private void OutputThread(string deviceId, string channel, EventHandler<WaveInEventArgs> handler)
        {
            // 输出设备（Render）必须用 WasapiLoopbackCapture 捕获"正在播放"的音频
            MMDevice? device = null;
            WasapiCapture? wasapi = null;
            try
            {
                using var enumerator = new MMDeviceEnumerator();
                device = enumerator.GetDevice(deviceId);
                WaveFormat mixFormat = device.AudioClient.MixFormat;
                DiagLog(channel, $"OutputThread: device=[{device.FriendlyName}] mixFormat={mixFormat}");

                // 先尝试请求 16kHz 单声道（大多数设备支持）
                try
                {
                    wasapi = new WasapiLoopbackCapture(device);
                    wasapi.WaveFormat = _recWaveFormat;
                    wasapi.DataAvailable += handler;
                    wasapi.StartRecording();
                    SetCapture(channel, wasapi);
                    DiagLog(channel, $"OutputThread: OK with 16kHz mono");
                }
                catch (Exception formatEx)
                {
                    DiagLog(channel, $"OutputThread: 16kHz failed ({formatEx.Message}), fallback to native {mixFormat}");
                    wasapi?.Dispose();
                    // 回退：用设备原生格式采集，再重采样到 16kHz 单声道
                    wasapi = new WasapiLoopbackCapture(device);
                    wasapi.WaveFormat = mixFormat;
                    var resampler = new ResamplerTo16kMono(mixFormat);
                    wasapi.DataAvailable += (s, e) =>
                    {
                        var pcm16k = resampler.Convert(e.Buffer, e.BytesRecorded);
                        if (pcm16k != null)
                            handler(s, new WaveInEventArgs(pcm16k, pcm16k.Length));
                    };
                    wasapi.StartRecording();
                    SetCapture(channel, wasapi);
                    DiagLog(channel, $"OutputThread: OK with native format + resampler");
                }

                _captureStarted.Set();
                _evtStopThread.WaitOne();
            }
            catch (Exception ex)
            {
                DiagLog(channel, $"OutputThread FAILED: {ex.GetType().Name} - {ex.Message}");
                Debug.WriteLine($"[Capture:{channel}] {ex.GetType().Name}: {ex.Message}");
            }
            finally
            {
                wasapi?.StopRecording();
                wasapi?.Dispose();
                device?.Dispose();
            }
        }

        private static void DiagLog(string channel, string msg)
        {
            Debug.WriteLine($"[MixChannel:{channel}] {msg}");
        }

        /// <summary>将任意格式的 PCM 字节重采样到 16kHz 16bit mono</summary>
        private class ResamplerTo16kMono
        {
            private readonly WaveFormat _srcFormat;
            private readonly int _srcSampleRate;
            private readonly int _srcChannels;
            private readonly int _srcBytesPerSample;
            private readonly bool _srcIsFloat;

            public ResamplerTo16kMono(WaveFormat srcFormat)
            {
                _srcFormat = srcFormat;
                _srcSampleRate = srcFormat.SampleRate;
                _srcChannels = srcFormat.Channels;
                _srcBytesPerSample = srcFormat.BitsPerSample / 8;
                _srcIsFloat = srcFormat.BitsPerSample == 32 && srcFormat.Encoding == WaveFormatEncoding.IeeeFloat;
            }

            public byte[]? Convert(byte[] src, int srcLen)
            {
                int srcFrames = srcLen / (_srcBytesPerSample * _srcChannels);
                if (srcFrames == 0) return null;

                // 1. 提取为 float[]（mono mix）
                float[] srcFloats = new float[srcFrames];
                for (int f = 0; f < srcFrames; f++)
                {
                    int offset = f * _srcBytesPerSample * _srcChannels;
                    float sum = 0;
                    for (int ch = 0; ch < _srcChannels; ch++)
                    {
                        int bo = offset + ch * _srcBytesPerSample;
                        sum += _srcIsFloat
                            ? BitConverter.ToSingle(src, bo)
                            : BitConverter.ToInt16(src, bo) / 32768f;
                    }
                    srcFloats[f] = sum / _srcChannels;
                }

                // 2. 重采样到 16kHz（线性插值）
                double ratio = 16000.0 / _srcSampleRate;
                int dstFrames = (int)(srcFrames * ratio);
                var dst = new byte[dstFrames * 2];
                for (int d = 0; d < dstFrames; d++)
                {
                    double srcPos = d / ratio;
                    int si = (int)srcPos;
                    float frac = (float)(srcPos - si);
                    float val;
                    if (si + 1 < srcFrames)
                        val = srcFloats[si] * (1 - frac) + srcFloats[si + 1] * frac;
                    else if (si < srcFrames)
                        val = srcFloats[si];
                    else
                        val = 0;
                    short s16 = (short)Math.Max(-32768, Math.Min(32767, val * 32767));
                    dst[d * 2] = (byte)(s16 & 0xFF);
                    dst[d * 2 + 1] = (byte)((s16 >> 8) & 0xFF);
                }
                return dst;
            }
        }

        // ─────────────────── 音频数据回调 ───────────────────

        private void LeftDataAvailable(object? sender, WaveInEventArgs e) =>
            EnqueueAudio(e, _leftAudioChunkQueue, _noiseGateLeft);

        private void RightDataAvailable(object? sender, WaveInEventArgs e) =>
            EnqueueAudio(e, _rightAudioChunkQueue, null); // 客户声道不降噪

        private void MonoDataAvailable(object? sender, WaveInEventArgs e)
        {
            // 单声道不启用噪声门（混合音频无法区分远近讲话人）
            EnqueueAudio(e, _leftAudioChunkQueue, null);
        }

        private void EnqueueAudio(WaveInEventArgs e, ConcurrentQueue<AudioChunk> queue, NoiseGate? gate)
        {
            var chunk = new AudioChunk
            {
                Buffer = new byte[e.BytesRecorded],
                Length = e.BytesRecorded,
                Timestamp = Stopwatch.GetTimestamp(),
                Pos = 0,
            };
            Buffer.BlockCopy(e.Buffer, 0, chunk.Buffer, 0, e.BytesRecorded);
            gate?.Process(chunk.Buffer, chunk.Length);
            queue.Enqueue(chunk);
        }

        // ─────────────────── 混音线程 ───────────────────

        private void MixThread(string wavFilePath, string leftWavPath, string? rightWavPath)
        {
            WaveFileWriter? writer = null;
            WaveFileWriter? leftWriter = null;
            WaveFileWriter? rightWriter = null;
            Stopwatch? sw = null;
            // 双声道模式：独立缓冲队列，左右分别消费，不互相阻塞
            var leftMixQueue = new Queue<AudioChunk>();
            var rightMixQueue = new Queue<AudioChunk>();
            try
            {
                var monoFormat = new WaveFormat(16000, 16, 1);
                var hasRightChannel = rightWavPath != null;
                writer = new WaveFileWriter(wavFilePath, hasRightChannel ? _mixWaveFormat : monoFormat);
                if (leftWavPath != null)
                    leftWriter = new WaveFileWriter(leftWavPath, monoFormat);
                if (rightWavPath != null)
                    rightWriter = new WaveFileWriter(rightWavPath, monoFormat);

                RecordingTimeUpdated?.Invoke(TimeSpan.Zero);
                sw = Stopwatch.StartNew();

                while (_isRecording)
                {
                    if (_evtStopThread.WaitOne(0)) break;

                    bool didWork = false;

                    // ── 左/单声道：独立消费，不等待右声道 ──
                    if (_leftAudioChunkQueue.TryDequeue(out var lc) && lc != null)
                    {
                        didWork = true;
                        leftWriter?.Write(lc.Buffer, lc.Pos, lc.Length);
                        if (sw.Elapsed.TotalSeconds >= _asrIgnoreSeconds)
                            _asrLeftAudioChunkQueue.Enqueue(lc);
                        RecordingAudioChunkUpdated?.Invoke("left", lc);

                        if (!hasRightChannel)
                        {
                            // 单声道模式：直写 mix.wav + OnMonoAudio 回调
                            writer.Write(lc.Buffer, lc.Pos, lc.Length);
                            writer.Flush();
                            if (sw.Elapsed.TotalSeconds >= _asrIgnoreSeconds)
                            {
                                if (lc.Pos == 0 && lc.Length == lc.Buffer.Length)
                                    OnMonoAudio?.Invoke(lc.Buffer);
                                else
                                {
                                    var pcm = new byte[lc.Length];
                                    Buffer.BlockCopy(lc.Buffer, lc.Pos, pcm, 0, lc.Length);
                                    OnMonoAudio?.Invoke(pcm);
                                }
                            }
                            RecordingTimeUpdated?.Invoke(sw.Elapsed);
                        }
                        else
                        {
                            // 双声道模式：入混音队列
                            lc.Pos = 0;
                            leftMixQueue.Enqueue(lc);
                        }
                    }

                    // ── 右声道：独立消费，不等待左声道 ──
                    if (hasRightChannel && _rightAudioChunkQueue.TryDequeue(out var rc) && rc != null)
                    {
                        didWork = true;
                        rightWriter?.Write(rc.Buffer, rc.Pos, rc.Length);
                        if (sw.Elapsed.TotalSeconds >= _asrIgnoreSeconds)
                            _asrRightAudioChunkQueue.Enqueue(rc);
                        RecordingAudioChunkUpdated?.Invoke("right", rc);
                        rc.Pos = 0;
                        rightMixQueue.Enqueue(rc);
                    }

                    // ── 双声道混音：有就混，不互相阻塞 ──
                    if (hasRightChannel)
                    {
                        while (leftMixQueue.Count > 0 && rightMixQueue.Count > 0)
                        {
                            var leftChunk = leftMixQueue.Peek();
                            var rightChunk = rightMixQueue.Peek();
                            int leftAvail = leftChunk.Length - leftChunk.Pos;
                            int rightAvail = rightChunk.Length - rightChunk.Pos;
                            int mixLen = Math.Min(leftAvail, rightAvail);
                            if (mixLen <= 0) break;

                            byte[] mix = new byte[mixLen * 2];
                            for (int i = 0, j = 0; i < mixLen; i += 2, j += 4)
                            {
                                int lp = leftChunk.Pos + i;
                                int rp = rightChunk.Pos + i;
                                mix[j]     = leftChunk.Buffer[lp];
                                mix[j + 1] = leftChunk.Buffer[lp + 1];
                                mix[j + 2] = rightChunk.Buffer[rp];
                                mix[j + 3] = rightChunk.Buffer[rp + 1];
                            }
                            leftChunk.Pos += mixLen;
                            rightChunk.Pos += mixLen;
                            writer.Write(mix, 0, mix.Length);
                            writer.Flush();

                            if (leftChunk.Pos >= leftChunk.Length) leftMixQueue.Dequeue();
                            if (rightChunk.Pos >= rightChunk.Length) rightMixQueue.Dequeue();
                            RecordingTimeUpdated?.Invoke(sw.Elapsed);
                        }

                        // 防止单边积压：如果某边比另一边多超过 2 秒，丢弃旧数据
                        while (leftMixQueue.Count > 0 && rightMixQueue.Count == 0)
                        {
                            var oldest = leftMixQueue.Peek();
                            if (oldest.Length - oldest.Pos > 64000) // ~2 秒 @16kHz mono
                                leftMixQueue.Dequeue();
                            else
                                break;
                        }
                        while (rightMixQueue.Count > 0 && leftMixQueue.Count == 0)
                        {
                            var oldest = rightMixQueue.Peek();
                            if (oldest.Length - oldest.Pos > 64000)
                                rightMixQueue.Dequeue();
                            else
                                break;
                        }
                    }

                    if (!didWork)
                        Thread.Sleep(20);
                }

                RecordingTimeUpdated?.Invoke(sw.Elapsed);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Mix] {ex.Message}");
            }
            finally
            {
                sw?.Stop();
                writer?.Dispose();
                leftWriter?.Dispose();
                rightWriter?.Dispose();
            }
        }

        // ─────────────────── ASR 线程 ───────────────────

        private void AsrThread(AsrServer svcAsr, string channel, ConcurrentQueue<AudioChunk> queue)
        {
            AsrClient? client = null;
            try
            {
                client = new AsrClient(svcAsr, channel, AsrMessage);

                bool isMono = channel == "mono";
                if (isMono) ForceSegmentBreak = () => client?.forceSegmentBreak();

                // 等第一个音频块到达
                AudioChunk? chunk;
                while (!queue.TryDequeue(out chunk) || chunk == null)
                {
                    if (_evtStopThread.WaitOne(0)) return;
                    Thread.Sleep(20);
                }

                client.connect();
                if (isMono)
                {
                    WriteMonoAudio(chunk);
                    FeedVad(chunk);
                }
                client.sendAudioChunk(chunk);

                while (true)
                {
                    if (queue.TryDequeue(out chunk) && chunk != null)
                    {
                        if (isMono)
                        {
                            WriteMonoAudio(chunk);
                            FeedVad(chunk);
                        }
                        client.sendAudioChunk(chunk);
                    }
                    else
                    {
                        if (_evtStopThread.WaitOne(0)) break;
                        Thread.Sleep(20);
                    }
                }

                client.final();

                // Flush VAD 获取最后一个语音段
                if (isMono)
                    _vadDetector?.Flush();

                // 等待服务端返回最后一条离线识别结果，不可过早关闭连接
                Thread.Sleep(800);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Asr:{channel}] {ex.Message}");
                System.Windows.Forms.MessageBox.Show(
                    $"ASR 连接失败 ({channel}): {ex.GetType().Name}\n{ex.Message}\n\n请确认服务器 {svcAsr.Host}:{svcAsr.Port} 可访问",
                    "识别服务错误",
                    System.Windows.Forms.MessageBoxButtons.OK,
                    System.Windows.Forms.MessageBoxIcon.Error);
            }
            finally
            {
                client?.close();
            }
        }

        private void AsrMessage(object? sender, AsrMessageEventArgs e)
        {
            AstMessageUpdated?.Invoke(e.Channel, e.Json, e.asrFileNameBase);
        }

        private void WriteMonoAudio(AudioChunk chunk)
        {
            lock (_monoAudioLock)
            {
                _monoAudioBuffer.Write(chunk.Buffer, 0, chunk.Length);
                _monoAudioBytesWritten += chunk.Length;
            }
        }

        private void FeedVad(AudioChunk chunk)
        {
            if (_vadDetector == null) return;
            try
            {
                int sampleCount = chunk.Length / 2;
                var samples = new short[sampleCount];
                Buffer.BlockCopy(chunk.Buffer, 0, samples, 0, chunk.Length);
                _vadDetector.Feed(samples);
            }
            catch (Exception ex)
            {
                VadLog($"VAD Feed ERROR: {ex}");
                _vadDetector?.Dispose();
                _vadDetector = null;
            }
        }

        private void VadLog(string msg)
        {
            Debug.WriteLine($"[VAD] {msg}");
            // vad_diag.log 已禁用
        }

        private static void ClearQueue<T>(ConcurrentQueue<T> queue)
        {
            while (queue.TryDequeue(out _)) { }
        }

        private void ClearMonoAudio()
        {
            lock (_monoAudioLock)
            {
                _monoAudioBuffer.SetLength(0);
                _monoAudioBytesWritten = 0;
            }
        }
    }
}
