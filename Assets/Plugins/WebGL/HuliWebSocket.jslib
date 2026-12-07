mergeInto(LibraryManager.library, {
  $HuliWSState: {
    nextId: 1,
    sockets: {},
    onOpen: null,
    onMsg: null,
    onClose: null,
    onErr: null,
    detectMiniRuntime: function () {
      if (typeof wx !== 'undefined' && typeof wx.connectSocket === 'function') return { name: 'wx', api: wx };
      if (typeof tt !== 'undefined' && typeof tt.connectSocket === 'function') return { name: 'tt', api: tt };
      if (typeof ks !== 'undefined' && typeof ks.connectSocket === 'function') return { name: 'ks', api: ks };
      if (typeof qq !== 'undefined' && typeof qq.connectSocket === 'function') return { name: 'qq', api: qq };
      if (typeof bl !== 'undefined' && typeof bl.connectSocket === 'function') return { name: 'bl', api: bl };
      if (typeof my !== 'undefined' && typeof my.connectSocket === 'function') return { name: 'my', api: my };
      if (typeof qg !== 'undefined' && typeof qg.connectSocket === 'function') return { name: 'qg', api: qg };
      return null;
    }
  },

  HuliWS_Init__deps: ['$HuliWSState'],
  HuliWS_Init: function (onOpen, onMsg, onClose, onErr) {
    HuliWSState.onOpen = onOpen;
    HuliWSState.onMsg = onMsg;
    HuliWSState.onClose = onClose;
    HuliWSState.onErr = onErr;
  },

  HuliWS_Connect__deps: ['$HuliWSState', '$UTF8ToString', '$stringToNewUTF8', 'malloc', 'free'],
  HuliWS_Connect: function (urlPtr) {
    var url = UTF8ToString(urlPtr);
    var id = HuliWSState.nextId++;
    var mini = HuliWSState.detectMiniRuntime();

    if (mini) {
      var task = mini.api.connectSocket({ url: url });
      HuliWSState.sockets[id] = { isMini: true, name: mini.name, task: task };
      if (task && typeof task.onOpen === 'function') {
        task.onOpen(function () {
          if (HuliWSState.onOpen) {{{ makeDynCall('vi', 'HuliWSState.onOpen') }}}(id);
        });
        task.onMessage(function (res) {
          if (!HuliWSState.onMsg || !res || !res.data) return;
          var bytes = res.data instanceof ArrayBuffer ? new Uint8Array(res.data) : new TextEncoder().encode(String(res.data));
          var buf = _malloc(bytes.length);
          HEAPU8.set(bytes, buf);
          {{{ makeDynCall('vipi', 'HuliWSState.onMsg') }}}(id, buf, bytes.length);
          _free(buf);
        });
        task.onClose(function (res) {
          delete HuliWSState.sockets[id];
          if (HuliWSState.onClose) {
            var strPtr = stringToNewUTF8((res && res.reason) ? res.reason : (mini.name + '_closed'));
            {{{ makeDynCall('vip', 'HuliWSState.onClose') }}}(id, strPtr);
            _free(strPtr);
          }
        });
        task.onError(function (err) {
          if (HuliWSState.onErr) {
            var strPtr = stringToNewUTF8(err && err.errMsg ? err.errMsg : (mini.name + '_ws_error'));
            {{{ makeDynCall('vip', 'HuliWSState.onErr') }}}(id, strPtr);
            _free(strPtr);
          }
        });
      }
      return id;
    }

    var ws = new WebSocket(url);
    ws.binaryType = 'arraybuffer';
    HuliWSState.sockets[id] = { isMini: false, ws: ws };
    ws.onopen = function () {
      if (HuliWSState.onOpen) {{{ makeDynCall('vi', 'HuliWSState.onOpen') }}}(id);
    };
    ws.onmessage = function (ev) {
      if (!HuliWSState.onMsg || !ev.data) return;
      var bytes = ev.data instanceof ArrayBuffer ? new Uint8Array(ev.data) : new TextEncoder().encode(String(ev.data));
      var buf = _malloc(bytes.length);
      HEAPU8.set(bytes, buf);
      {{{ makeDynCall('vipi', 'HuliWSState.onMsg') }}}(id, buf, bytes.length);
      _free(buf);
    };
    ws.onclose = function (ev) {
      delete HuliWSState.sockets[id];
      if (HuliWSState.onClose) {
        var strPtr = stringToNewUTF8(ev.reason || 'ws_closed');
        {{{ makeDynCall('vip', 'HuliWSState.onClose') }}}(id, strPtr);
        _free(strPtr);
      }
    };
    ws.onerror = function () {
      if (HuliWSState.onErr) {
        var strPtr = stringToNewUTF8('ws_error');
        {{{ makeDynCall('vip', 'HuliWSState.onErr') }}}(id, strPtr);
        _free(strPtr);
      }
    };
    return id;
  },

  HuliWS_Send__deps: ['$HuliWSState'],
  HuliWS_Send: function (id, dataPtr, len) {
    var entry = HuliWSState.sockets[id];
    if (!entry) return;
    var slice = HEAPU8.slice(dataPtr, dataPtr + len);
    if (entry.isMini) {
      entry.task.send({ data: slice.buffer });
    } else if (entry.ws.readyState === WebSocket.OPEN) {
      entry.ws.send(slice.buffer);
    }
  },

  HuliWS_Close__deps: ['$HuliWSState'],
  HuliWS_Close: function (id) {
    var entry = HuliWSState.sockets[id];
    if (!entry) return;
    if (entry.isMini) {
      entry.task.close({});
    } else {
      entry.ws.close();
    }
    delete HuliWSState.sockets[id];
  }
});
