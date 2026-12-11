using System;
using System.Threading.Tasks;
using HuluQiankun.Net;
using UnityEngine;

namespace HuluQiankun.Battle
{
    [Serializable]
    internal class BattleErrorDto
    {
        public string type;
        public string message;
    }

    /// <summary>
    /// Real-time WSS/WS multiplayer battle session controller with Ping/Pong RTT tracking
    /// and automatic reconnect ticket reissue via HuliLobbyClient.
    /// </summary>
    public sealed class HuliBattleClient : MonoBehaviour
    {
        private IWebSocketTransport _transport;
        private HuliLobbyClient _lobby;
        private string _activeRoomCode;
        private bool _intentionalClose;
        private bool _reconnecting;
        private int _connectEpoch;
        private float _nextPingTime;

        public BattleSnapshotDto LatestSnapshot { get; private set; }
        public long LastRttMs { get; private set; } = -1;
        public bool IsConnected => _transport != null && _transport.IsConnected;
        public bool IsReconnecting => _reconnecting;

        public event Action<BattleSnapshotDto> OnSnapshotReceived;
        public event Action<string> OnStatusChanged;

        public void BindLobby(HuliLobbyClient lobby) => _lobby = lobby;

        public void ConnectToBattle(string roomCode, string battleWsUrl)
        {
            _connectEpoch++;
            _activeRoomCode = roomCode;
            _intentionalClose = false;
            _reconnecting = false;
            EnsureTransport();
            OnStatusChanged?.Invoke("正在连接多人战斗服...");
            _transport.Connect(battleWsUrl);
        }

        public void SendAction(string action, string targetId = "")
        {
            SendCommand(new BattleCommandDto { type = "action", action = action, targetId = targetId });
        }

        public void SendResonance() => SendCommand(new BattleCommandDto { type = "resonance" });
        public void SendCurioVote(string curioId) => SendCommand(new BattleCommandDto { type = "curio_vote", curioId = curioId });
        public void SendCurioReroll() => SendCommand(new BattleCommandDto { type = "curio_reroll" });
        public void SendCurioRerollAd(bool voluntaryOptIn, bool adCompleted) => SendCommand(new BattleCommandDto { type = "curio_reroll_ad", voluntaryOptIn = voluntaryOptIn, adCompleted = adCompleted });
        public void SendRewindTurn(bool voluntaryOptIn, bool adCompleted) => SendCommand(new BattleCommandDto { type = "rewind_turn", voluntaryOptIn = voluntaryOptIn, adCompleted = adCompleted });
        public void SendCurioSkip() => SendCommand(new BattleCommandDto { type = "curio_skip" });
        public void SendQuickSignal(string signalCode) => SendCommand(new BattleCommandDto { type = "quick_signal", signalCode = signalCode });
        public void SendToggleAuto() => SendCommand(new BattleCommandDto { type = "toggle_auto" });
        public void SendExtract() => SendCommand(new BattleCommandDto { type = "extract" });

        public void Disconnect()
        {
            _connectEpoch++;
            _intentionalClose = true;
            _reconnecting = false;
            _transport?.Close();
        }

        private void EnsureTransport()
        {
            if (_transport != null) return;
            _transport = WebSocketTransportFactory.Create();
            _transport.OnOpened += () =>
            {
                _reconnecting = false;
                OnStatusChanged?.Invoke("联机已连接");
            };
            _transport.OnTextMessage += HandleMessage;
            _transport.OnError += err => OnStatusChanged?.Invoke("连接波动: " + err);
            _transport.OnClosed += reason =>
            {
                if (_intentionalClose || LatestSnapshot?.phase == "finished") return;
                _ = TryAutoReconnectAsync();
            };
        }

        private void HandleMessage(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return;
            if (raw.Contains("\"type\":\"pong\""))
            {
                var pong = JsonUtility.FromJson<PongDto>(raw);
                if (pong != null && pong.clientTime > 0)
                {
                    LastRttMs = Math.Max(1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - pong.clientTime);
                }
                return;
            }
            if (raw.Contains("\"type\":\"error\""))
            {
                var err = JsonUtility.FromJson<BattleErrorDto>(raw);
                if (err != null && !string.IsNullOrEmpty(err.message))
                {
                    OnStatusChanged?.Invoke("操作未生效: " + err.message);
                }
                return;
            }
            if (raw.Contains("\"type\":\"snapshot\""))
            {
                var snap = JsonUtility.FromJson<BattleSnapshotDto>(raw);
                if (snap != null)
                {
                    LatestSnapshot = snap;
                    OnSnapshotReceived?.Invoke(snap);
                }
            }
        }

        private async Task TryAutoReconnectAsync()
        {
            if (_reconnecting || _lobby == null || string.IsNullOrEmpty(_activeRoomCode)) return;
            _reconnecting = true;
            int epoch = _connectEpoch;
            try
            {
                for (int attempt = 1; attempt <= 3 && !_intentionalClose && epoch == _connectEpoch && LatestSnapshot?.phase != "finished"; attempt++)
                {
                    OnStatusChanged?.Invoke($"网络波动，正在自动重领票据重连 ({attempt}/3)...");
                    await Task.Delay(1200 * attempt);
                    if (_intentionalClose || epoch != _connectEpoch || LatestSnapshot?.phase == "finished") return;

                    var rt = await _lobby.RequestReconnectTicketAsync(_activeRoomCode);
                    if (rt == null || string.IsNullOrEmpty(rt.battleWsUrl)) continue;
                    if (_intentionalClose || epoch != _connectEpoch) return;

                    _transport.Connect(rt.battleWsUrl);
                    for (int waitMs = 0; waitMs < 2500 && !_intentionalClose && epoch == _connectEpoch; waitMs += 100)
                    {
                        if (_transport != null && _transport.IsConnected) return;
                        await Task.Delay(100);
                    }
                }
                if (!_intentionalClose && epoch == _connectEpoch && (_transport == null || !_transport.IsConnected))
                {
                    OnStatusChanged?.Invoke("断线重连失败，请检查网络后重新进入");
                }
            }
            catch (Exception ex)
            {
                if (!_intentionalClose && epoch == _connectEpoch)
                {
                    OnStatusChanged?.Invoke("重连异常: " + ex.Message);
                }
            }
            finally
            {
                if (epoch == _connectEpoch) _reconnecting = false;
            }
        }

        private void SendCommand(BattleCommandDto cmd)
        {
            if (_transport == null || !_transport.IsConnected) return;
            _transport.SendText(JsonUtility.ToJson(cmd));
        }

        private void Update()
        {
            _transport?.Poll();
            if (_transport != null && _transport.IsConnected && Time.unscaledTime >= _nextPingTime)
            {
                _nextPingTime = Time.unscaledTime + 3f;
                SendCommand(new BattleCommandDto
                {
                    type = "ping",
                    clientTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                });
            }
        }

        private void OnDestroy()
        {
            _intentionalClose = true;
            _transport?.Dispose();
        }
    }
}
