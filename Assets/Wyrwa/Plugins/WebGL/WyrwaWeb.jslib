// The browser's WebSocket for the game, used by Net/WebLink.cs. State: 0 opening, 1 open, 2 closed.
mergeInto(LibraryManager.library, {
  // Game/Edges.cs: how many pixels of the picture lie under the notch or the home bar. Side: 0 left, 1 top, 2 right, 3 bottom
  WyrwaEdge: function (side) { var c = Module['canvas']; return window.edges && c && c.clientHeight ? window.edges(side) * c.height / c.clientHeight : 0; },
  $WyrwaWs: { all: {}, last: 0, coder: null },
  WyrwaWsOpen__deps: ['$WyrwaWs'],
  WyrwaWsOpen: function (url) {
    var id = ++WyrwaWs.last, k = { state: 0, why: 0, come: [], s: null }; WyrwaWs.all[id] = k; WyrwaWs.coder = WyrwaWs.coder || new TextEncoder();
    try {
      var s = k.s = new WebSocket(UTF8ToString(url)); s.binaryType = 'arraybuffer';
      s.onopen = function () { if (k.state === 0) k.state = 1; };
      s.onmessage = function (e) { var t = typeof e.data === 'string'; k.come.push({ t: t, d: t ? WyrwaWs.coder.encode(e.data) : new Uint8Array(e.data) }); };
      s.onclose = function (e) { k.state = 2; k.why = e.code === 1006 ? 0 : e.code; };
    } catch (e) { k.state = 2; }
    return id;
  },
  WyrwaWsState__deps: ['$WyrwaWs'],
  WyrwaWsState: function (id) { var k = WyrwaWs.all[id]; return k ? k.state : 2; },
  WyrwaWsWhy__deps: ['$WyrwaWs'],
  WyrwaWsWhy: function (id) { var k = WyrwaWs.all[id]; return k ? k.why : 0; },
  WyrwaWsWaiting__deps: ['$WyrwaWs'],
  WyrwaWsWaiting: function (id) { var k = WyrwaWs.all[id]; return k && k.s ? k.s.bufferedAmount : 0; },
  WyrwaWsSend__deps: ['$WyrwaWs'],
  WyrwaWsSend: function (id, b, n) { var k = WyrwaWs.all[id]; if (k && k.state === 1) k.s.send(HEAPU8.slice(b, b + n)); },
  WyrwaWsText__deps: ['$WyrwaWs'],
  WyrwaWsText: function (id, s) { var k = WyrwaWs.all[id]; if (k && k.state === 1) k.s.send(UTF8ToString(s)); },
  WyrwaWsNext__deps: ['$WyrwaWs'],
  WyrwaWsNext: function (id) { var k = WyrwaWs.all[id]; return k && k.come.length ? k.come[0].d.length : -1; },
  WyrwaWsTake__deps: ['$WyrwaWs'],
  WyrwaWsTake: function (id, b) { var m = WyrwaWs.all[id].come.shift(); HEAPU8.set(m.d, b); return m.t ? 1 : 0; },
  WyrwaWsClose__deps: ['$WyrwaWs'],
  WyrwaWsClose: function (id) { var k = WyrwaWs.all[id]; if (!k) return; delete WyrwaWs.all[id]; try { k.s.close(1000); } catch (e) { } }
});
