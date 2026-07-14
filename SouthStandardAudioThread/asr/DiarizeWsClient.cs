using System;
using System.Diagnostics;
using System.Threading;
using WebSocketSharp;

namespace SouthStandardAudioThread.asr
{
    internal class DiarizeWsClient
    {
        private readonly WebSocket _ws;
        private readonly SynchronizationContext? _syncCtx;

        public event Action<string>? SentenceReceived;

        public bool IsConnected => _ws?.ReadyState == WebSocketState.Open;

        public DiarizeWsClient(string host, int port = 10097)
        {
            _syncCtx = SynchronizationContext.Current;
            _ws = new WebSocket($"ws://{host}:{port}");
            _ws.WaitTime = TimeSpan.FromSeconds(5);
            _ws.OnMessage += (s, e) =>
            {
                if (e.IsText && SentenceReceived != null)
                {
                    var text = e.Data;
                    if (_syncCtx != null)
                        _syncCtx.Post(_ => SentenceReceived(text), null);
                    else
                        SentenceReceived(text);
                }
            };
            _ws.OnError += (s, e) =>
                Debug.WriteLine($"[DiarizeWs] error: {e.Message}");
            _ws.OnClose += (s, e) =>
                Debug.WriteLine($"[DiarizeWs] closed: {e.Code} {e.Reason}");
        }

        public void Connect()
        {
            Debug.WriteLine($"[DiarizeWs] connecting...");
            _ws.Connect();
            for (int retry = 0; retry < 20 && _ws.ReadyState != WebSocketState.Open; retry++)
                Thread.Sleep(25);
            Debug.WriteLine($"[DiarizeWs] connected state={_ws.ReadyState}");
        }

        public void SendAudio(byte[] buffer)
        {
            if (_ws.ReadyState == WebSocketState.Open)
                _ws.Send(buffer);
        }

        public void Flush()
        {
            if (_ws.ReadyState == WebSocketState.Open)
                _ws.Send("flush");
        }

        public void Close()
        {
            try { _ws.Close(); } catch { }
            Debug.WriteLine("[DiarizeWs] closed");
        }
    }
}
