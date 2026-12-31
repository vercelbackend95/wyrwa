"""Makes every sound of the game out of recordings: mix.py <folder with recordings> [names ...]. The recipes are in recipes.py."""
import sys, re, pathlib, hashlib
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from dsp import *
from recipes import ALL
root = pathlib.Path(__file__).resolve().parents[2]; out = root / 'Assets/Wyrwa/Resources/Sound'; raw = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else None

@lru_cache(12)
def rec(k): return load(raw / f'{k}.wav')
def rms(x):
    p = np.concatenate([[0], np.cumsum((x ** 2).mean(axis=1))]); w = min(len(x), HZ // 20); return np.sqrt((p[w:] - p[:-w]).max() / w) + 1e-9
def layer(k, g=0, at=0, n=None, len_=None, p=0, lo=0, hi=0, a=.001, b=.08, rev=False, start=None, w=1):
    """One recording: n = which of its events (default the strongest), start = second to cut at instead, len_ = seconds, p = semitones, a/b = fades, w = stereo width."""
    x = rec(k)
    if start is None: h = hits(x); start = (h[min(n, len(h) - 1)] if n is not None else max(h, key=lambda q: q[1]))[0] / HZ
    r = 2 ** (p / 12); i = int(start * HZ); x = x[i:i + int(len_ * r * HZ) if len_ else None]
    if lo or hi: x = band(x, lo, hi)
    if p: x = pitch(x, p)
    if rev: x = x[::-1]
    x = fade(x, a, b); m = x.mean(axis=1, keepdims=True); x = m + (x - m) * w; return int(at * HZ), x * (.2 / rms(x)) * 10 ** (g / 20)
def weight(x, share=.38, split=130):
    """A phone cannot play the lowest octaves: keeps them to a part of the whole and adds their overtones, which every speaker plays."""
    low = band(x, hi=split, slope=2); rest = x - low; a, b = (low ** 2).sum(), (rest ** 2).sum()
    if a <= 0 or a / (a + b) < share * .6: return x
    m = np.abs(low).max() + 1e-9; over = band(np.tanh(low / m * 4) * m, lo=split * 1.2, hi=900); c = (over ** 2).sum() + 1e-12; rest = rest + over * min(1.2, np.sqrt(.35 * a / c)); b = (rest ** 2).sum()
    return rest + low * min(1, np.sqrt(share / (1 - share) * b / a))
def loop(x, cross=.45):
    """Even loudness from end to end; Sfx overlaps the two ends itself."""
    e = np.sqrt(np.convolve((x ** 2).mean(axis=1), np.ones(HZ // 2) / (HZ // 2), 'same')) + 1e-6; return x * np.clip(np.median(e) / e, .4, 2.5)[:, None]
def make(name):
    r = ALL[name]; info = []
    for f in out.glob(f'{name}_*.wav'):
        if re.fullmatch(re.escape(name) + r'_(\d+|cave)', f.stem): f.unlink()
    for t, layers in enumerate(r['takes']):
        L = [layer(**q) for q in layers]; first = min(at for at, _ in L); x = np.zeros((max(at + len(y) for at, y in L), 2))
        for at, y in L: x[at:at + len(y)] += y
        x = band(x, lo=r['lo']); x = x * (.5 / (np.abs(x).max() + 1e-9)); x = drive(x, r['drive']); x = weight(x)
        if r['len']: x = x[:int(r['len'] * HZ)]
        if r['loop']: x = loop(x)
        for _ in range(3): x = limit(x * 10 ** (min(24, r['lufs'] - loud(x)) / 20), .89)
        e = np.flatnonzero(np.abs(x).max(axis=1) > .0012); x = x[:e[-1] + 1] if len(e) else x
        if not r['loop']: x = fade(x, .0005, min(.12, len(x) / HZ / 4))
        hz = r['hz']; save(out / (f'{name}.wav' if r['loop'] else f'{name}_{t + 1}.wav'), x, r['mono'], hz); info.append(f'{len(x) / HZ:.2f}s {loud(x):.1f}')
        if t == 0 and r['cave']: y = cave(x, r['cave']); y *= 10 ** ((r['lufs'] - 7 - loud(y)) / 20); save(out / f'{name}_cave.wav', fade(limit(y, .8), .001, .3), False, 22050)
    return f'{name}: ' + ', '.join(info)
if __name__ == '__main__':
    out.mkdir(parents=True, exist_ok=True); names = sys.argv[2:] or list(ALL); bad = 0
    with ProcessPoolExecutor(5) as ex:
        for n, f in [(n, ex.submit(make, n)) for n in names]:
            try: print(f.result())
            except Exception as e: bad = 1; print('FAILED', n, repr(e))
    sys.exit(bad)
