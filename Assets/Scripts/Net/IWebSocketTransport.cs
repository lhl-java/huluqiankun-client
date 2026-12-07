using System;

namespace HuluQiankun.Net
{
    /// <summary>
    /// Cross-platform WebSocket abstraction (WSS / WS only — ZERO raw TCP sockets).
    /// </summary>
    public interface IWebSocketTransport : IDisposable
    {
        bool IsConnected { get; }
        event Action OnOpened;
        event Action<string> OnTextMessage;
        event Action<string> OnClosed;
        event Action<string> OnError;

        void Connect(string url);
        void SendText(string text);
        void Poll();
        void Close();
    }

    public static class WebSocketTransportFactory
    {
        public static IWebSocketTransport Create()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebGLWebSocketTransport();
#else
            return new NativeWebSocketTransport();
#endif
        }
    }
}
