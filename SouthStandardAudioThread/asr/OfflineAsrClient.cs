using System;
using System.Diagnostics;
using System.Text.Json;
using System.Threading;
using WebSocketSharp;

namespace SouthStandardAudioThread.asr
{
    /// <summary>
    /// One-shot ASR client for a single speech segment.
    /// </summary>
    internal class OfflineAsrClient
    {
        private readonly AsrServer _svr;
        private readonly string _channelName;

        public OfflineAsrClient(AsrServer svr, string channelName)
        {
            _svr = svr;
            _channelName = channelName;
        }

        public string? Recognize(byte[] pcm, int timeoutMs = 15000)
        {
            string? resultText = null;
            var gotFirstResult = new ManualResetEventSlim();
            DateTime lastResultUtc = DateTime.MinValue;

            var url = $"ws://{_svr.Host}:{_svr.Port}";
            using var ws = new WebSocket(url);
            ws.WaitTime = TimeSpan.FromSeconds(3);

            ws.OnMessage += (s, e) =>
            {
                if (!e.IsText) return;
                try
                {
                    using var doc = JsonDocument.Parse(e.Data);
                    var root = doc.RootElement;
                    string? mode = null;
                    if (root.TryGetProperty("mode", out var modeEl))
                        mode = modeEl.GetString();
                    string? text = null;
                    if (root.TryGetProperty("text", out var textEl))
                        text = textEl.GetString();

                    if (mode == "2pass-offline" || mode == "offline")
                    {
                        if (!string.IsNullOrEmpty(text))
                            resultText = text;
                        lastResultUtc = DateTime.UtcNow;
                        gotFirstResult.Set();
                    }
                }
                catch { }
            };

            try
            {
                ws.Connect();

                string initMsg = $@"{{
                    ""mode"": ""2pass"",
                    ""chunk_size"": [5, 10, 5],
                    ""chunk_interval"": 15,
                    ""wav_name"": ""{_channelName}"",
                    ""is_speaking"": true
                }}";
                ws.Send(initMsg);
                ws.Send(pcm);
                ws.Send("{\"is_speaking\": false}");

                if (!gotFirstResult.Wait(timeoutMs))
                {
                    Debug.WriteLine($"[OfflineASR:{_channelName}] no result within {timeoutMs}ms");
                    return null;
                }

                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 3000)
                {
                    if ((DateTime.UtcNow - lastResultUtc).TotalMilliseconds > 800)
                        break;
                    Thread.Sleep(100);
                }

                Debug.WriteLine($"[OfflineASR:{_channelName}] result len={(resultText?.Length ?? 0)}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OfflineASR:{_channelName}] error: {ex.Message}");
            }

            return resultText;
        }
    }
}
