// node test.mjs [ws://127.0.0.1:8787]   checks the server: rooms, codes, passing on, leaving, refusing
const base = (process.argv[2] || "ws://127.0.0.1:8787").replace(/\/$/, ""); let bad = 0;
const ok = (v, what) => { if (!v) bad++; console.log((v ? "ok   " : "FAIL ") + what); }, wait = ms => new Promise(r => setTimeout(r, ms));
function open(path) {
  const w = new WebSocket(base + path); w.binaryType = "arraybuffer"; w.got = []; w.why = null;
  w.onmessage = e => typeof e.data === "string" && e.data.startsWith("bye ") ? w.why = +e.data.slice(4) : w.got.push(typeof e.data === "string" ? e.data : [...new Uint8Array(e.data)]); w.onclose = e => w.why ??= e.code; w.onerror = () => { }; return w;
}
async function until(f, ms = 8000) { const e = Date.now() + ms; while (!f() && Date.now() < e) await wait(5); return !!f(); }
const same = (a, b) => JSON.stringify(a) === JSON.stringify(b), pack = (...p) => new Uint8Array(p.flatMap(([n, d]) => [n, d.length & 255, d.length >> 8 & 255, d.length >> 16 & 255, 0, ...d]));
const host = open("/new"); await until(() => host.got.length); const code = String(host.got[0]).slice(5); ok(/^[A-Z2-9]{5}$/.test(code), "a new room has a code"); if (!code) process.exit(1); host.got = [];
const a = open("/join/" + code); ok(await until(() => a.got[0] === "in" && same(host.got[0], [1])), "the first guest comes in and the host hears it");
const b = open("/join/" + code); ok(await until(() => b.got[0] === "in" && same(host.got[1], [2])), "the second guest too"); a.got = []; b.got = []; host.got = [];
a.send(new Uint8Array([7, 8])); b.send(new Uint8Array([9])); ok(await until(() => host.got.length === 2) && host.got.some(x => same(x, [1, 7, 8])) && host.got.some(x => same(x, [2, 9])), "the host knows who said what");
host.send(pack([1, [5]], [2, [6, 6]], [1, [4]])); ok(await until(() => a.got.length === 2 && b.got.length === 1) && same(a.got, [[5], [4]]) && same(b.got, [[6, 6]]), "one message from the host reaches both, in order");
a.send("ping"); ok(await until(() => a.got.includes("pong")), "ping is answered"); host.got = [];
b.close(); ok(await until(() => host.got.some(x => same(x, [0, 2]))), "the host hears who left");
const c = open("/join/" + code); ok(await until(() => c.got[0] === "in" && host.got.some(x => same(x, [3]))), "somebody new gets a new number");
host.send(pack([0, [3]])); ok(await until(() => c.why === 4002), "the host can send somebody away");
const none = open("/join/ZZZZZ"); ok(await until(() => none.why === 4004), "a wrong code is refused"); const odd = open("/join/x"); ok(await until(() => odd.why === 4004), "an odd code is refused");
const t = [], n = 200; a.got = []; for (let i = 0; i < n; i++) { const s = performance.now(); host.send(pack([1, [i & 255]])); await until(() => a.got.length > i); t.push(performance.now() - s); } t.sort((x, y) => x - y); console.log(`     host to guest: half within ${t[n / 2].toFixed(1)} ms, slowest ${t[n - 1].toFixed(1)} ms (timer steps of up to 15 ms included)`);
const more = []; for (let i = 0; i < 14; i++) more.push(open("/join/" + code)); ok(await until(() => more.every(w => w.got.length || w.why)) && more.filter(w => w.why === 4003).length >= 1, "a crowd is refused"); for (const w of more) w.close();
host.close(); ok(await until(() => a.why === 4001), "guests hear that the host left"); const late = open("/join/" + code); ok(await until(() => late.why === 4004), "the room is gone with its host");
console.log(bad ? `${bad} FAILED` : "all fine"); process.exit(bad ? 1 : 0);
