"""Small sound workshop: reads any recording through ffmpeg, cuts single hits out of it, layers them and sets the loudness.
Needs numpy (Blender's own python has it) and ffmpeg."""
import subprocess, wave, pathlib
import numpy as np
HZ = 44100

def load(path, hz=HZ):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', str(path), '-f', 'f32le', '-ac', '2', '-ar', str(hz), '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).astype(np.float64)

def env(x, win=.004):
    m = np.abs(x).max(axis=1); n = max(1, int(win * HZ)); k = len(m) // n; return m[:k * n].reshape(k, n).max(axis=1), n

def hits(x, floor=-26, gap=.18):
    """Start and strength of every separate event, in samples."""
    e, n = env(x); top = e.max() + 1e-9; on = e > top * 10 ** (floor / 20); out = []; quiet = int(gap * HZ / n); last = -quiet
    for i in np.flatnonzero(on):
        if i - last >= quiet: out.append([max(0, i * n - int(.003 * HZ)), 0.])
        out[-1][1] = max(out[-1][1], e[i] / top); last = i
    return out

def band(x, lo=0, hi=0, slope=2):
    """Smooth high-pass at lo and low-pass at hi, without shifting the attack."""
    n = 1 << int(np.ceil(np.log2(len(x) + HZ // 10))); f = np.fft.rfftfreq(n, 1 / HZ); g = np.ones_like(f)
    if lo: g *= 1 / np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** (2 * slope * 2))
    if hi: g *= 1 / np.sqrt(1 + (f / hi) ** (2 * slope * 2))
    return np.fft.irfft(np.fft.rfft(x, n, axis=0) * g[:, None], n, axis=0)[:len(x)]

def pitch(x, semi):
    r = 2 ** (semi / 12)
    if r > 1: x = band(x, hi=HZ * .45 / r, slope=4)
    t = np.arange(0, len(x) - 1, r); i = t.astype(int); f = (t - i)[:, None]
    a, b, c, d = (x[np.clip(i + k, 0, len(x) - 1)] for k in (-1, 0, 1, 2))      # cubic
    return b + .5 * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)))

def fade(x, a=.001, b=.05):
    x = x.copy(); n = min(len(x), int(a * HZ)); m = min(len(x), int(b * HZ))
    if n: x[:n] *= np.linspace(0, 1, n)[:, None]
    if m: x[-m:] *= (np.cos(np.linspace(0, np.pi, m)) * .5 + .5)[:, None]
    return x

def loud(x):
    """Loudness of the loudest 0.4 s in dB, weighted like the ear (LUFS without the gate)."""
    y = band(x, lo=60); n = len(y); f = np.fft.rfftfreq(n, 1 / HZ); y = np.fft.irfft(np.fft.rfft(y, axis=0) * (1 + .585 / (1 + (1500 / np.maximum(f, 1)) ** 4))[:, None], n, axis=0)
    p = np.concatenate([[0], np.cumsum((y ** 2).mean(axis=1) * 2)]); w = min(n, int(.4 * HZ)); return 10 * np.log10((p[w:] - p[:-w]).max() / int(.4 * HZ) + 1e-12) - .691

def drive(x, k):
    """Warm saturation: more weight without a higher peak."""
    return np.tanh(x * k) / np.tanh(k) if k else x

def limit(x, peak=.89, look=.003, release=.06):
    n = int(look * HZ); m = np.abs(x).max(axis=1); need = np.minimum(1, peak / np.maximum(m, 1e-9)); pad = np.concatenate([need, np.ones(n)])
    low = np.lib.stride_tricks.sliding_window_view(pad, n + 1).min(axis=1); g = np.empty_like(low); k = np.exp(-1 / (release * HZ)); v = 1.
    for i, q in enumerate(low.tolist()): v = q if q < v else 1 - (1 - v) * k if 1 - (1 - v) * k < q else q; g[i] = v
    s = np.convolve(np.concatenate([np.full(n, g[0]), g]), np.ones(n + 1) / (n + 1), 'valid')[:len(x)]; return np.clip(x * s[:, None], -peak, peak)

_ir = {}
def cave(x, tail=1.9, seed=3):
    """Only the echo of a rock hall: a few hard reflections, then a dark tail."""
    if tail not in _ir:
        r = np.random.default_rng(seed); n = int(tail * HZ); t = np.arange(n) / HZ; ir = np.zeros((n, 2))
        for c in range(2):
            z = r.standard_normal(n)[:, None].repeat(2, 1); bright = band(z, 250, 4200)[:, 0] * np.exp(-t * 6.9 / (tail * .45)); dark = band(z, 90, 1100)[:, 0] * np.exp(-t * 6.9 / tail); ir[:, c] = (bright * .7 + dark) * np.clip((t - .018) / .05, 0, 1)
            for _ in range(9): ir[int(r.uniform(.019, .13) * HZ), c] += r.choice([-1, 1]) * r.uniform(2, 6)
        _ir[tail] = ir / np.sqrt((ir ** 2).sum(axis=0))
    ir = _ir[tail]; n = 1 << int(np.ceil(np.log2(len(x) + len(ir)))); y = np.fft.irfft(np.fft.rfft(band(x, 80, 6000), n, axis=0) * np.fft.rfft(ir, n, axis=0), n, axis=0); return y[:len(x) + len(ir)]

def save(path, x, mono, hz=HZ):
    if hz != HZ: x = pitch_rate(x, hz)
    x = x.mean(axis=1, keepdims=True) if mono else x; r = np.random.default_rng(1); d = (r.random(x.shape) - r.random(x.shape)) / 32768
    with wave.open(str(path), 'wb') as w: w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(hz); w.writeframes((np.clip(x + d, -1, 1) * 32767).astype('<i2').tobytes())
def pitch_rate(x, hz):
    r = HZ / hz; x = band(x, hi=hz * .44, slope=6); t = np.arange(0, len(x) - 1, r); i = t.astype(int); f = (t - i)[:, None]; return x[i] * (1 - f) + x[np.minimum(i + 1, len(x) - 1)] * f
