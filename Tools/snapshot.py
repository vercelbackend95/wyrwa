"""Packs the source for work elsewhere: snapshot.py <out.zip>. Unity rebuilds Library, Build and the Tiles assets itself (Setup.Prepare)."""
import os, subprocess, sys, zipfile, hashlib
M = r'C:\dev\Game'; out = sys.argv[1]
SKIPDIR = {'__pycache__', 'bin', 'obj'}; SKIP = ('.blend1', '.pyc', 'Tiles.asset', 'TilesN.asset', 'Tiles.asset.meta', 'TilesN.asset.meta', '.log')
def files(root, tops):
    for t in tops:
        p = os.path.join(root, t)
        if os.path.isfile(p): yield t.replace('\\', '/'); continue
        for d, ds, fs in os.walk(p):
            ds[:] = [x for x in ds if x not in SKIPDIR]
            for f in fs:
                if not f.endswith(SKIP): yield os.path.relpath(os.path.join(d, f), root).replace('\\', '/')
h = lambda p: hashlib.md5(open(p, 'rb').read()).digest() if os.path.isfile(p) else None
z = zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=6); n = 0
tops = ['Assets', 'Art', 'Tools', 'Packages', 'ProjectSettings', 'ART_DIRECTION.md', 'PRODUCT.md', 'README.md']
for f in files(M, tops): z.write(os.path.join(M, f), f); n += 1
z.close(); print(n, 'files', os.path.getsize(out) // 1048576, 'MB', out)
