#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HuluQiankun.Net
{
    public sealed class NativeWebSocketTransport : IWebSocketTransport
    {
        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly ConcurrentQueue<Action> _mainQueue = new ConcurrentQueue<Action>();
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);

        public bool IsConnected => _ws != null && _ws.State == WebSocketState.Open;
        public event Action OnOpened;
        public event Action<string> OnTextMessage;
        public event Action<string> OnClosed;
        public event Action<string> OnError;

        public void Connect(string url)
        {
            Close();
            _cts = new CancellationTokenSource();
            _ws = new ClientWebSocket();
            _ = ConnectLoopAsync(url, _ws, _cts.Token);
        }

        private async Task ConnectLoopAsync(string url, ClientWebSocket socket, CancellationToken ct)
        {
            try
            {
                await socket.ConnectAsync(new Uri(url), ct).ConfigureAwait(false);
                _mainQueue.Enqueue(() => OnOpened?.Invoke());

                var buffer = new byte[65536];
                var sb = new StringBuilder();
                while (!ct.IsCancellationRequested && socket.State == WebSocketState.Open)
                {
                    sb.Clear();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct).ConfigureAwait(false);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            _mainQueue.Enqueue(() => OnClosed?.Invoke(result.CloseStatusDescription ?? "closed"));
                            return;
                        }
                        sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    } while (!result.EndOfMessage);

                    var msg = sb.ToString();
                    _mainQueue.Enqueue(() => OnTextMessage?.Invoke(msg));
                }
            }
            catch (OperationCanceledException)
            {
                // Graceful client close
            }
            catch (Exception ex)
            {
                _mainQueue.Enqueue(() => OnError?.Invoke(ex.Message));
                _mainQueue.Enqueue(() => OnClosed?.Invoke("error"));
            }
        }

        public void SendText(string text)
        {
            var socket = _ws;
            var cts = _cts;
            if (socket == null || socket.State != WebSocketState.Open || cts == null) return;
            var bytes = Encoding.UTF8.GetBytes(text);
            _ = SendAsync(socket, bytes, cts.Token);
        }

        private async Task SendAsync(ClientWebSocket socket, byte[] bytes, CancellationToken ct)
        {
            await _sendLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                if (socket.State == WebSocketState.Open)
                {
                    await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _mainQueue.Enqueue(() => OnError?.Invoke(ex.Message));
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public void Poll()
        {
            while (_mainQueue.TryDequeue(out var act))
            {
                act?.Invoke();
            }
        }

        public void Close()
        {
            try { _cts?.Cancel(); } catch { }
            try { _ws?.Dispose(); } catch { }
            _ws = null;
            _cts = null;
        }

        public void Dispose() => Close();
    }
}
#endif
