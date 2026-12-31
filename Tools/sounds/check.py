"""Compares the sound names in the code with the files in Resources/Sound. Exit code 1 when one side lacks something."""
import re, sys, pathlib
root = pathlib.Path(__file__).resolve().parents[2]; code = ''
for p in (root/'Assets/Wyrwa/Game').glob('*.cs'): code += re.sub(r'//[^\n]*', '', p.read_text(encoding='utf-8'))
want = set()
for m in re.finditer(r'(?:Sfx\.I|sfx)\.(At|Play|Hold)\(([^;]*)', code):
    first = m[2]; depth = 0
    for i, c in enumerate(first):
        if c == '(': depth += 1
        elif c == ')': depth -= 1
        if (c == ',' and depth <= 0) or depth < 0: first = first[:i]; break
    want |= {('loop_' if m[1] == 'Hold' else '') + n for n in re.findall(r'"(\w+)"', first)}
want |= set(re.findall(r'Find\("(\w+)"\)', code))
have, cave = set(), set()
for f in (root/'Assets/Wyrwa/Resources/Sound').glob('*.wav'):
    n = f.stem; (cave if n.endswith('_cave') else have).add(re.sub(r'_(\d+|cave)$', '', n))
print(len(want), 'used in the code,', len(have), 'recorded'); bad = 0
for title, x in (('without a file', want-have), ('never used', have-want), ('echo without a sound', cave-have)):
    if x: bad = 1; print(title+':', *sorted(x))
if '-list' in sys.argv: print(*sorted(want))
sys.exit(bad)
