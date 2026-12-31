"""Takes single recordings out of the big zip files on the mirror, without downloading the rest. fetch.py <list.json> <folder>"""
import json, sys, struct, zlib, pathlib, urllib.request, concurrent.futures as cf
todo = json.load(open(sys.argv[1])); out = pathlib.Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True)
def one(x):
    f = out / f"{x['k']}.wav"
    if f.exists() and f.stat().st_size == x['un']: return 0
    def rng(a, n):
        with urllib.request.urlopen(urllib.request.Request(x['url'], headers={'Range': f'bytes={a}-{a+n-1}'}), timeout=90) as r:
            if r.status != 206: raise IOError(r.status)
            return r.read()
    h = rng(x['off'], 30); assert h[:4] == b'PK\3\4'; a, b = struct.unpack('<HH', h[26:30]); d = rng(x['off'] + 30 + a + b, x['c']); d = zlib.decompress(d, -15) if x['m'] == 8 else d
    assert len(d) == x['un'] and d[:4] in (b'RIFF', b'RF64', b'FORM'), 'not a sound file'; f.write_bytes(d); return len(d)
bad = []; done = 0
with cf.ThreadPoolExecutor(4) as ex:
    for x, r in [(x, ex.submit(one, x)) for x in todo]:
        try: done += r.result()
        except Exception as e: bad.append((x['k'], repr(e)))
print(len(todo) - len(bad), 'files', done // 10**6, 'MB', bad)
