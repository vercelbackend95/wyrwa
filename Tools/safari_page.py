"""safari_page.py <Safari build folder> <out folder> [tag]: the browser build as a page of plain files, each under 16 MB, for a private web page that cannot send gzip headers.
A new tag (such as b) gives the parts new names, so that a page that is open keeps its old ones while the new ones are being uploaded."""
import gzip,os,re,shutil,sys,json
src,out=sys.argv[1],sys.argv[2]; tag=sys.argv[3] if len(sys.argv)>3 else ''; os.makedirs(out,exist_ok=True)
for f in os.listdir(out): os.remove(os.path.join(out,f))
b=os.path.join(src,'Build'); parts={}; P=15<<20
for name in ('data','wasm'):
    d=gzip.open(os.path.join(b,f'Safari.{name}.gz')).read(); n=0; parts[name]=[]
    for i in range(0,len(d),P): fn=f'{tag}{name}{n}.bin'; open(os.path.join(out,fn),'wb').write(d[i:i+P]); parts[name].append([fn,len(d[i:i+P])]); n+=1
open(os.path.join(out,'framework.js'),'wb').write(gzip.open(os.path.join(b,'Safari.framework.js.gz')).read()); shutil.copy(os.path.join(b,'Safari.loader.js'),os.path.join(out,'loader.js'))
s=open(os.path.join(src,'index.html'),encoding='utf-8').read()
s=s.replace('<title>Wyrwa</title>','<title>Wyrwa na iPhonie</title>\n<meta name="claude:search" content="Gra Wyrwa do uruchomienia w przeglądarce telefonu: szybka strzelanka z widokiem z boku i mapą, którą da się rozwalić. Mecze 4 na 4 z botami, sterowanie dotykiem, telefon poziomo.">')
s=re.sub(r'dataUrl: "[^"]*"','dataUrl: "big/data"',s); s=re.sub(r'codeUrl: "[^"]*"','codeUrl: "big/wasm"',s); s=re.sub(r'frameworkUrl: "[^"]*"','frameworkUrl: "framework.js"',s); s=re.sub(r's\.src = "[^"]*"','s.src = "loader.js"',s)
join='''// The two big files lie here in parts. The game asks for them by their old names and gets them put together, one part after the other.
var parts = %s, all = 0, got = 0, plain = window.fetch.bind(window);
for (var k in parts) parts[k].forEach(function (p) { all += p[1]; });
var shown = setInterval(function () { if (!got) return; fill.style.transform = "scaleX(" + got / all + ")"; if (got >= all) { clearInterval(shown); return; } msg.textContent = "Wczytuję grę: " + Math.round(got / 1048576) + " z " + Math.round(all / 1048576) + " MB"; }, 200);
window.fetch = function (u, o) {
  var m = /big\\/(data|wasm)$/.exec(typeof u === "string" ? u : u.url || ""); if (!m) return plain(u, o);
  var list = parts[m[1]], size = list.reduce(function (a, p) { return a + p[1]; }, 0), i = 0, open = null;
  var body = new ReadableStream({ pull: function (c) {
    function next() {
      if (!open) { if (i === list.length) { c.close(); return; } return plain(list[i++][0]).then(function (r) { if (!r.ok) throw new Error("brak pliku gry " + r.status); open = r.body.getReader(); return next(); }); }
      return open.read().then(function (q) { if (q.done) { open = null; return next(); } got += q.value.byteLength; c.enqueue(q.value); });
    }
    return next();
  } });
  return Promise.resolve(new Response(body, { headers: { "Content-Type": m[1] === "wasm" ? "application/wasm" : "application/octet-stream", "Content-Length": String(size) } }));
};
'''%json.dumps(parts)
a='var s = document.createElement("script");'; assert a in s; s=s.replace(a,join+a)
s=re.sub(r'function \(p\) \{ fill\.style\.transform = "scaleX\(" \+ p \+ "\)"; \}','function (p) { if (p >= .9) msg.textContent = "Uruchamiam grę"; }',s)
open(os.path.join(out,'index.html'),'w',encoding='utf-8',newline='\n').write(s); print({f:os.path.getsize(os.path.join(out,f)) for f in sorted(os.listdir(out))})
