// Passes messages between the host of a room and its guests. It knows nothing about the game: the host decides everything.
//
//   GET /new            a WebSocket for the host. The first text message is "room CODE"
//   GET /join/CODE      a WebSocket for a guest. The first text message is "in"
//
// Binary messages from the host:  any number of [guest number: 1 byte][length: 4 bytes, little endian][data], each goes to that guest.
//                                 Guest number 0 is for this server: the data are numbers of guests to send away.
// Binary messages to the host:    [guest number: 1 byte][data]. No data: that guest came. Guest number 0: the data are numbers of guests who left.
// Guests send and receive plain data.
// "ping" is answered with "pong" without waking the room, so it costs nothing.
// Before this server closes a WebSocket it says "bye NUMBER", one of those below. A browser cannot read an HTTP error of a WebSocket and may hear of the closing much later.
import { DurableObject } from "cloudflare:workers";

const NO_ROOM = 4004, FULL = 4003, HOST_LEFT = 4001, SENT_AWAY = 4002, BAD = 4000, TAKEN = 4009, UNABLE = 4029;
const LETTERS = "ABCDEFGHJKMNPQRSTUVWXYZ23456789", LENGTH = 5, GUESTS = 12, LARGEST = 1 << 20;

function code() {
  let s = ""; const b = new Uint8Array(1);
  while (s.length < LENGTH) { crypto.getRandomValues(b); if (b[0] < 256 - 256 % LETTERS.length) s += LETTERS[b[0] % LETTERS.length]; }
  return s;
}
function bye(ws, why, text) { try { ws.send("bye " + why); ws.close(why, text); } catch { } }
function refuse(why, text) { const [a, b] = Object.values(new WebSocketPair()); b.accept(); bye(b, why, text); return new Response(null, { status: 101, webSocket: a }); }

export default {
  // A room that cannot be opened, for instance because the free limit of the day is used up, throws here
  async fetch(request, env) {
    try { return await this.route(request, env); } catch (e) { console.error(e); return request.headers.get("Upgrade") ? refuse(UNABLE, "unable") : new Response("Unavailable\n", { status: 503 }); }
  },
  async route(request, env) {
    const path = new URL(request.url).pathname;
    if (path === "/") return new Response("Wyrwa: serwer pokoi działa.\n", { headers: { "content-type": "text/plain; charset=utf-8" } });
    if (request.headers.get("Upgrade")?.toLowerCase() !== "websocket") return new Response("WebSocket only\n", { status: 426 });
    if (path === "/new") {
      for (let i = 0; i < 5; i++) {
        const c = code(), r = await env.ROOMS.get(env.ROOMS.idFromName(c)).fetch(new Request("https://room/host/" + c, request));
        if (r.status !== 409) return r;
      }
      return refuse(TAKEN, "no free code");
    }
    const m = /^\/join\/([A-Z0-9]{5})$/.exec(path); if (!m) return refuse(NO_ROOM, "no such room");
    return env.ROOMS.get(env.ROOMS.idFromName(m[1])).fetch(new Request("https://room/guest", request));
  }
};

export class Room extends DurableObject {
  constructor(ctx, env) { super(ctx, env); ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair("ping", "pong")); }

  // The room may sleep between messages, so everything it has to know is kept with the sockets.
  host() { return this.ctx.getWebSockets("host").find(w => w.readyState === 1); }
  guest(n) { return this.ctx.getWebSockets("g" + n).find(w => w.readyState === 1); }

  async fetch(request) {
    const path = new URL(request.url).pathname, host = this.host();
    if (path.startsWith("/host/")) {
      if (host) return new Response(null, { status: 409 });
      const [a, b] = Object.values(new WebSocketPair()); this.ctx.acceptWebSocket(b, ["host"]); b.serializeAttachment({ n: 0, last: 0 }); b.send("room " + path.slice(6));
      return new Response(null, { status: 101, webSocket: a });
    }
    if (!host) return refuse(NO_ROOM, "no such room");
    if (this.ctx.getWebSockets().filter(w => w.readyState === 1).length > GUESTS) return refuse(FULL, "full");
    // Numbers go round, so that late news about somebody who left never hits the one who came after
    let n = host.deserializeAttachment().last; do n = n % 250 + 1; while (this.ctx.getWebSockets("g" + n).length); host.serializeAttachment({ n: 0, last: n });
    const [a, b] = Object.values(new WebSocketPair()); this.ctx.acceptWebSocket(b, ["g" + n]); b.serializeAttachment({ n }); b.send("in"); send(host, new Uint8Array([n]));
    return new Response(null, { status: 101, webSocket: a });
  }

  webSocketMessage(ws, data) {
    if (typeof data === "string") return;
    const { n } = ws.deserializeAttachment(); if (data.byteLength > LARGEST) { bye(ws, BAD, "too large"); return; }
    if (n > 0) { const host = this.host(); if (!host || data.byteLength === 0) return; const out = new Uint8Array(data.byteLength + 1); out[0] = n; out.set(new Uint8Array(data), 1); send(host, out); return; }
    const all = new Uint8Array(data), view = new DataView(data);
    for (let at = 0; at + 5 <= all.length;) {
      const to = all[at], len = view.getUint32(at + 1, true); at += 5; if (at + len > all.length) { bye(ws, BAD, "torn message"); return; }
      const part = all.subarray(at, at + len); at += len;
      if (to > 0) { const g = this.guest(to); if (g) send(g, part); }
      else for (const k of part) { const g = this.guest(k); if (g) bye(g, SENT_AWAY, "sent away"); }
    }
  }
  webSocketClose(ws) { this.gone(ws); }
  webSocketError(ws) { this.gone(ws); }
  gone(ws) {
    const { n } = ws.deserializeAttachment(); try { ws.close(1000, "bye"); } catch { }
    if (n === 0) { for (const g of this.ctx.getWebSockets()) if (g !== ws) bye(g, HOST_LEFT, "host left"); return; }
    const host = this.host(); if (host && n > 0) send(host, new Uint8Array([0, n]));
  }
}
function send(ws, data) { try { ws.send(data); } catch { } }
