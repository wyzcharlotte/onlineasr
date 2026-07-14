using NAudio.CoreAudioApi;
using SouthStandardAudioThread.asr;
using SouthStandardAudioThread.component;
using SouthStandardAudioThread.record;
using SouthStandardAudioThread.volume;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SouthStandardAudioThread
{
    public partial class MainForm : Form
    {
        const string ROLE_SEAT = "\u5750\u5E2D"; // ��ϯ
        const string ROLE_USER = "\u7528\u6237"; // �û�

        private readonly SynchronizationContext _syncContext;

        AppConfig config;

        private MixChannelRecorder mixRecorder;

        private string? asrJsonFile;
        private int _jsonEntryCount;

        private string roleLeft;
        private string roleRight;

        private MMDevice? _deviceLeft;
        private MMDevice? _deviceRight;

        // 当前录音的 ASR 服务端引用（用于离线识别）
        private AsrServer? _svrAsr;

        // 服务端说话人分离
        private string? _mixPath; // 当前录音的 mix.wav 路径

        private float _ignoreSec = 8f; // 略开头秒数

        // 计时器
        private System.Windows.Forms.Timer _timerClock = new();
        private Stopwatch _swRecording = new();
        private string _diagFolder = ""; // 当前录音目录，用于诊断日志


        // Sortformer 说话人分段（用于实时路由 + 音频拆分）
        private List<(int Start, int End, int Spk)>? _diarizeSegments;
        private int _currentSpeaker = -1;
        private int _pendingSpeaker = -1;
        private int _pendingSpeakerCount = 0;
        private const int SPEAKER_DEBOUNCE = 1;

        // ── 两路 ASR：Sortformer 标签 → 拆分音频 → 左右 ASR 通道 ──
        private AsrClient? _asrLeftClient;
        private AsrClient? _asrRightClient;
        private List<(byte[] Pcm, int TimestampMs)> _audioBuffer = new(); // PCM 缓冲
        private int _bufferRetentionMs = 1500;  // 保留最近 1.5 秒
        private int _lastSentMs = 0;            // 已发送截止时间（Sortformer 时间）
        private int _audioStartOffsetMs = 0;    // 音频开始时的 _swRecording 偏移（忽略开头时非零）
        private bool _asrChannelsConnected = false;

        private int _lastOnlineSpk = -1;    // 最后一次在线文字的说话人
        private List<(string Text, int Spk)> _onlineHistory = new();


        // 说话人频率统计（前60秒学习，过滤噪音）
        private Dictionary<int, int> _spkFrequency = new();
        private int _spkMappedLeft = -1;   // 映射到左面板的 Sortformer raw spk
        private int _spkMappedRight = -1;  // 映射到右面板的 Sortformer raw spk
        private bool _spkMappingLocked;

        // 实时说话人分离 WebSocket
        private DiarizeWsClient? _diarizeWs;

        private bool IsMonoMode => tabMode.SelectedIndex == 1;

        // ── 自动录制 ──
        private bool _autoMode;
        private System.Windows.Forms.Timer _autoTimer = new();
        private float _autoPeak;           // 当前音频峰值（来自 OnVolumeChanged）
        private int _autoEnergyAboveMs;    // 连续有声音的毫秒数
        private int _autoSilenceMs;        // 连续静音的毫秒数
        private const int AUTO_START_MS = 2000;  // 有声超过 2 秒 → 开始录音
        private const float AUTO_ENERGY_THRESHOLD = 0.50f; // 音量阈值（50%）
        private NumericUpDown? _numAutoStopSec;   // 静音停止秒数调节

        public MainForm()
        {
            InitializeComponent();


            this.MaximizeBox = false;
            this.MinimizeBox = true;

            _syncContext = SynchronizationContext.Current;

            config = AppConfig.LoadConfig(System.AppContext.BaseDirectory);

            txtSavePath.Text   = config.SavePath;
            txtAsrSvrHost.Text = config.AsrServerHost;
            txtAsrSvrPort.Text = config.AsrServerPort;

            ApplyStyle();
            Init();
        }

        private void ApplyStyle()
        {
            var accentBlue = Color.FromArgb(52, 152, 219);
            var accentGreen = Color.FromArgb(39, 174, 96);
            var accentRed = Color.FromArgb(231, 76, 60);
            var bgLight = Color.FromArgb(245, 247, 250);
            var textDark = Color.FromArgb(44, 62, 80);

            // 按钮通用样式
            foreach (var btn in new Button[] { btnStart, btnStop, btnSavePath, btnOpenPath })
            {
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
                btn.ForeColor = Color.White;
                btn.Cursor = Cursors.Hand;
            }
            btnStart.BackColor = accentGreen;
            btnStop.BackColor = accentRed;
            btnSavePath.BackColor = accentBlue;
            btnOpenPath.BackColor = accentBlue;
            // 输入框
            foreach (var tb in new TextBox[] { txtAsrSvrHost, txtAsrSvrPort, txtSavePath, txtFolderName })
            {
                tb.BorderStyle = BorderStyle.FixedSingle;
                tb.Font = new Font("Microsoft YaHei UI", 10F);
            }

            // 识别结果框
            txtAsrLeft.Font = new Font("Microsoft YaHei UI", 12F);
            txtAsrLeft.BackColor = Color.White;
            txtAsrRight.Font = new Font("Microsoft YaHei UI", 12F);
            txtAsrRight.BackColor = Color.White;

            // 设备信息
            lblFileName.BackColor = Color.White;
            lblAsrLeftFile.BackColor = Color.White;
            lblAsrRightFile.BackColor = Color.White;

            // 角色按钮
            foreach (var rd in new RadioButton[] { rdLeftSeat, rdLeftUser, rdRightSeat, rdRightUser })
            {
                rd.FlatStyle = FlatStyle.Flat;
                rd.FlatAppearance.BorderSize = 0;
            }
        }

        public void Init()
        {
            tabMode.SelectedIndex = (int)config.AsrMode;
            // 确保单声道/双声道 UI 初始显隐正确
            if (IsMonoMode)
            {
                lblAsrLeft.Visible = false;
                lblAsrRight.Visible = false;
                label2.Visible = false;
                label3.Visible = false;
                panel1.Visible = false;
                panel2.Visible = false;
            }
            label3.Visible = !IsMonoMode;
            panel1.Visible = !IsMonoMode;
            panel2.Visible = !IsMonoMode;

            // Device

            var enumerator = new MMDeviceEnumerator();
            MMDevice device;
            try
            {
                device = (config.DeviceLeft==String.Empty ? null : enumerator.GetDevice(config.DeviceLeft));
                if (device != null && device.State != NAudio.CoreAudioApi.DeviceState.Active)
                    device = null;
                if (device == null)
                    device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
                _deviceLeft = device;
                UpdateDeviceLabel(lblDevLeft, device);
            }
            catch
            {
                _deviceLeft = null;
                lblDevLeft.Text = "（未选择）";
            }
            finally
            {
                try { AudioVolumeMonitor.Monitor(_deviceLeft, OnVolumeChanged); } catch { }
            }

            try
            {
                device = (config.DeviceRight==String.Empty ? null : enumerator.GetDevice(config.DeviceRight));
                if (device != null && device.State != NAudio.CoreAudioApi.DeviceState.Active)
                    device = null;
                if (device == null)
                {
                    try { device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia); }
                    catch { device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console); }
                }
                _deviceRight = device;
                UpdateDeviceLabel(lblDevRight, device);
            }
            catch
            {
                _deviceRight = null;
                lblDevRight.Text = "（未选择）";
            }
            finally
            {
                try { AudioVolumeMonitor.Monitor(_deviceRight, OnVolumeChanged); } catch { }
            }
            enumerator.Dispose();

            // Recorder
            mixRecorder = new MixChannelRecorder();
            mixRecorder.RecordingStateChanged += recorder_RecordingStateChanged;
            recorder_RecordingStateChanged(false);

            // 计时器（独立于混音线程，200ms 刷新一次）
            _timerClock.Interval = 200;
            _timerClock.Tick += timerClock_Tick;

            mixRecorder.AstMessageUpdated += asr_message_updated;

            if (config.AsrLeftRole == ROLE_SEAT && config.AsrRightRole == ROLE_USER)
            {
                rdLeftSeat.Checked = true;
                rdRightUser.Checked = true;
            }
            else if (config.AsrLeftRole == ROLE_USER && config.AsrRightRole == ROLE_SEAT)
            {
                rdLeftUser.Checked = true;
                rdRightSeat.Checked = true;
            }
            else
            {
                // Default
                //  left : seat
                // right : user
            }

            setRoleRadioColor(rdLeftSeat);
            setRoleRadioColor(rdLeftUser);
            setRoleRadioColor(rdRightSeat);
            setRoleRadioColor(rdRightUser);

            // ── 自动录制复选框 ──
            var chkAuto = new CheckBox
            {
                Text = "自动录制（检测麦克风声音自动启停）",
                Location = new Point(10, 50),
                Size = new Size(280, 24),
                Font = new Font("Microsoft YaHei UI", 9F),
                Checked = false
            };
            chkAuto.CheckedChanged += (s, e) =>
            {
                _autoMode = chkAuto.Checked;
                if (_autoMode)
                {
                    InitAutoMonitor();
                    _autoTimer.Start();
                }
                else
                {
                    _autoTimer.Stop();
                    chkAuto.Text = "自动录制（检测麦克风声音自动启停）";
                }
            };
            tabMono.Controls.Add(chkAuto);

            // 静音停止秒数调节
            var lblAutoStop = new Label
            {
                Text = "静音停止(s):",
                Location = new Point(300, 50),
                Size = new Size(85, 22),
                Font = new Font("Microsoft YaHei UI", 9F),
                TextAlign = ContentAlignment.MiddleRight
            };
            tabMono.Controls.Add(lblAutoStop);

            _numAutoStopSec = new NumericUpDown
            {
                Location = new Point(388, 48),
                Size = new Size(45, 24),
                Font = new Font("Microsoft YaHei UI", 9F),
                Minimum = 1,
                Maximum = 60,
                Value = 10,
                TextAlign = HorizontalAlignment.Center
            };
            tabMono.Controls.Add(_numAutoStopSec);

            _autoTimer.Interval = 200;
            _autoTimer.Tick += autoTimer_Tick;
        }


        private void UpdateDeviceLabel(Label lbl, MMDevice device)
        {
            string type = device.DataFlow == DataFlow.Capture ? "麦克风" : "扬声器";
            lbl.Text = $"{type}: {device.FriendlyName}";
            lbl.Tag = device;
        }

        protected void OnVolumeChanged(MMDevice device, float volume)
        {
            // 自动录制：存音量值
            if (_autoMode && _deviceLeft != null && _deviceLeft.ID == device.ID)
                _autoPeak = Math.Max(_autoPeak, volume);

            int percent = (int)(volume * 100);
            string bar = VolumeBar(percent);

            _syncContext.Post(_ =>
            {
                if (_deviceLeft != null && _deviceLeft.ID == device.ID)
                {
                    lblVolLeft.Text = $"{bar} {percent}%";
                    lblVolMono.Text = $"{bar} {percent}%";
                }
                if (_deviceRight != null && _deviceRight.ID == device.ID)
                    lblVolRight.Text = $"{bar} {percent}%";
            }, null);
        }

        private static string VolumeBar(int percent)
        {
            int blocks = percent / 10;
            return new string('█', blocks) + new string('░', 10 - blocks);
        }

        private void InitAsrRole()
        {
            if (rdLeftSeat.Checked == true)
                roleLeft = ROLE_SEAT;
            if (rdLeftUser.Checked == true)
                roleLeft = ROLE_USER;

            if (rdRightSeat.Checked == true)
                roleRight = ROLE_SEAT;
            if (rdRightUser.Checked == true)
                roleRight = ROLE_USER;

            // 录音中切换角色时同步更新文件标签
            if (mixRecorder != null && mixRecorder.IsRunning())
            {
                string lf = (roleLeft == ROLE_SEAT ? "agent" : "customer") + ".txt";
                string rf = (roleRight == ROLE_SEAT ? "agent" : "customer") + ".txt";
                lblAsrLeftFile.Text = lf;
                lblAsrRightFile.Text = rf;
            }
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            if (mixRecorder.IsRunning() == true)
            {
                MessageBox.Show("当前有录音正在进行，请先停止录音");
                return;
            }

            // 获取音频设备
            MMDevice leftDevice = _deviceLeft;
            MMDevice rightDevice = _deviceRight;

            if (leftDevice == null)
            {
                MessageBox.Show("音频设备未选择");
                return;
            }
            if (!IsMonoMode && rightDevice == null)
            {
                MessageBox.Show("音频设备未选择");
                return;
            }

            // 双声道模式：检测左右是否为同一设备
            if (!IsMonoMode && leftDevice != null && rightDevice != null
                && leftDevice.ID == rightDevice.ID)
            {
                var result = MessageBox.Show(
                    "左右声道选择了同一个音频设备（" + leftDevice.FriendlyName + "）。\n" +
                    "双声道录音需要两个不同的输出设备才能正常工作。\n\n" +
                    "是否继续？（左右将录制相同音频）",
                    "设备提示",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (result == DialogResult.No)
                    return;
            }

            string folderName = txtFolderName.Text.Trim();
            if (string.IsNullOrEmpty(folderName))
                folderName = $"{DateTime.Now:yyyy-MM-dd-HHmmss}";
            string folderPath = Path.Combine(config.SavePath, folderName);
            Directory.CreateDirectory(folderPath);
            _diagFolder = folderPath;

            // 必须在文件角色计算之前调用，否则 roleLeft/roleRight 为 null
            InitAsrRole();

            string leftRoleFile = (roleLeft == ROLE_SEAT ? "agent" : "customer");
            string rightRoleFile = (roleRight == ROLE_SEAT ? "agent" : "customer");

            string mixPath = Path.Combine(folderPath, "mix.wav");
            string leftPath = Path.Combine(folderPath, leftRoleFile + ".wav");
            string rightPath = Path.Combine(folderPath, rightRoleFile + ".wav");

            lblFileName.Text = folderName;
            lblAsrLeftFile.Text  = string.Empty;
            lblAsrRightFile.Text = string.Empty;

            txtAsrLeft.Reset();
            txtAsrRight.Reset();

            _diarizeSegments = null;
            _currentSpeaker = -1;
            _pendingSpeaker = -1;
            _pendingSpeakerCount = 0;
            _lastOnlineSpk = -1;
            _onlineHistory.Clear();
            _audioBuffer.Clear();
            _lastSentMs = 0;
            _audioStartOffsetMs = 0;
            _lastSentSpk = -1;
            _spkFrequency.Clear();
            _spkMappedLeft = -1;
            _spkMappedRight = -1;
            _spkMappingLocked = false;
            btnSwap.Visible = false;
            btnSave.Visible = false;

            // 重置说话人分离状态
            _mixPath = mixPath;

            txtTime.Text = "";

            asr.AsrServer? svrAsr = asr.AsrServer.Resolve(txtAsrSvrHost.Text, txtAsrSvrPort.Text, folderPath);
            _svrAsr = svrAsr;
            if (svrAsr == null)
            {
                if (txtAsrSvrHost.Text != string.Empty || txtAsrSvrPort.Text != string.Empty)
                {
                    MessageBox.Show($"ASR识别服务器 {txtAsrSvrHost.Text}:{txtAsrSvrPort.Text} 连接失败");
                    return;
                }
            }
            else
            {
                if (IsMonoMode)
                {
                    lblAsrLeftFile.Text = "agent.txt";
                    lblAsrRightFile.Text = "customer.txt";
                    asr_file_open(folderPath, "agent", "customer");
                }
                else
                {
                    lblAsrLeftFile.Text  = leftRoleFile + ".txt";
                    lblAsrRightFile.Text = rightRoleFile + ".txt";
                    asr_file_open(folderPath, leftRoleFile, rightRoleFile);
                }
            }

            // 单声道模式：启动 Sortformer + 两路 ASR（按说话人拆分音频）
            if (IsMonoMode && svrAsr != null)
            {
                try
                {
                    _diarizeWs = new DiarizeWsClient(txtAsrSvrHost.Text);
                    _diarizeWs.SentenceReceived += OnDiarizeSentence;
                    _diarizeWs.Connect();

                    // 创建左右两路 ASR 客户端
                    var svrLeft = new asr.AsrServer { Host = svrAsr.Host, Port = svrAsr.Port, asrFileNameBase = folderPath };
                    var svrRight = new asr.AsrServer { Host = svrAsr.Host, Port = svrAsr.Port, asrFileNameBase = folderPath };
                    _asrLeftClient = new AsrClient(svrLeft, "left", OnAsrChannelMessage);
                    _asrRightClient = new AsrClient(svrRight, "right", OnAsrChannelMessage);
                    _asrLeftClient.connect();
                    _asrRightClient.connect();
                    _asrChannelsConnected = true;
                    LogDiag(folderPath, "ASR|2CH-CONNECTED: left+right");

                    // OnMonoAudio：同步送 Sortformer + 缓冲音频
                    mixRecorder.OnMonoAudio = pcm =>
                    {
                        _diarizeWs.SendAudio(pcm);
                        lock (_audioBuffer)
                        {
                            int nowMs = (int)_swRecording.ElapsedMilliseconds;
                            if (_audioBuffer.Count == 0) _audioStartOffsetMs = nowMs;
                            _audioBuffer.Add((pcm, nowMs));
                            // 清理过期（超 1.5 秒）
                            while (_audioBuffer.Count > 0 && _audioBuffer[0].TimestampMs < nowMs - _bufferRetentionMs)
                                _audioBuffer.RemoveAt(0);
                        }
                    };

                    lblAsrLeft.Visible = true;
                    lblAsrRight.Visible = true;
                    lblAsrLeft.Text = "坐席";
                    lblAsrRight.Text = "用户";
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[Mono-2ch] setup failed: {ex.Message}");
                    _diarizeWs?.Close();
                    _diarizeWs = null;
                    MessageBox.Show($"两路ASR初始化失败:\n{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            try
            {
                if (IsMonoMode)
                {
                    _ignoreSec = (float)numIgnoreSeconds.Value;
                    // 传 null：不用 MixChannelRecorder 内部 ASR，我们已创建两路 ASR
                    mixRecorder.StartMono(leftDevice, mixPath, null, null,
                        vadIgnoreSeconds: 3f, diagFolder: folderPath,
                        asrIgnoreSeconds: _ignoreSec);
                }
                else
                    mixRecorder.Start(leftDevice, rightDevice, mixPath, leftPath, rightPath, svrAsr);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"启动录音失败:\n{ex}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                mixRecorder.Dispose();
            }
        }

        private void asr_file_open(string folderPath, string leftRoleFile, string rightRoleFile)
        {
            string leftPath = Path.Combine(folderPath, leftRoleFile + ".txt");
            string rightPath = Path.Combine(folderPath, rightRoleFile + ".txt");
            File.WriteAllText(leftPath, $"[ROLE:{roleLeft}]\r\n");
            File.WriteAllText(rightPath, $"[ROLE:{roleRight}]\r\n");

            asr_json_file_open(folderPath);
        }

        private void asr_file_open_mono(string folderPath)
        {
            string path = Path.Combine(folderPath, "mix.txt");
            File.WriteAllText(path, "[MONO]\r\n");

            asr_json_file_open(folderPath);
        }

        private void asr_json_file_open(string folderPath)
        {
            asrJsonFile = Path.Combine(folderPath, "mix.json");
            _jsonEntryCount = 0;
            // JSONL 格式：每行一个 JSON 对象，无需数组括号，实时可读
            File.WriteAllText(asrJsonFile, string.Empty);
            LogDiag(folderPath, $"JSON|OPEN: {asrJsonFile}");
        }

        private void asr_json_file_close()
        {
            // JSONL 无需关闭标记，直接清空引用
            asrJsonFile = null;
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            if (mixRecorder.IsRunning() == false)
            {
                MessageBox.Show("当前没有在录音，无需停止录音");
                return;
            }

            btnStart.Enabled = false;
            btnStop.Enabled = false;
            bool isMono = IsMonoMode;

            if (isMono)
            {
                lblAsrLeft.Visible = true;
                lblAsrRight.Visible = true;
                btnSwap.Visible = true;
                btnSave.Visible = true;
            }

            string host = txtAsrSvrHost.Text;
            Task.Run(async () =>
            {
                mixRecorder.Stop();

                if (_diarizeWs != null)
                {
                    mixRecorder.OnMonoAudio = null;
                    _diarizeWs.Close();
                    _diarizeWs = null;
                }
                _syncContext.Post(_ =>
                {
                    if (isMono)
                    {
                        txtAsrLeft.FlushOnline();
                        txtAsrRight.FlushOnline();
                    }
                    if (!isMono)
                        asr_json_file_close();
                    lblFileName.Text = "";
                    if (!isMono)
                    {
                        lblAsrLeftFile.Text = "";
                        lblAsrRightFile.Text = "";
                    }
                    if (isMono)
                    {
                        lblAsrLeft.Visible = false;
                        lblAsrRight.Visible = false;
                    }
                    btnStart.Enabled = true;
                    btnStop.Enabled = true;
                }, null);
            });
        }

        private void timerClock_Tick(object? sender, EventArgs e)
        {
            txtTime.Text = $"{_swRecording.Elapsed:mm\\:ss}";
        }

        // ══════════ 自动录制：麦克风电平检测 → 自动启停 ══════════

        private void InitAutoMonitor()
        {
            _autoPeak = 0;
            _autoEnergyAboveMs = 0;
            _autoSilenceMs = 0;
        }

        private void UpdateAutoStatus(bool isRecording, float peak)
        {
            var chk = tabMono.Controls.OfType<CheckBox>().FirstOrDefault(c => c.Text.StartsWith("自动录制"));
            if (chk == null) return;
            string status = isRecording ? "录制中" : (_autoEnergyAboveMs > 0 ? $"有声 {_autoEnergyAboveMs}ms" : "监听中");
            chk.Text = $"自动录制 [{status}] 峰值{peak:F3}";
        }

        private void autoTimer_Tick(object? sender, EventArgs e)
        {
            if (!_autoMode) return;

            try
            {
                float peak = _autoPeak;
                _autoPeak = 0; // 重置，等下波 OnVolumeChanged 更新
                bool isRecording = mixRecorder.IsRunning();

                UpdateAutoStatus(isRecording, peak);

                if (!isRecording)
                {
                    if (peak >= AUTO_ENERGY_THRESHOLD)
                    {
                        _autoEnergyAboveMs += 200;
                        _autoSilenceMs = 0;
                        if (_autoEnergyAboveMs >= AUTO_START_MS)
                        {
                            _autoEnergyAboveMs = 0;
                            Debug.WriteLine($"[Auto] START peak={peak:F3}");
                            _syncContext.Post(_ => btnStart.PerformClick(), null);
                        }
                    }
                    else
                    {
                        _autoEnergyAboveMs = 0;
                    }
                }
                else
                {
                    if (peak < AUTO_ENERGY_THRESHOLD)
                    {
                        _autoSilenceMs += 200;
                        int stopSec = (int)(_numAutoStopSec?.Value ?? 10);
                        if (_autoSilenceMs >= stopSec * 1000)
                        {
                            _autoSilenceMs = 0;
                            Debug.WriteLine($"[Auto] STOP silence={stopSec}s");
                            _syncContext.Post(_ => btnStop.PerformClick(), null);
                        }
                    }
                    else
                    {
                        _autoSilenceMs = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AutoTimer] {ex.Message}");
            }
        }

        private void recorder_RecordingStateChanged(bool isRecording)
        {
            _syncContext.Post(_ =>
            {
                btnStart.Enabled = !isRecording;
                btnStop.Enabled = isRecording;
                tabMode.Enabled = !isRecording;
                if (isRecording)
                {
                    _swRecording.Restart();
                    _timerClock.Start();
                    _lastOnlineSpk = -1;
                }
                else
                {
                    _timerClock.Stop();
                    _swRecording.Stop();
                    // 关闭两路 ASR
                    if (_asrChannelsConnected)
                    {
                        _asrLeftClient?.final();
                        _asrRightClient?.final();
                        Thread.Sleep(500);
                        _asrLeftClient?.close();
                        _asrRightClient?.close();
                        _asrChannelsConnected = false;
                    }
                    txtTime.Text = $"{_swRecording.Elapsed:mm\\:ss}";
                }
            }, null);
        }

        private static void LogDiag(string folder, string msg)
        {
            try { File.AppendAllText(Path.Combine(folder, "diag.log"), msg + "\r\n"); }
            catch { }
        }

        private void tabMode_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (IsMonoMode)
            {
                lblAsrLeft.Visible = false;
                lblAsrRight.Visible = false;
                label2.Visible = false;
                label3.Visible = false;
                panel1.Visible = false;
                panel2.Visible = false;
            }
            else
            {
                lblAsrLeft.Text = "左声道";
                lblAsrRight.Text = "右声道";
                lblAsrLeft.Visible = true;
                lblAsrRight.Visible = true;
                label2.Visible = true;
                label3.Visible = true;
                panel1.Visible = true;
                panel2.Visible = true;
            }
        }


        private void asr_message_updated(string channel, string json, string asrNameBase)
        {
            _syncContext.Post(_ =>
            {
                try
                {
                AsrMessage? msg = AsrMessage.ResolveFromJson(channel, json);
                if (msg == null)
                    return;

                // 诊断：记录所有通道的离线消息 JSON
                if (msg.IsOffline() && msg.IsFinal)
                    LogDiag(asrNameBase, $"JSON|{channel}|OFFLINE|{json.Substring(0, Math.Min(json.Length, 500))}");

                switch (channel)
                {
                    case "left":
                        msg.Role = roleLeft;
                        {
                            string file = (roleLeft == ROLE_SEAT ? "agent" : "customer") + ".txt";
                            asr_message_text(txtAsrLeft, msg, Path.Combine(asrNameBase, file));
                        }
                        break;
                    case "right":
                        msg.Role = roleRight;
                        {
                            string file = (roleRight == ROLE_SEAT ? "agent" : "customer") + ".txt";
                            asr_message_text(txtAsrRight, msg, Path.Combine(asrNameBase, file));
                        }
                        break;
                    case "mono":
                        // 两路 ASR 模式下 mono 通道不再使用，忽略
                        break;
                }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[ASR-Handler] {ex}");
                    LogDiag(asrNameBase, $"ERROR|{ex.GetType().Name}|{ex.Message}|{ex.StackTrace}");
                }
            }, null);
        }

        private void asr_message_text(AsrTextBox txtAsr, AsrMessage msg, string asrChannelFile)
        {
            if (msg.IsOffline() == false)
            {
                // 在线结果：仅 UI 显示，不存档
                asr_message_text_online(txtAsr, msg.Text);
                return;
            }

            // 离线结果：UI 更新 + TXT/JSON 按标点拆句存档
            if (msg.IsTimestamp() == false)
            {
                asr_message_text_offline(txtAsr, msg, asrChannelFile);
            }
            else
            {
                asr_message_text_offline_timestamp(txtAsr, msg, asrChannelFile);
            }
        }

        private void asr_message_text_online(AsrTextBox asrText, string? text)
        {
            if (text == null)
                return;
            asrText.updateOnline(text);
        }

        // ── 服务端说话人分离 ──

        /// <summary>切掉 WAV 开头 skipSec 秒，写入新文件</summary>
        private static void TrimWavStart(string inputPath, string outputPath, float skipSec)
        {
            byte[] allBytes = File.ReadAllBytes(inputPath);

            // 从 WAV header 读取声道数（偏移 22，2 bytes）
            int channels = BitConverter.ToInt16(allBytes, 22);
            if (channels < 1) channels = 1;
            int sampleRate = BitConverter.ToInt32(allBytes, 24);
            int bitsPerSample = BitConverter.ToInt16(allBytes, 34);
            int bytesPerSec = sampleRate * channels * (bitsPerSample / 8);
            int skipBytes = (int)(skipSec * bytesPerSec);

            // 找 "data" chunk 位置
            int pos = 12;
            int dataOffset = 44;
            while (pos + 8 <= allBytes.Length)
            {
                string chunkId = Encoding.ASCII.GetString(allBytes, pos, 4);
                int chunkSize = BitConverter.ToInt32(allBytes, pos + 4);
                if (chunkId == "data")
                {
                    dataOffset = pos;
                    break;
                }
                pos += 8 + chunkSize;
            }

            int headerSize = dataOffset + 8;
            int dataSize = allBytes.Length - headerSize;
            if (skipBytes >= dataSize)
                skipBytes = dataSize > 0 ? dataSize - bytesPerSec : 0;
            if (skipBytes < 0) skipBytes = 0;
            int newDataSize = dataSize - skipBytes;

            using var fs = new FileStream(outputPath, FileMode.Create);
            fs.Write(allBytes, 0, dataOffset + 4);
            byte[] sizeBytes = BitConverter.GetBytes(newDataSize);
            fs.Write(sizeBytes, 0, 4);
            fs.Write(allBytes, headerSize + skipBytes, newDataSize);
            fs.Seek(4, SeekOrigin.Begin);
            byte[] riffSize = BitConverter.GetBytes((uint)fs.Length - 8);
            fs.Write(riffSize, 0, 4);
        }

        private static int FindSpeakerForTime(int startMs, int endMs, List<(int Start, int End, int Spk)> segments)
        {
            if (startMs < 0 || endMs < 0) return 0;

            int bestOverlap = 0;
            int bestSpk = 0;
            foreach (var (segStart, segEnd, spk) in segments)
            {
                int overlap = Math.Min(endMs, segEnd) - Math.Max(startMs, segStart);
                if (overlap > bestOverlap)
                {
                    bestOverlap = overlap;
                    bestSpk = spk;
                }
            }
            return bestSpk;
        }

        private void btnSwap_Click(object sender, EventArgs e)
        {
            // 交换角色
            (roleLeft, roleRight) = (roleRight, roleLeft);
            // 同步 radio button
            bool leftWasSeat = rdLeftSeat.Checked;
            bool rightWasSeat = rdRightSeat.Checked;
            rdLeftSeat.Checked = rightWasSeat;
            rdLeftUser.Checked = !rightWasSeat;
            rdRightSeat.Checked = leftWasSeat;
            rdRightUser.Checked = !leftWasSeat;
            // 交换面板离线文字
            (txtAsrLeft.offline, txtAsrRight.offline) = (txtAsrRight.offline, txtAsrLeft.offline);
            txtAsrLeft.RefreshText();
            txtAsrRight.RefreshText();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (_diagFolder == null) return;

            string leftRole = roleLeft;
            string rightRole = roleRight;
            string leftText = txtAsrLeft.offline;
            string rightText = txtAsrRight.offline;

            if (string.IsNullOrEmpty(leftText) && string.IsNullOrEmpty(rightText)) return;

            File.WriteAllText(Path.Combine(_diagFolder, "agent.txt"), $"[ROLE:{ROLE_SEAT}]\r\n");
            File.WriteAllText(Path.Combine(_diagFolder, "customer.txt"), $"[ROLE:{ROLE_USER}]\r\n");

            void SavePanel(string text, string role)
            {
                if (string.IsNullOrEmpty(text)) return;
                string file = (role == ROLE_SEAT ? "agent" : "customer") + ".txt";
                File.AppendAllText(Path.Combine(_diagFolder, file), text + "\r\n");
                // JSON 已实时写入，不再重复
            }

            SavePanel(leftText, leftRole);
            SavePanel(rightText, rightRole);

            btnSwap.Visible = false;
            btnSave.Visible = false;
            lblAsrLeftFile.Text = "";
            lblAsrRightFile.Text = "";
        }

        private static string FormatTimestamp(int startMs, int endMs)
        {
            string Fmt(int ms) => $"{(ms / 1000) / 60:D2}:{(ms / 1000) % 60:D2}";
            return $"[{Fmt(startMs)}-{Fmt(endMs)}]";
        }

        private void OnDiarizeSentence(string json)
        {
            var segments = new List<(int Start, int End, int Spk, string Text)>();
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.GetProperty("status").GetString() != "ok") return;
                foreach (var sent in root.GetProperty("sentences").EnumerateArray())
                {
                    int spk = sent.GetProperty("spk").GetInt32();
                    int start = sent.GetProperty("start").GetInt32();
                    int end = sent.GetProperty("end").GetInt32();
                    string text = "";
                    if (sent.TryGetProperty("text", out var tp)) text = tp.GetString() ?? "";
                    segments.Add((start, end, spk, text));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DiarizeSentence] parse error: {ex.Message}");
                return;
            }
            if (segments.Count == 0) return;

            _syncContext.Post(_ =>
            {
                _diarizeSegments ??= new();
                var segDescs = string.Join("|", segments.Select(s => $"{s.Start}-{s.End}:spk{s.Spk}"));
                LogDiag(_diagFolder, $"SORTFORMER|{segDescs}");

                int latestEnd = 0, latestSpk = -1;
                foreach (var (start, end, spk, _) in segments)
                {
                    _diarizeSegments.Add((start, end, spk));
                    if (end > latestEnd) { latestEnd = end; latestSpk = spk;
                    }
                    // 更新 _pendingSpeaker（忽略 spk>=2 的噪音误判）
                    if (spk < 2 && spk != _pendingSpeaker)
                    {
                        _pendingSpeakerCount = (spk == _pendingSpeaker) ? _pendingSpeakerCount + 1 : 1;
                        _pendingSpeaker = spk;
                    }
                }
                if (_pendingSpeakerCount >= SPEAKER_DEBOUNCE)
                    _currentSpeaker = _pendingSpeaker;

                // ── 核心：按 Sortformer 标签拆分缓冲音频，发送到对应 ASR 通道 ──
                if (_asrChannelsConnected && segments.Count > 0)
                {
                    int segEnd = segments[segments.Count - 1].End;
                    SendBufferedAudio(segEnd);
                }

                LogDiag(_diagFolder, $"DIAR|segs={segments.Count}|latestSpk={latestSpk}|elapsed={_swRecording.Elapsed.TotalSeconds:F0}s");
            }, null);
        }

        private int _lastSentSpk = -1; // 上次发送的说话人通道

        /// <summary>按 Sortformer 段标签拆分缓冲音频，发到左右 ASR</summary>
        private void SendBufferedAudio(int upToMs)
        {
            if (_asrLeftClient == null || _asrRightClient == null) return;
            // Sortformer 时间 + 音频起始偏移 = _swRecording 时间
            int adjustedUpTo = upToMs + _audioStartOffsetMs;
            int adjustedStart = _lastSentMs > 0 ? _lastSentMs + _audioStartOffsetMs : adjustedUpTo - _bufferRetentionMs;
            if (adjustedStart < 0) adjustedStart = 0;

            List<(byte[] Pcm, int TsMs)> chunks;
            lock (_audioBuffer)
            {
                chunks = _audioBuffer.Where(c => c.TimestampMs >= adjustedStart && c.TimestampMs < adjustedUpTo).ToList();
            }

            int sentLeft = 0, sentRight = 0;
            foreach (var (pcm, tsMs) in chunks)
            {
                int spk = LookupSpeakerAtTime(tsMs);
                // 过滤 spk>=2（噪音误判），沿用上一个说话人
                if (spk >= 2) spk = -1;
                int routeSpk = MapSpeaker(spk >= 0 ? spk : _pendingSpeaker);

                // 说话人切换 → 给旧通道发 ForceSegmentBreak，触发离线修正
                if (_lastSentSpk >= 0 && routeSpk != _lastSentSpk)
                {
                    var oldClient = _lastSentSpk == 1 ? _asrRightClient : _asrLeftClient;
                    oldClient.forceSegmentBreak();
                    LogDiag(_diagFolder, $"ASR|BREAK: spk{_lastSentSpk}→spk{routeSpk} @{tsMs}ms");
                }

                if (routeSpk == 1)
                {
                    _asrRightClient.sendAudioChunk(new record.AudioChunk { Buffer = pcm, Length = pcm.Length });
                    sentRight++;
                }
                else
                {
                    _asrLeftClient.sendAudioChunk(new record.AudioChunk { Buffer = pcm, Length = pcm.Length });
                    sentLeft++;
                }
                _lastSentSpk = routeSpk;
            }

            if (sentLeft + sentRight > 0)
            {
                _lastSentMs = upToMs;
                LogDiag(_diagFolder, $"ASR|SPLIT: start={adjustedStart}ms upTo={adjustedUpTo}ms (sortformer upTo={upToMs}ms offset={_audioStartOffsetMs}ms) L={sentLeft} R={sentRight}");
            }
        }

        /// <summary>从 Sortformer 时间线查指定时刻的说话人</summary>
        private int LookupSpeakerAtTime(int timestampMs)
        {
            if (_diarizeSegments == null || _diarizeSegments.Count == 0) return -1;
            for (int i = _diarizeSegments.Count - 1; i >= 0; i--)
            {
                var (start, end, spk) = _diarizeSegments[i];
                if (timestampMs >= start && timestampMs < end) return spk;
            }
            return _diarizeSegments[_diarizeSegments.Count - 1].Spk;
        }

        /// <summary>两路 ASR 消息处理器：直接路由到左右面板</summary>
        private void OnAsrChannelMessage(object? sender, asr.AsrMessageEventArgs e)
        {
            asr_message_updated(e.Channel, e.Json, e.asrFileNameBase);
        }

        private void asr_message_text_offline(AsrTextBox txtAsr, AsrMessage msg, string asrChannelFile)
        {
            if (msg.Text == null)
                return;

            string text = msg.Text;
            // 去掉开头标点（2pass-offline 有时会把上段的尾标点带到开头）
            (_, text) = ExtractLeadingPunctuation(text);
            if (text.Length == 0) return;

            // UI 显示按句号换行，末尾去除多余换行
            string displayText = text.Replace("。", "。\r\n").Replace("？", "？\r\n").Replace("！", "！\r\n").TrimEnd('\r', '\n');
            txtAsr.updateOffline(displayText);

            // TXT + JSON：按标点拆句保存
            SaveOfflineSentences(msg, asrChannelFile);
        }

        private void SaveOfflineSentences(AsrMessage msg, string filePath)
        {
            string text = msg.Text;
            if (text == null) return;

            // 先去掉整个文本开头的标点（2pass-offline 有时会把上一段的尾标点带到开头）
            (_, text) = ExtractLeadingPunctuation(text);
            if (text.Length == 0) return;

            // C++ 运行时每个 2pass-offline 是独立分段，不重叠
            // 直接按标点拆句保存，不做长度去重
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '。' || text[i] == '？' || text[i] == '！')
                {
                    string sentence = text.Substring(start, i - start + 1);
                    // 去掉句首标点
                    (_, sentence) = ExtractLeadingPunctuation(sentence);
                    if (sentence.Length > 0)
                    {
                        File.AppendAllText(filePath, sentence + "\r\n\r\n");
                        AppendJsonSentence(msg.Role, sentence);
                    }
                    start = i + 1;
                }
            }

            // 保存末尾不含标点符号的剩余内容
            if (start < text.Length)
            {
                string last = text.Substring(start);
                (_, last) = ExtractLeadingPunctuation(last);
                if (last.Length > 0)
                {
                    File.AppendAllText(filePath, last + "\r\n\r\n");
                    AppendJsonSentence(msg.Role, last);
                }
            }
        }

        private void AppendJsonSentence(string role, string sentence)
        {
            if (asrJsonFile == null) return;
            // 使用录音时间戳（从开始到当前）
            string elapsed = _swRecording.Elapsed.ToString(@"mm\:ss\.fff");
            var entry = new
            {
                role = role ?? "",
                text = sentence,
                time = elapsed
            };
            string json = JsonSerializer.Serialize(entry, new JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All)
            });
            File.AppendAllText(asrJsonFile, json + "\r\n");
            _jsonEntryCount++;
            LogDiag(Path.GetDirectoryName(asrJsonFile) ?? "", $"JSON|WRITE #{_jsonEntryCount}: {json}");
        }

        private void asr_message_text_offline_timestamp(AsrTextBox txtAsr, AsrMessage msg, string asrChannelFile)
        {
            string? pendingPunc = null; // 暂存待拼接的标点

            foreach (var sentence in msg.SentenceList)
            {
                bool flagNewLine = false;
                if (txtAsr.lastSentenceEnd == 0)
                    flagNewLine = true;
                if (sentence.Start - txtAsr.lastSentenceEnd > 50)
                    flagNewLine = true;

                // 纯标点元素（无音频对应）：攒起来拼到下一个有文字的句子上
                if (sentence.Start == -1 && sentence.End == -1)
                {
                    pendingPunc = (pendingPunc ?? "") + (sentence.Punctuation ?? "");
                    continue;
                }

                string asrText = string.Empty;
                if (flagNewLine == false)
                    asrText += (pendingPunc ?? "") + sentence.Text;
                else
                    asrText += "\r\n" + asr_message_text_timestamp(sentence.Start) + " - " + (pendingPunc ?? "") + sentence.Text + sentence.Punctuation;
                pendingPunc = null;

                // 去掉开头标点（防御性处理）
                (_, asrText) = ExtractLeadingPunctuation(asrText);

                if (asrText != string.Empty)
                {
                    txtAsr.updateOffline(asrText);
                    File.AppendAllText(asrChannelFile, asrText + "\r\n\r\n");
                    AppendJsonSentence(msg.Role, asrText.Replace("\r\n", ""));
                }
            }
        }

        private string asr_message_text_timestamp(int ts, int secWidth = 5, int msWidth = 3)
        {
            TimeSpan timeSpan = TimeSpan.FromMilliseconds(ts);

            string txt = timeSpan.ToString(@"hh\:mm\:ss\.fff");

            return txt.Replace("00:", "--:");
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                config.DeviceLeft = (_deviceLeft==null ? String.Empty : _deviceLeft.ID);
                config.DeviceRight = (_deviceRight==null ? String.Empty : _deviceRight.ID);

                config.SavePath = txtSavePath.Text;
                config.AsrServerHost = txtAsrSvrHost.Text;
                config.AsrServerPort = txtAsrSvrPort.Text;

                config.AsrMode = IsMonoMode ? RecordingMode.Mono : RecordingMode.Stereo;
                InitAsrRole();
                config.AsrLeftRole   = roleLeft;
                config.AsrRightRole  = roleRight;

                AppConfig.SaveConfig(System.AppContext.BaseDirectory, config);

                if (mixRecorder.IsRunning())
                {
                    _timerClock.Stop();
                    var stopTask = Task.Run(() => { try { mixRecorder.Stop(); } catch { } });
                    stopTask.Wait(8000);
                }
                asr_json_file_close();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Shutdown] {ex}");
            }
        }

        private void SelectDevice(Label lbl, ref MMDevice? currentDevice)
        {
            var form = new AudioDeviceSelectForm();
            form.StartPosition = FormStartPosition.CenterParent;
            if (form.selectDevice() == DialogResult.OK)
            {
                var deviceNew = form.SelectedDevice;
                AudioVolumeMonitor.UnMonitor(currentDevice, OnVolumeChanged);
                AudioVolumeMonitor.Monitor(deviceNew, OnVolumeChanged);
                currentDevice = deviceNew;
                UpdateDeviceLabel(lbl, deviceNew);
                lblVolLeft.Text = "0%";
                lblVolMono.Text = "0%";
            }
        }

        private void lblDevLeft_DoubleClick(object sender, EventArgs e)
        {
            SelectDevice(lblDevLeft, ref _deviceLeft);
            lblDevMono.Text = lblDevLeft.Text; // 同步单声道页标签
        }

        private void lblDevRight_DoubleClick(object sender, EventArgs e)
        {
            SelectDevice(lblDevRight, ref _deviceRight);
        }

        private void lblDevMono_DoubleClick(object? sender, EventArgs e)
        {
            SelectDevice(lblDevMono, ref _deviceLeft);
            lblDevLeft.Text = lblDevMono.Text; // 同步双声道页标签
        }

        private void btnSavePath_Click(object sender, EventArgs e)
        {
            var dlgFolder = new FolderBrowserDialog();
            dlgFolder.Description = "请选择目录";
            dlgFolder.ShowNewFolderButton = true;
            if (dlgFolder.ShowDialog() == DialogResult.OK)
            {
                config.SavePath = dlgFolder.SelectedPath;
                txtSavePath.Text = dlgFolder.SelectedPath;
            }
        }

        private void btnOpenPath_Click(object sender, EventArgs e)
        {
            try
            {
                // 使用资源管理器打开指定目录
                Process.Start("explorer.exe", config.SavePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法打开目录: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void rdLeftSeat_Click(object sender, EventArgs e)
        {
            rdRightUser.Checked = true;
            InitAsrRole();
        }

        private void rdLeftUser_Click(object sender, EventArgs e)
        {
            rdRightSeat.Checked = true;
            InitAsrRole();
        }

        private void rdRightSeat_Click(object sender, EventArgs e)
        {
            rdLeftUser.Checked = true;
            InitAsrRole();
        }

        private void rdRightUser_Click(object sender, EventArgs e)
        {
            rdLeftSeat.Checked = true;
            InitAsrRole();
        }

        private void setRoleRadioColor(RadioButton rd)
        {
            rd.ForeColor = (rd.Checked ? Color.FromArgb(0, 0, 0) : Color.FromArgb(153, 153, 153));
        }

        private void rdLeftSeat_CheckedChanged(object sender, EventArgs e)
        {
            setRoleRadioColor(rdLeftSeat);
        }

        private void rdLeftUser_CheckedChanged(object sender, EventArgs e)
        {
            setRoleRadioColor(rdLeftUser);
        }

        private void rdRightSeat_CheckedChanged(object sender, EventArgs e)
        {
            setRoleRadioColor(rdRightSeat);
        }

        private void btnClearAsr_Click(object sender, EventArgs e)
        {
            txtAsrLeft.Reset();
            txtAsrRight.Reset();
        }

        private void rdRightUser_CheckedChanged(object sender, EventArgs e)
        {
            setRoleRadioColor(rdRightUser);
        }

        /// <summary>从 FunASR timestamp 字符串解析第一个起始毫秒</summary>
        private static int ParseTimestampStart(string tsList)
        {
            tsList = tsList.Trim();
            if (tsList.StartsWith("[["))
            {
                int end = tsList.IndexOf(']', 2);
                if (end > 2)
                {
                    string pair = tsList.Substring(2, end - 2);
                    string[] parts = pair.Split(',');
                    if (parts.Length >= 1 && int.TryParse(parts[0], out int ms))
                        return ms;
                }
            }
            return 0;
        }

        /// <summary>
        /// 从 Sortformer 时间线最新点倒推 delayMs 毫秒，找到当时的 raw 说话人
        /// </summary>
        private int _getSpeakerAtDelay(int delayMs)
        {
            if (_diarizeSegments == null || _diarizeSegments.Count == 0)
                return _currentSpeaker >= 0 ? _currentSpeaker : 0;

            int latestEnd = _diarizeSegments[_diarizeSegments.Count - 1].End;
            int targetTime = Math.Max(0, latestEnd - delayMs);

            for (int i = _diarizeSegments.Count - 1; i >= 0; i--)
            {
                if (_diarizeSegments[i].Start <= targetTime && targetTime < _diarizeSegments[i].End)
                    return _diarizeSegments[i].Spk;
            }

            return _diarizeSegments[0].Spk;
        }

        private void _updateSpkMapping()
        {
            if (_spkMappingLocked || _spkFrequency.Count < 2) return;

            var sorted = _spkFrequency.OrderByDescending(kv => kv.Value).Take(2).ToList();
            int newRight = sorted[0].Key;  // 出现最多 → 右面板（用户，通常话多）
            int newLeft = sorted[1].Key;   // 第二多 → 左面板（坐席）

            if (newRight != _spkMappedRight || newLeft != _spkMappedLeft)
            {
                LogDiag(_diagFolder, $"MAP|changed: left=spk{newLeft}({sorted[1].Value}) right=spk{newRight}({sorted[0].Value}) | old: left={_spkMappedLeft} right={_spkMappedRight}");
                _spkMappedRight = newRight;
                _spkMappedLeft = newLeft;
            }

            // 录音开始 60 秒后锁定映射，防止后续噪音干扰
            if (_swRecording.Elapsed.TotalSeconds >= 60 && !_spkMappingLocked)
            {
                _spkMappingLocked = true;
                LogDiag(_diagFolder, $"MAP|LOCKED: left=spk{_spkMappedLeft}({_spkFrequency[_spkMappedLeft]}) right=spk{_spkMappedRight}({_spkFrequency[_spkMappedRight]})");
            }
        }

        /// <summary>Sortformer raw spk 固定映射: spk0→左, spk1→右</summary>
        private int MapSpeaker(int rawSpk)
        {
            return rawSpk == 0 ? 0 : 1;
        }


        private static (string leadingPunc, string cleanText) ExtractLeadingPunctuation(string text)
        {
            if (string.IsNullOrEmpty(text)) return ("", text);
            int i = 0;
            while (i < text.Length && (text[i] == '。' || text[i] == '，' || text[i] == '？' || text[i] == '！' || text[i] == '、' || text[i] == '；' || text[i] == '：' || text[i] == '…'))
                i++;
            return i == 0 ? ("", text) : (text.Substring(0, i), text.Substring(i));
        }

        /// <summary>
        /// 通过文本内容匹配确定离线消息属于左(0)还是右(1)说话人。
        /// 离线消息是已正确路由的在线消息的标点修正版，文本重叠度高的即为正确说话人。
        /// 不依赖时间推测，不受离线延迟变化影响。
        /// </summary>
        private int _matchOfflineSpeaker(string offlineText)
        {
            var cleanOffline = StripPunctuation(offlineText);
            var leftOnline = StripPunctuation(txtAsrLeft.online ?? "");
            var rightOnline = StripPunctuation(txtAsrRight.online ?? "");

            float leftBest = BigramOverlapRatio(cleanOffline, leftOnline);
            float rightBest = BigramOverlapRatio(cleanOffline, rightOnline);

            // 也搜索已被清空的在线文本历史
            for (int i = _onlineHistory.Count - 1; i >= 0; i--)
            {
                var (text, spk) = _onlineHistory[i];
                float overlap = BigramOverlapRatio(cleanOffline, StripPunctuation(text));
                if (spk == 0 && overlap > leftBest) leftBest = overlap;
                if (spk == 1 && overlap > rightBest) rightBest = overlap;
            }

            if (rightBest > leftBest) return 1;
            if (leftBest > rightBest) return 0;
            if (leftBest == 0 && rightBest == 0 && !string.IsNullOrEmpty(leftOnline) && string.IsNullOrEmpty(rightOnline))
                return 0;
            if (leftBest == 0 && rightBest == 0 && string.IsNullOrEmpty(leftOnline) && !string.IsNullOrEmpty(rightOnline))
                return 1;

            return _currentSpeaker >= 0 ? MapSpeaker(_currentSpeaker) : 0;
        }

        private void SaveOnlineToHistory(string onlineText, int spk)
        {
            if (string.IsNullOrEmpty(onlineText)) return;
            _onlineHistory.Add((onlineText, spk));
            if (_onlineHistory.Count > 10)
                _onlineHistory.RemoveAt(0);
        }

        private static string StripPunctuation(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
                if (c > 127 || (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                    sb.Append(c);
            return sb.ToString();
        }

        /// <summary>计算 b 中有多少比例的二元组（相邻两字）出现在 a 中</summary>
        private static float BigramOverlapRatio(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || b.Length < 2)
                return 0;

            var bigrams = new HashSet<string>();
            for (int i = 0; i < a.Length - 1; i++)
                bigrams.Add(a.Substring(i, 2));

            int total = 0, matched = 0;
            for (int i = 0; i < b.Length - 1; i++)
            {
                total++;
                if (bigrams.Contains(b.Substring(i, 2)))
                    matched++;
            }

            return total > 0 ? (float)matched / total : 0;
        }

    }
}
