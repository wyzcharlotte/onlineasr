using SouthStandardAudioThread.record;
using System;
using System.Diagnostics;
using System.Text.Json;
using System.Threading;
using WebSocketSharp;

namespace SouthStandardAudioThread.asr
{
    internal class AsrClient
    {
        private static int chunk_interval = 15;
        private static int[] chunk_size = new int[] { 5, 10, 5 };

        private EventHandler<AsrMessageEventArgs> _msgHandler;
        private string channel;
        private string _url;
        private string _fileNameBase;
        private WebSocket _ws;
        private SynchronizationContext? _syncCtx;

        public AsrClient(AsrServer svcAsr, string channel, EventHandler<AsrMessageEventArgs> handler)
        {
            this._msgHandler = handler;
            this.channel = channel;
            this._url = $"ws://{svcAsr.Host}:{svcAsr.Port}";
            this._fileNameBase = svcAsr.asrFileNameBase;
            this._syncCtx = SynchronizationContext.Current;
        }

        public void connect()
        {
            _ws = new WebSocket(_url);
            _ws.WaitTime = TimeSpan.FromSeconds(5);
            _ws.OnMessage += (s, e) =>
            {
                if (e.IsText)
                {
                    var text = e.Data;
                    if (_syncCtx != null)
                        _syncCtx.Post(_ => onMessage(text, _fileNameBase), null);
                    else
                        onMessage(text, _fileNameBase);
                }
            };
            _ws.OnError += (s, e) =>
                Debug.WriteLine($"[AsrClient:{channel}] error: {e.Message}");
            _ws.OnClose += (s, e) =>
                Debug.WriteLine($"[AsrClient:{channel}] closed: {e.Code} {e.Reason}");

            _ws.Connect();

            // Win7 上 Connect() 返回后状态可能未立即更新，等待确认
            for (int retry = 0; retry < 20 && _ws.ReadyState != WebSocketState.Open; retry++)
                Thread.Sleep(25);
            if (_ws.ReadyState != WebSocketState.Open)
                throw new InvalidOperationException($"WebSocket 状态异常: {_ws.ReadyState}");

            string firstbuff = $@"{{
                ""mode"": ""2pass"",
                ""chunk_size"": [{chunk_size[0]}, {chunk_size[1]}, {chunk_size[2]}],
                ""chunk_interval"": {chunk_interval},
                ""wav_name"": ""{channel}"",
                ""is_speaking"": true
            }}";

            _ws.Send(firstbuff);
            Debug.WriteLine($"[AsrClient:{channel}] connected");
        }

        public void forceSegmentBreak()
        {
            try
            {
                if (_ws?.ReadyState == WebSocketState.Open)
                {
                    _ws.Send("{\"is_speaking\": false}");
                    _ws.Send("{\"is_speaking\": true}");
                }
            }
            catch (Exception) { }
        }

        public void final()
        {
            try
            {
                _ws?.Send("{\"is_speaking\": false}");
            }
            catch (Exception) { }

            Debug.WriteLine($"[AsrClient:{channel}] - Final");
        }

        public bool sendAudioChunk(AudioChunk audioChunk)
        {
            try
            {
                if (_ws?.ReadyState == WebSocketState.Open)
                {
                    var buf = new byte[audioChunk.Length];
                    Array.Copy(audioChunk.Buffer, buf, audioChunk.Length);
                    _ws.Send(buf);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AsrClient:{channel}] send error: {ex.Message}");
            }

            return false;
        }

        public void close()
        {
            try { _ws?.Close(); } catch { }
            _ws = null;
        }

        private void onMessage(string json, string asrFileNameBase)
        {
            if (json == null) return;

            try
            {
                _msgHandler.Invoke(null, new AsrMessageEventArgs
                {
                    Channel = channel,
                    Json = json,
                    asrFileNameBase = asrFileNameBase,
                });
            }
            catch (JsonException ex)
            {
                Debug.WriteLine("JSON 解析错误: " + ex.Message);
            }
        }
    }
}
