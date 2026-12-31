"""Writes SOURCES.md: which recordings the recipes use, whose they are and where they come from. sources.py <pool.json>"""
import sys, json, pathlib, collections, urllib.parse
sys.dont_write_bytecode = True; from recipes import ALL
pool = {x['k']: x for x in json.load(open(sys.argv[1], encoding='utf-8'))}; used = collections.defaultdict(set)
for n, r in ALL.items():
    for t in r['takes']:
        for l in t: used[l['k']].add(n)
rows = []
for k in used:
    p = pool[k]['name'].split('/'); lib = next((q for q in reversed(p[:-1]) if ' - ' in q and 'Sonniss.com' not in q), p[-2]); rows.append((pool[k]['y'], lib.replace('  ', ' ').strip(), p[-1], k, ', '.join(sorted(used[k]))))
rows.sort(); o = f'''# Źródła dźwięków

Wszystkie dźwięki gry powstały z {len(rows)} nagrań z darmowych paczek Sonniss GDC Game Audio Bundle (lata {min(r[0] for r in rows)}–{max(r[0] for r in rows)}). Nagrania są wycięte, przestrojone i zmiksowane przez `mix.py` według `recipes.py`.

- **Licencja:** Sonniss GDC Game Audio Bundle licence, wersja 2.0 z 27.08.2026, https://sonniss.com/gdc-bundle-license/. Bartko zgodził się na nią 31.12.2026.
- **Wolno:** używać w grach, także płatnych, bez opłat i bez podawania autorów.
- **Nie wolno:** rozdawać ani sprzedawać dźwięków jako dźwięków, także przerobionych, ani uczyć na nich modeli AI. Dlatego pliki `Assets/Wyrwa/Resources/Sound/*.wav` i strona do odsłuchu nie trafiają do publicznego repozytorium. W zbudowanej grze mogą być.
- **Skąd pobrane:** https://ftpmirror.your.org/pub/misc/, serwer wskazany na stronie Sonniss.

Numer to nazwa pliku w folderze z nagraniami, którego oczekuje `mix.py`.

| Paczka | Autor i biblioteka | Plik | Nr | Użyte w |
|---|---|---|---|---|
'''
o += ''.join('| ' + ' | '.join(str(c).replace('|', '/') for c in r) + ' |\n' for r in rows)
(pathlib.Path(__file__).parent / 'SOURCES.md').write_text(o, encoding='utf-8', newline='\n')
json.dump([pool[k] for k in sorted(used)], open(pathlib.Path(__file__).parent / 'recordings.json', 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=0); print(len(rows), 'recordings')
