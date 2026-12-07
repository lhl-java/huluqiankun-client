#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using AOT;

namespace HuluQiankun.Net
{
    public sealed class WebGLWebSocketTransport : IWebSocketTransport
    {
        private delegate void OpenCallback(int id);
        private delegate void MessageCallback(int id, IntPtr dataPtr, int len);
        private delegate void CloseCallback(int id, IntPtr reasonPtr);
        private delegate void ErrorCallback(int id, IntPtr errPtr);

        [DllImport("__Internal")] private static extern void HuliWS_Init(OpenCallback onOpen, MessageCallback onMsg, CloseCallback onClose, ErrorCallback onErr);
        [DllImport("__Internal")] private static extern int HuliWS_Connect(string url);
        [DllImport("__Internal")] private static extern void HuliWS_Send(int id, byte[] data, int len);
        [DllImport("__Internal")] private static extern void HuliWS_Close(int id);

        private static readonly Dictionary<int, WebGLWebSocketTransport> Instances = new Dictionary<int, WebGLWebSocketTransport>();
        private static bool _initialized;
        private int _id = -1;

        public bool IsConnected { get; private set; }
        public event Action OnOpened;
        public event Action<string> OnTextMessage;
        public event Action<string> OnClosed;
        public event Action<string> OnError;

        private static void EnsureInit()
        {
            if (_initialized) return;
            _initialized = true;
            HuliWS_Init(HandleOpen, HandleMessage, HandleClose, HandleError);
        }

        public void Connect(string url)
        {
            EnsureInit();
            Close();
            _id = HuliWS_Connect(url);
            Instances[_id] = this;
        }

        public void SendText(string text)
        {
            if (_id < 0 || !IsConnected) return;
            var bytes = Encoding.UTF8.GetBytes(text);
            HuliWS_Send(_id, bytes, bytes.Length);
        }

        public void Poll() { }

        public void Close()
        {
            if (_id >= 0)
            {
                Instances.Remove(_id);
                HuliWS_Close(_id);
                _id = -1;
            }
            IsConnected = false;
        }

        public void Dispose() => Close();

        [MonoPInvokeCallback(typeof(OpenCallback))]
        private static void HandleOpen(int id)
        {
            if (Instances.TryGetValue(id, out var inst))
            {
                inst.IsConnected = true;
                inst.OnOpened?.Invoke();
            }
        }

        [MonoPInvokeCallback(typeof(MessageCallback))]
        private static void HandleMessage(int id, IntPtr dataPtr, int len)
        {
            if (Instances.TryGetValue(id, out var inst) && len > 0)
            {
                var buf = new byte[len];
                Marshal.Copy(dataPtr, buf, 0, len);
                inst.OnTextMessage?.Invoke(Encoding.UTF8.GetString(buf));
            }
        }

        [MonoPInvokeCallback(typeof(CloseCallback))]
        private static void HandleClose(int id, IntPtr reasonPtr)
        {
            if (Instances.TryGetValue(id, out var inst))
            {
                inst.IsConnected = false;
                Instances.Remove(id);
                var reason = reasonPtr != IntPtr.Zero ? Marshal.PtrToStringUTF8(reasonPtr) : "closed";
                inst.OnClosed?.Invoke(reason);
            }
        }

        [MonoPInvokeCallback(typeof(ErrorCallback))]
        private static void HandleError(int id, IntPtr errPtr)
        {
            if (Instances.TryGetValue(id, out var inst))
            {
                var err = errPtr != IntPtr.Zero ? Marshal.PtrToStringUTF8(errPtr) : "error";
                inst.OnError?.Invoke(err);
            }
        }
    }
}
#endif
