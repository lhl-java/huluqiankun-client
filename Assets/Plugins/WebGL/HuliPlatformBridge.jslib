mergeInto(LibraryManager.library, {
  HuliPlat_DetectStore__deps: ['$stringToNewUTF8'],
  HuliPlat_DetectStore: function () {
    var store = 'webgl';
    if (typeof wx !== 'undefined' && typeof wx.connectSocket === 'function') store = 'wechat_minigame';
    else if (typeof tt !== 'undefined' && typeof tt.connectSocket === 'function') store = 'douyin_minigame';
    else if (typeof ks !== 'undefined' && typeof ks.connectSocket === 'function') store = 'kuaishou_minigame';
    else if (typeof qq !== 'undefined' && typeof qq.connectSocket === 'function') store = 'qq_minigame';
    else if (typeof bl !== 'undefined' && typeof bl.connectSocket === 'function') store = 'bilibili_minigame';
    else if (typeof my !== 'undefined' && typeof my.connectSocket === 'function') store = 'alipay_minigame';
    else if (typeof qg !== 'undefined' && typeof qg.connectSocket === 'function') store = 'quickgame';
    else if (typeof window !== 'undefined') {
      if (window.Telegram && window.Telegram.WebApp) store = 'telegram';
      else if (window.ytgame) store = 'youtube_playables';
      else if (window.PokiSDK) store = 'poki';
      else if (window.CrazyGames) store = 'crazygames';
      else if (window.DiscordSDK || (window.location && window.location.hostname.indexOf('discordsays.com') >= 0)) store = 'discord';
    }
    return stringToNewUTF8(store);
  },

  HuliPlat_GetLaunchRoomCode__deps: ['$stringToNewUTF8'],
  HuliPlat_GetLaunchRoomCode: function () {
    var code = '';
    try {
      if (typeof wx !== 'undefined' && wx.getLaunchOptionsSync) {
        var o = wx.getLaunchOptionsSync();
        if (o && o.query && o.query.room) code = String(o.query.room);
      } else if (typeof tt !== 'undefined' && tt.getLaunchOptionsSync) {
        var o2 = tt.getLaunchOptionsSync();
        if (o2 && o2.query && o2.query.room) code = String(o2.query.room);
      } else if (typeof window !== 'undefined' && window.Telegram && window.Telegram.WebApp && window.Telegram.WebApp.initDataUnsafe) {
        code = String(window.Telegram.WebApp.initDataUnsafe.start_param || '');
      } else if (typeof window !== 'undefined' && window.location && window.location.search) {
        var p = new URLSearchParams(window.location.search);
        code = p.get('room') || '';
      }
    } catch (e) {}
    return stringToNewUTF8(code);
  },

  HuliPlat_ShareRoomInvite__deps: ['$UTF8ToString'],
  HuliPlat_ShareRoomInvite: function (roomPtr, titlePtr) {
    var room = UTF8ToString(roomPtr);
    var title = UTF8ToString(titlePtr);
    try {
      if (typeof wx !== 'undefined' && wx.shareAppMessage) {
        wx.shareAppMessage({ title: title, query: 'room=' + encodeURIComponent(room) });
        return 1;
      }
      if (typeof tt !== 'undefined' && tt.shareAppMessage) {
        tt.shareAppMessage({ title: title, query: 'room=' + encodeURIComponent(room) });
        return 1;
      }
      if (typeof navigator !== 'undefined' && navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(room);
        return 1;
      }
    } catch (e) {}
    return 0;
  },

  HuliPlat_GetCapsuleTopPx: function () {
    try {
      var api = (typeof wx !== 'undefined' && wx.getMenuButtonBoundingClientRect) ? wx : ((typeof tt !== 'undefined' && tt.getMenuButtonBoundingClientRect) ? tt : null);
      if (api) {
        var r = api.getMenuButtonBoundingClientRect();
        return r ? (r.bottom || 0) : 0;
      }
    } catch (e) {}
    return 0;
  },

  HuliPlat_GetCapsuleRightPx: function () {
    try {
      var api = (typeof wx !== 'undefined' && wx.getMenuButtonBoundingClientRect) ? wx : ((typeof tt !== 'undefined' && tt.getMenuButtonBoundingClientRect) ? tt : null);
      if (api) {
        var r = api.getMenuButtonBoundingClientRect();
        return r ? ((r.width || 0) + 16) : 0;
      }
    } catch (e) {}
    return 0;
  },

  HuliPlat_TrackEvent__deps: ['$UTF8ToString'],
  HuliPlat_TrackEvent: function (eventPtr, payloadPtr) {
    var ev = UTF8ToString(eventPtr);
    var raw = UTF8ToString(payloadPtr);
    try {
      var data = raw ? JSON.parse(raw) : {};
      if (typeof wx !== 'undefined' && wx.reportEvent) wx.reportEvent(ev, data);
      else if (typeof tt !== 'undefined' && tt.reportAnalytics) tt.reportAnalytics(ev, data);
      else if (typeof ks !== 'undefined' && ks.reportAnalytics) ks.reportAnalytics(ev, data);
    } catch (e) {}
  }
});
