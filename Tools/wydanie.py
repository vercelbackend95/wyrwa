"""Przygotowuje pliki wydania gry: ZIP z grą, wersja.json dla launchera i sam launcher.

    py -3 Tools/wydanie.py 0.2.0

Bierze Build/Windows i Launcher/JAK GRAC.txt, wynik trafia do Build/Wydanie/<wersja>. Niczego nie wysyła do internetu.
Potem na GitHubie powstaje wydanie z tagiem v<wersja>, a w nim wszystkie pliki z tego folderu.
"""
import argparse, hashlib, json, pathlib, re, shutil, sys, zipfile

ROOT = pathlib.Path(__file__).resolve().parent.parent
SKIP = re.compile(r'BackUpThisFolder|DoNotShip|\.pdb$|\.log$', re.I)      # working files that Unity itself says not to ship

def main():
    a = argparse.ArgumentParser(); a.add_argument('wersja'); a.add_argument('--gra', default=ROOT / 'Build/Windows', type=pathlib.Path); a.add_argument('--launcher', default=ROOT / 'Build/Launcher/WyrwaLauncher.exe', type=pathlib.Path)
    a.add_argument('--gdzie', default=ROOT / 'Build/Wydanie', type=pathlib.Path); a.add_argument('--opis', default=ROOT / 'Launcher/JAK GRAC.txt', type=pathlib.Path); o = a.parse_args()
    if not re.fullmatch(r'\d+\.\d+\.\d+', o.wersja): sys.exit('Wersja ma wyglądać tak: 0.2.0')
    if not (o.gra / 'Wyrwa.exe').is_file(): sys.exit(f'Nie ma gry w {o.gra}. Najpierw ją zbuduj.')
    if not o.launcher.is_file(): sys.exit(f'Nie ma launchera: {o.launcher}')
    out = o.gdzie / o.wersja; out.mkdir(parents=True, exist_ok=True); name = f'Wyrwa-{o.wersja}-Windows.zip'
    files = [f for f in sorted(o.gra.rglob('*')) if f.is_file() and not SKIP.search(f.relative_to(o.gra).as_posix())]
    with zipfile.ZipFile(out / name, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for f in files: z.write(f, 'Wyrwa/' + f.relative_to(o.gra).as_posix())
        text = o.opis.read_text('utf-8-sig').replace('{wersja}', o.wersja); z.writestr('Wyrwa/JAK GRAC.txt', '\ufeff' + '\r\n'.join(text.splitlines()) + '\r\n')
        unpacked = sum(i.file_size for i in z.infolist())
    h = hashlib.sha256()
    with open(out / name, 'rb') as f:
        while b := f.read(1 << 20): h.update(b)
    d = dict(version=o.wersja, tag='v' + o.wersja, zip=name, size=(out / name).stat().st_size, unpacked=unpacked, sha256=h.hexdigest(), exe='Wyrwa/Wyrwa.exe', launcher=1, notes='')
    (out / 'wersja.json').write_text(json.dumps(d, indent=1), 'utf-8'); shutil.copyfile(o.launcher, out / 'WyrwaLauncher.exe')
    print(f'{out}: {len(files)} plików gry, ZIP {d["size"] >> 20} MB, tag v{o.wersja}')

if __name__ == '__main__': main()
