"""page.py <Safari build folder> [out folder]   makes the browser build ready for the server: out folder (default: page) with files under 24 MB each, the most one file may have there.
The two big files stay packed and are unpacked in the browser. Their names hold a mark of their content, so a browser keeps them until there is a new version. Then: npm run deploy"""
import gzip, hashlib, json, os, re, shutil, sys
here = os.path.dirname(os.path.abspath(__file__)); src = sys.argv[1]; out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(here, 'page'); PART = 20 << 20
if os.path.isdir(out):
    if any(not re.fullmatch(r'index\.html|_headers|g|app\.webmanifest|icon-\d+\.png', f) for f in os.listdir(out)): sys.exit(f'{out} holds other files, nothing done')
    # The version before stays beside the new one: for some seconds after an upload people still get the old index.html, and it needs its files
    old = os.path.join(out, 'index.html'); named = set(re.findall(r'g/([\w.-]+\.(?:bin|js))', open(old, encoding='utf-8').read())) if os.path.exists(old) else set()
    for f in os.listdir(os.path.join(out, 'g')) if os.path.isdir(os.path.join(out, 'g')) else []:
        if f not in named: os.remove(os.path.join(out, 'g', f))
os.makedirs(os.path.join(out, 'g'), exist_ok=True); build = os.path.join(src, 'Build'); parts = {}; mark = lambda d: hashlib.sha256(d).hexdigest()[:10]
def put(name, d): open(os.path.join(out, 'g', name), 'wb').write(d); return 'g/' + name
for name in ('data', 'wasm'):
    d = open(os.path.join(build, f'Safari.{name}.gz'), 'rb').read(); m = mark(d); parts[name] = {'size': len(gzip.decompress(d)), 'list': [[put(f'{name}-{m}-{i}.bin', d[at:at + PART]), len(d[at:at + PART])] for i, at in enumerate(range(0, len(d), PART))]}
d = gzip.decompress(open(os.path.join(build, 'Safari.framework.js.gz'), 'rb').read()); framework = put(f'framework-{mark(d)}.js', d); d = open(os.path.join(build, 'Safari.loader.js'), 'rb').read(); loader = put(f'loader-{mark(d)}.js', d)
s = open(os.path.join(src, 'index.html'), encoding='utf-8').read()
def sub(a, b):
    global s; s, n = re.subn(a, lambda _: b, s); assert n == 1, (a, n)
sub(r'dataUrl: "[^"]*"', 'dataUrl: "big/data"'); sub(r'codeUrl: "[^"]*"', 'codeUrl: "big/wasm"'); sub(r'frameworkUrl: "[^"]*"', f'frameworkUrl: "{framework}"'); sub(r's\.src = "[^"]*"', f's.src = "{loader}"')
sub(r'<title>Wyrwa</title>', '<title>Wyrwa</title>\n<meta name="robots" content="noindex">')
sub(r'var s = document\.createElement\("script"\);', '''// The two big files lie here packed and in parts. The game asks for them by their old names and gets them whole.
var parts = %s, all = 0, got = 0, plain = window.fetch.bind(window);
for (var k in parts) parts[k].list.forEach(function (p) { all += p[1]; });
var shown = setInterval(function () { if (!got) return; fill.style.transform = "scaleX(" + got / all + ")"; if (got >= all) { clearInterval(shown); msg.textContent = "Uruchamiam grę"; return; } msg.textContent = "Wczytuję grę: " + Math.round(got / 1048576) + " z " + Math.round(all / 1048576) + " MB"; }, 200);
window.fetch = function (u, o) {
  var m = /big\\/(data|wasm)$/.exec(typeof u === "string" ? u : u.url || ""); if (!m) return plain(u, o);
  var f = parts[m[1]], i = 0, open = null;
  var body = new ReadableStream({ pull: function (c) {
    function next() {
      if (!open) { if (i === f.list.length) { c.close(); return; } return plain(f.list[i++][0]).then(function (r) { if (!r.ok) throw new Error("brak pliku gry " + r.status); open = r.body.getReader(); return next(); }); }
      return open.read().then(function (q) { if (q.done) { open = null; return next(); } got += q.value.byteLength; c.enqueue(q.value); });
    }
    return next();
  } }).pipeThrough(new DecompressionStream("gzip"));
  return Promise.resolve(new Response(body, { headers: { "Content-Type": m[1] === "wasm" ? "application/wasm" : "application/octet-stream", "Content-Length": String(f.size) } }));
};
var s = document.createElement("script");''' % json.dumps(parts))
sub(r'function \(p\) \{ fill\.style\.transform = "scaleX\(" \+ p \+ "\)"; \}', 'function () { }')
open(os.path.join(out, 'index.html'), 'w', encoding='utf-8', newline='\n').write(s)
for f in ('app.webmanifest', 'icon-180.png', 'icon-512.png'): shutil.copy(os.path.join(src, f), os.path.join(out, f))
open(os.path.join(out, '_headers'), 'w', newline='\n').write('/g/*\n  ! Cache-Control\n  Cache-Control: public, max-age=31536000, immutable\n')
print({f: os.path.getsize(os.path.join(out, 'g', f)) for f in sorted(os.listdir(os.path.join(out, 'g')))}, 'download', sum(p[1] for k in parts.values() for p in k['list']) >> 20, 'MB')
