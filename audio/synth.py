"""Instruments for Bigger Than the Barn. Everything heard in the game is computed here from sines, noise, strings and filters: no samples."""
import numpy as np, ctypes, os, subprocess, tempfile
from scipy import signal
import soundfile as sf
SR = 44100; HERE = os.path.dirname(os.path.abspath(__file__)); BUILD = os.path.join(os.path.dirname(HERE), "build", "audio"); os.makedirs(BUILD, exist_ok=True)
def _lib():
    so = os.path.join(BUILD, "core.so"); src = os.path.join(HERE, "core.c")
    if not os.path.exists(so) or os.path.getmtime(so) < os.path.getmtime(src):
        t = so + f".{os.getpid()}"; subprocess.check_call(["gcc", "-O3", "-march=native", "-ffast-math", "-shared", "-fPIC", "-o", t, src, "-lm"]); os.replace(t, so)
    return ctypes.CDLL(so)
C = _lib(); D = ctypes.c_double; I = ctypes.c_int
def P(a): return a.ctypes.data_as(ctypes.c_void_p)
F = lambda a, n: np.ascontiguousarray(np.broadcast_to(np.asarray(a, np.float32), (n,)))
A64 = lambda a: np.ascontiguousarray(a, np.float64)

NAMES = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}
def midi(s): 
    p = NAMES[s[0]]; i = 1
    while s[i] in '#b': p += 1 if s[i] == '#' else -1; i += 1
    return p + 12 * (int(s[i:]) + 1)
hz = lambda m: 440 * 2 ** ((m - 69) / 12)
db = lambda x: 10 ** (x / 20)

# ---------- building blocks
def table(amps, nh_max=None, seed=0, size=2048):
    """One period from harmonic loudnesses."""
    k = np.arange(1, len(amps) + 1); r = np.random.default_rng(seed); ph = r.uniform(0, 2 * np.pi, len(amps)) if seed else np.zeros(len(amps)); s = np.zeros(size // 2 + 1, complex); m = min(len(amps), size // 2 - 1); s[1:m + 1] = np.asarray(amps[:m]) * np.exp(1j * (ph[:m] - np.pi / 2)) * size / 2; t = np.fft.irfft(s, size); return np.append(t, t[0]).astype(np.float32)
def harm(f0, fn, top=15000):
    n = max(1, int(min(SR * .46, top) / f0)); k = np.arange(1, n + 1); return fn(k, k * f0)
def osc(n, f, a, tabs, b=0, ph=0.0, out=None):
    tabs = np.ascontiguousarray(np.atleast_2d(tabs), np.float32); o = np.zeros(n, np.float32) if out is None else out
    C.osc(P(o), I(n), P(F(f, n)), P(F(a, n)), P(F(b, n)), P(tabs), I(tabs.shape[0]), I(tabs.shape[1] - 1), D(ph % 1), D(SR)); return o
def modes(n, f, a, t60, rng=None, out=None):
    f = A64(f); a = A64(a); t = A64(np.broadcast_to(t60, f.shape)); ph = A64(rng.uniform(-.3, .3, len(f)) if rng is not None else np.zeros(len(f))); o = np.zeros(n, np.float32) if out is None else out; C.modes(P(o), I(n), I(len(f)), P(f), P(a), P(t), P(ph), D(SR)); return o
def pluck_raw(n, f0, t60, dull, stiff, exc):
    g = 10 ** (-3 / (max(f0, 20) * t60)); o = np.zeros(n, np.float32); e = np.ascontiguousarray(exc, np.float32); C.pluck(P(o), I(n), D(f0), D(min(g, .99995)), D(dull), D(stiff), P(e), I(len(e)), D(SR)); return o
def svf(x, fc, q=.7, mode='low'):
    x = np.ascontiguousarray(x, np.float32); o = np.zeros_like(x); C.svf(P(o), P(x), I(len(x)), P(F(fc, len(x))), D(q), I({'low': 0, 'band': 1, 'high': 2}[mode]), D(SR)); return o
def formants(x, fs, bws, ams):
    x = np.ascontiguousarray(x, np.float32); o = np.zeros_like(x); n = len(x)
    for f, b, a in zip(fs, bws, ams): C.reson(P(o), P(x), I(n), P(F(f, n)), P(F(b, n)), P(F(a, n)), D(SR))
    return o
def bp(x, lo, hi, order=2): return signal.sosfilt(signal.butter(order, [lo, min(hi, SR * .47)], 'band', fs=SR, output='sos'), x).astype(np.float32)
def lp(x, f, order=2): return signal.sosfilt(signal.butter(order, min(f, SR * .47), 'low', fs=SR, output='sos'), x).astype(np.float32)
def hp(x, f, order=2): return signal.sosfilt(signal.butter(order, f, 'high', fs=SR, output='sos'), x).astype(np.float32)
def N(s): return max(8, int(round(s * SR)))
def T(n): return np.arange(n, dtype=np.float32) / SR
def noise(n, rng): return rng.standard_normal(n).astype(np.float32)
def pink(n, rng, tilt=1.0): 
    s = np.fft.rfft(rng.standard_normal(n)); f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 20); s *= (f / 1000) ** (-tilt / 2); x = np.fft.irfft(s, n); return (x / (np.std(x) + 1e-9)).astype(np.float32)
def drift(n, rng, hzs=3, depth=1.0):
    """Smooth random wander, about -1..1."""
    m = max(4, int(n / SR * hzs) + 4); p = rng.standard_normal(m) * depth * .5; x = np.linspace(0, m - 1.001, n); i = x.astype(int); u = x - i; u = u * u * (3 - 2 * u); return (p[i] * (1 - u) + p[np.minimum(i + 1, m - 1)] * u).astype(np.float32)
def env(n, pts):
    """Straight lines through (seconds, level)."""
    t, v = zip(*pts); return np.interp(np.arange(n) / SR, t, v).astype(np.float32)
def adsr(n, a, d, s, r, hold):
    """Rounded attack, decay to s, release starting at hold seconds."""
    t = np.arange(n) / SR; e = (1 - np.exp(-t / max(a, 1e-4) * 3)) * (s + (1 - s) * np.exp(-t / max(d, 1e-3))); rel = np.where(t > hold, np.exp(-(t - hold) / max(r, 1e-3) * 3), 1); return (e * rel).astype(np.float32)
def fade(x, i=.001, o=.01):
    x = np.array(x, np.float32); a, b = min(N(i), x.shape[-1] // 2), min(N(o), x.shape[-1] // 2); x[..., :a] *= np.linspace(0, 1, a, dtype=np.float32); x[..., -b:] *= np.linspace(1, 0, b, dtype=np.float32) ** 2; return x
def norm(x, peak=.9): m = np.max(np.abs(x)); return x * (peak / m) if m > 0 else x
def add(dst, x, at, g=1.0):
    """Mix x into dst at a time in seconds."""
    i = int(round(at * SR)); 
    if i < 0: x = x[..., -i:]; i = 0
    n = min(x.shape[-1], dst.shape[-1] - i)
    if n > 0: dst[..., i:i + n] += x[..., :n] * g
def pan(x, p, haas=.00035):
    """Mono to stereo: level and a hair of delay."""
    if x.ndim == 2: return x
    a = (p + 1) * np.pi / 4; d = int(abs(p) * haas * SR); l, r = x * np.cos(a) * 1.414, x * np.sin(a) * 1.414
    if d: 
        if p > 0: l = np.concatenate([np.zeros(d, np.float32), l[:-d]])
        else: r = np.concatenate([np.zeros(d, np.float32), r[:-d]])
    return np.stack([l, r]).astype(np.float32)

# ---------- rooms
_ir = {}
def ir(kind):
    """Stereo impulse responses of rooms that do not exist: early echoes off walls, then noise that gets darker as it dies."""
    if kind in _ir: return _ir[kind]
    t60, dark, pre, early, seed = {'parlour': (.75, 4200, .004, 9, 11), 'barn': (1.3, 5200, .010, 12, 12), 'hall': (2.3, 5600, .018, 14, 13), 'minster': (4.2, 4200, .030, 16, 14), 'valley': (3.0, 2600, .06, 6, 15), 'den': (1.5, 2400, .008, 14, 16)}[kind]
    rng = np.random.default_rng(seed); n = N(t60 * 1.15); t = np.arange(n) / SR; o = np.zeros((2, n), np.float32); bands = [(60, 250, 1.1), (250, 1000, 1.0), (1000, 3000, .82), (3000, 7000, .55), (7000, 14000, .32)]
    for c in range(2):
        x = np.zeros(n)
        for lo, hi, k in bands: w = signal.sosfiltfilt(signal.butter(2, [lo, hi], 'band', fs=SR, output='sos'), rng.standard_normal(n)); x += w * np.exp(-6.9 * t / (t60 * k)) * (1 if hi < dark else (dark / hi) ** .8)
        x *= np.minimum(1, t / (pre + .02)) ** 1.0; x[:N(pre)] *= .1; x /= np.sqrt(np.sum(x ** 2)); e = np.zeros(n)
        for q in range(early): d = pre * .4 + rng.uniform(0, pre * 2 + .03) ; e[min(n - 1, N(d))] += rng.choice([-1, 1]) * .32 * np.exp(-d * 18)
        o[c] = lp((x + e * .5).astype(np.float32), dark * 2.2, 1)
    _ir[kind] = o; return o
def reverb(x, kind, wet=.25, dry=1.0):
    x = x if x.ndim == 2 else np.stack([x, x]); h = ir(kind); w = np.stack([signal.oaconvolve(x[c], h[c])[:x.shape[1]] for c in range(2)]); return (x * dry + w * wet).astype(np.float32)
_body = {}
def body(x, kind):
    """The wooden box of a string instrument: a few dozen ringing modes, as a short filter."""
    if kind not in _body:
        lo, hi, n, seed, main = {'violin': (260, 6500, 46, 3, [(275, 1.0), (460, 1.2), (550, .9), (1000, .5), (2400, 1.0), (3000, .9)]), 'cello': (90, 4200, 40, 5, [(98, 1.0), (180, 1.2), (220, .9), (600, .6), (1500, .6), (2000, .5)]), 'guitar': (90, 5000, 40, 7, [(105, 1.2), (205, 1.2), (400, .7), (900, .5), (2100, .6)])}[kind]
        rng = np.random.default_rng(seed); f = np.concatenate([[m[0] for m in main], np.exp(rng.uniform(np.log(lo), np.log(hi), n))]); a = np.concatenate([[m[1] for m in main], rng.uniform(.15, .55, n) * rng.choice([-1, 1], n)]); L = N(.06); h = modes(L, f, a * f / 1500, np.clip(14 / f, .004, .06), rng); h = fade(h, 0, .02); h /= np.max(np.abs(np.fft.rfft(h, 65536))) ; h *= .9; h[0] += .30; _body[kind] = h
    return signal.oaconvolve(x, _body[kind] if x.ndim == 1 else _body[kind][None, :], axes=-1)[..., :x.shape[-1]].astype(np.float32)

# ---------- instruments. All: (midi note, seconds held, loudness 0..1, rng) -> samples
def kalimba(m, d, v, r):
    f = hz(m + r.normal(0, .03)); n = N(1.9); x = modes(n, [f, f * 2.003, f * 5.9 * r.uniform(.98, 1.02), f * 6.6, f * 11.2], np.array([1, .06, .16 * v, .07 * v, .05 * v]) * v, np.array([1.5, .5, .16, .12, .06]) * (440 / f) ** .35, r); th = lp(noise(N(.03), r), 700) * np.exp(-T(N(.03)) * 160) * .7 * v; add(x, th, 0); nail = bp(noise(N(.012), r), 2500, 7000) * np.exp(-T(N(.012)) * 500) * .25 * v; add(x, nail, 0); return fade(x, .0008, .1) * .5
def string(m, d, v, r, t60=1.2, dull=.35, bodyk='guitar', pick=.16, soft=1.0, stiff=0.0):
    f = hz(m + r.normal(0, .025)); L = SR / f; e = noise(int(L) + 1, r); e -= e.mean(); e = lp(np.tile(e, 3), min(1500 + 7000 * v * soft, 16000), 1)[-len(e):]; k = max(1, int(L * pick)); e = e - np.roll(e, k) * .9; n = N(min(t60 * 1.6, d + t60 * .6 + .1)); x = pluck_raw(n, f, t60, dull, stiff, e * .35 * v); damp = np.where(T(n) > d + .02, np.exp(-(T(n) - d - .02) * 9), 1); return fade(body(x * damp, bodyk), .0005, .05)
def pizz(m, d, v, r): return string(m, .6, v, r, t60=.75 * (300 / hz(m)) ** .3, dull=.42, bodyk='violin' if m > 58 else 'cello', pick=.22, soft=.5) * 1.5
def harp(m, d, v, r): return string(m, max(d, 1.4), v, r, t60=2.6 * (300 / hz(m)) ** .3, dull=.28, bodyk='guitar', pick=.35, soft=.7) * 1.1
def musicbox(m, d, v, r):
    f = hz(m + r.normal(0, .05)); x = modes(N(2.6), [f, f * 1.0015, f * 2.01, f * 6.27, f * 17.5], np.array([.7, .3, .10, .18, .05]) * v, [1.9, 1.7, .7, .3, .07], r); add(x, bp(noise(N(.01), r), 3000, 9000) * np.exp(-T(N(.01)) * 600) * .18, r.uniform(0, .001)); return fade(x, .0005, .2) * .42
def glock(m, d, v, r):
    f = hz(m); return fade(modes(N(1.8), [f, f * 2.756, f * 5.404, f * 8.93], np.array([1, .42, .2, .1]) * v, [1.4, .7, .3, .15], r), .0005, .2) * .32
def vib(n, r, rate, cents, delay, m, scoop=0, drft=5):
    """Pitch in Hz over time: a small scoop into the note, slow wander, vibrato that arrives late."""
    t = T(n); w = np.clip((t - delay) / .35, 0, 1); ph = 2 * np.pi * np.cumsum(rate * (1 + .06 * drift(n, r, 2))) / SR + r.uniform(0, 6); c = cents * w * np.sin(ph) - scoop * np.exp(-t * 28) + drift(n, r, 3) * drft + r.normal(0, 2.5); return (hz(m) * 2 ** (c / 1200)).astype(np.float32), w * np.sin(ph)
def recorder(m, d, v, r):
    n = N(d + .16); f, w = vib(n, r, 4.9, 7, .22, m, 45, 4); e = adsr(n, .035, .3, .88, .06, d) * (1 + .07 * w + .05 * drift(n, r, 4)); h0 = lambda k, q: np.array([1, .10, .12, .02, .03, .01, .008, .004][:len(k)] + [0] * max(0, len(k) - 8)); h1 = lambda k, q: np.array([1, .22, .30, .06, .10, .03, .03, .015][:len(k)] + [0] * max(0, len(k) - 8))
    x = osc(n, f, e, np.stack([table(harm(hz(m), h0)), table(harm(hz(m), h1))]), np.clip(.35 + .4 * v + .15 * w, 0, 1)); nz = noise(n, r); air = bp(nz, hz(m) * .9, min(hz(m) * 2.4, 12000), 1) * .055 + hp(nz, 4500, 1) * .008; ch = np.exp(-T(n) * 55); x += air * e * (1 + 5 * ch * v) + osc(n, f * 3.02, ch * .10 * v, table([1.0])); return fade(x, .004, .02) * .5 * (.6 + .4 * v)
def clarinet(m, d, v, r):
    n = N(d + .14); f, w = vib(n, r, 5, 4, .3, m, 20, 4); e = adsr(n, .05, .5, .92, .05, d) * (1 + .05 * drift(n, r, 3)); hi = np.clip((m - 69) / 14, 0, 1)
    def H(bright): return lambda k, q: np.where(k % 2 == 1, 1.0 / k ** (2.1 - bright), (.05 + .45 * hi) / k ** (1.7 - bright)) * np.exp(-q / (1500 + 3500 * bright)) * (1 + .7 * np.exp(-((q - 1500) / 500) ** 2))
    x = osc(n, f, e, np.stack([table(harm(hz(m), H(.35))), table(harm(hz(m), H(1.0)))]), np.clip(e * (.35 + .6 * v), 0, 1)); x += bp(noise(n, r), 900, 5000, 1) * e * .008; return fade(x, .006, .02) * .5 * (.55 + .45 * v)
def reedy(fms, slope):
    return lambda k, q: sum(a * np.exp(-((q - f) / b) ** 2) for f, b, a in fms) / k ** slope + .02 / k
def bassoon(m, d, v, r):
    n = N(d + .10); f, w = vib(n, r, 5.2, 7, .25, m, 25, 5); e = adsr(n, .025, .25, .85, .04, d); a = table(harm(hz(m), reedy([(480, 260, 1), (1150, 420, .28), (2300, 700, .06)], .15), 6000), seed=3); b = table(harm(hz(m), reedy([(520, 300, 1), (1200, 500, .55), (2500, 900, .2)], .05), 9000), seed=3); x = osc(n, f, e, np.stack([a, b]) , np.clip(e * v, 0, 1)); x = norm(x, .5) + bp(noise(n, r), 400, 3000, 1) * e * .006; return fade(x, .004, .02) * (.5 + .5 * v)
def accordion(m, d, v, r):
    n = N(d + .10); e = adsr(n, .03, .6, .9, .045, d) * (1 + .06 * drift(n, r, 5)); o = np.zeros((2, n), np.float32); fn = lambda s: (lambda k, q: 1 / k ** s * (1 + .9 * np.exp(-((q - 1500) / 600) ** 2)) * np.exp(-q / 5200)); tb = np.stack([table(harm(hz(m), fn(1.35)), seed=5), table(harm(hz(m), fn(.85)), seed=5)])
    for c, p in ((-9, -.45), (0, 0), (8, .45)): x = osc(n, hz(m + (c + r.normal(0, 1)) / 100) * (1 + .0004 * drift(n, r, 3)), e, tb, np.clip(.2 + .6 * v * e, 0, 1), r.uniform()); o += pan(x, p)
    o += pan(bp(noise(n, r), 1500, 6000, 1) * e * .006, 0); return fade(o, .004, .02) * .16 * (.5 + .5 * v)
def section(m, d, v, r, players=6, spread=.5, centre=0., attack=.09, rel=.12, vibc=16, bright=.8, bodyk='violin', trem=0, detune=6):
    """A desk of bowed strings: every player has their own tuning, vibrato, moment of starting and chair."""
    n = N(d + rel * 2 + .1); o = np.zeros((2, n), np.float32); f0 = hz(m); fn = lambda c: (lambda k, q: (1 / k ** .95) * np.abs(np.sin(np.pi * k * .11) + .25) * np.exp(-q / c)); tb = np.stack([table(harm(f0, fn(1300 * bright + f0)), seed=9), table(harm(f0, fn(5200 * bright + f0)), seed=9)])
    for q in range(players):
        late = abs(r.normal(0, .012)); f, w = vib(n, r, r.uniform(4.9, 6.2), vibc * r.uniform(.6, 1.2), .12, m, 14, 6); f *= 2 ** (r.normal(0, detune) / 1200); e = adsr(n, attack * r.uniform(.8, 1.3), .5, .85, rel, d - late) * (1 + .08 * drift(n, r, 5))
        if trem: t = T(n); e *= .35 + .65 * np.abs(np.sin(np.pi * (trem * t * (1 + .02 * drift(n, r, 1)) + r.uniform(0, .3)))) ** .6
        x = osc(n, f, e, tb, np.clip(e * (.15 + .85 * v) + .06 * w, 0, 1), r.uniform()); x += bp(noise(n, r), 1800, 7000, 1) * e * .012 * v; p = centre + spread * ((q + .5) / players * 2 - 1); add(o, pan(x, float(np.clip(p, -1, 1))), late)
    return fade(body(o, bodyk), .004, .03) * .55 / players ** .6 * (.45 + .55 * v)
violins = lambda m, d, v, r: section(m, d, v, r, 7, .45, -.35)
violas = lambda m, d, v, r: section(m, d, v, r, 5, .35, .1, bright=.7)
celli = lambda m, d, v, r: section(m, d, v, r, 5, .3, .35, .10, .14, 14, .62, 'cello')
basses = lambda m, d, v, r: section(m, d, v, r, 3, .2, .5, .11, .14, 8, .5, 'cello')
def fiddle(m, d, v, r): 
    n = N(d + .22); f, w = vib(n, r, 5.7, 20, .18, m, 30, 4); e = adsr(n, .07, .6, .9, .09, d) * (1 + .07 * drift(n, r, 4) + .04 * w); fn = lambda c: (lambda k, q: 1 / k ** .9 * np.abs(np.sin(np.pi * k * .13) + .3) * np.exp(-q / c)); x = osc(n, f, e, np.stack([table(harm(hz(m), fn(2000)), seed=4), table(harm(hz(m), fn(6500)), seed=4)]), np.clip(e * v + .1 * w, 0, 1)); x += bp(noise(n, r), 2000, 8000, 1) * e * .014; return fade(body(x, 'violin'), .004, .03) * .75 * (.45 + .55 * v)
def brass(m, d, v, r, players=3, soft=700, loud=3400, attack=.045, centre=0., spread=.3, rel=.09, peak=350):
    n = N(d + rel * 2 + .06); o = np.zeros((2, n), np.float32); f0 = hz(m); fn = lambda c, s: (lambda k, q: 1 / k ** s * np.exp(-q / c) * (1 + 1.2 * np.exp(-((q - peak * 1.6) / peak) ** 2))); tb = np.stack([table(harm(f0, fn(soft * .5 + f0 * .5, .6)), seed=6), table(harm(f0, fn(soft + f0 * .7, .45)), seed=6), table(harm(f0, fn(loud + f0, .30)), seed=6)]); tb /= np.sqrt(np.mean(tb ** 2, axis=1, keepdims=True)) * 2.2
    for q in range(players):
        late = abs(r.normal(0, .008)); f, w = vib(n, r, 5.1, 5, .35, m, 40, 5); f *= 2 ** (r.normal(0, 4) / 1200); e = adsr(n, attack * r.uniform(.85, 1.2), .22, .82, rel, d - late) * (1 + .05 * drift(n, r, 4)); blip = 1 + .25 * np.exp(-((T(n) - attack) / .02) ** 2) * v
        x = osc(n, f, e * blip, tb, np.clip(e ** 1.3 * (.1 + .9 * v) * blip, 0, 1), r.uniform()); add(o, pan(x, centre + spread * ((q + .5) / players * 2 - 1)), late)
    return fade(o, .004, .02) * .5 / players ** .6 * (.35 + .65 * v)
horns = lambda m, d, v, r: brass(m, d, v, r, 4, 520, 2300, .055, -.35, .25, peak=330)
bones = lambda m, d, v, r: brass(m, d, v, r, 3, 650, 3600, .04, .35, .2, peak=480)
trumpets = lambda m, d, v, r: brass(m, d, v, r, 3, 1200, 6500, .028, .15, .2, peak=1100)
tuba = lambda m, d, v, r: brass(m, d, v, r, 1, 260, 1100, .05, .3, 0, peak=200)
VOW = {'oo': [(330, 80, 1), (760, 90, .18), (2350, 160, .02), (3000, 200, .012)], 'oh': [(430, 90, 1), (820, 100, .4), (2550, 180, .05), (3000, 220, .04)], 'ah': [(690, 120, 1), (1120, 120, .6), (2700, 200, .16), (3200, 260, .12)], 'mm': [(250, 70, 1), (900, 200, .05), (2200, 250, .01)]}
def vowel(name, up=1.0):
    fs = VOW[name]
    return lambda k, q: sum(a / np.sqrt(1 + ((q - f * up) / b) ** 2) for f, b, a in fs) / k ** .55
def choir(m, d, v, r, singers=6, soft='oo', loud='ah', centre=0., spread=.6, attack=.16, rel=.28):
    n = N(d + rel * 2.2); o = np.zeros((2, n), np.float32); up = 1.0 if m < 57 else 1.13; f0 = hz(m)
    for q in range(singers):
        u = up * r.uniform(.94, 1.07); tb = np.stack([table(harm(f0, vowel(soft, u), 7000), seed=int(r.integers(1, 99))), table(harm(f0, vowel(loud, u), 9000), seed=int(r.integers(1, 99)))]); tb /= np.sqrt(np.mean(tb ** 2, axis=1, keepdims=True)) * 2.5; late = abs(r.normal(0, .03)); f, w = vib(n, r, r.uniform(4.8, 6.0), r.uniform(12, 30), .25, m, 45, 9); f *= 2 ** (r.normal(0, 7) / 1200); e = adsr(n, attack * r.uniform(.8, 1.3), .8, .9, rel, d - late) * (1 + .10 * drift(n, r, 3) + .06 * w); x = osc(n, f, e, tb, np.clip(e * (.15 + .85 * v) + .05 * w, 0, 1), r.uniform()); x += bp(noise(n, r), 1500, 6000, 1) * e * .008; add(o, pan(x, float(np.clip(centre + spread * ((q + .5) / singers * 2 - 1), -1, 1))), late)
    return fade(o, .01, .05) * .5 / singers ** .6 * (.4 + .6 * v)
def organ(m, d, v, r, stops=((1, 1), (2, .5), (3, .12), (4, .22))):
    n = N(d + .3); e = adsr(n, .05, .3, .95, .12, d); o = np.zeros((2, n), np.float32)
    for i, (k, a) in enumerate(stops): fq = hz(m) * k * 2 ** (r.normal(0, 2) / 1200); x = osc(n, fq * (1 + .0002 * drift(n, r, 2)), e * a, table(harm(fq, lambda k, q: 1 / k ** 2.2)), 0, r.uniform()); x += bp(noise(n, r), fq, fq * 4 + 200, 1) * e * a * (.01 + .12 * np.exp(-T(n) * 40)); o += pan(x, (-1) ** i * .3)
    return fade(o, .01, .05) * .3 * v
def timpani(m, d, v, r):
    f = hz(m); n = N(1.9); x = modes(n, f * np.array([1, 1.504, 1.742, 2.0, 2.245, 2.494, 2.98, .84]), np.array([1, .62, .25, .30, .14, .15, .07, .25]) * np.array([1, .6 + .4 * v] + [.3 + .7 * v] * 6), [1.4, 1.0, .5, .7, .4, .45, .3, .12], r); add(x, lp(noise(N(.05), r), 380 + 900 * v) * np.exp(-T(N(.05)) * 70) * 1.2 * v, 0); return fade(x, .001, .2) * .55 * v
def bodhran(m, d, v, r, hi=0):
    f = (92 if not hi else 175) * r.uniform(.97, 1.03); n = N(.6); t = T(n); g = 1 + .25 * np.exp(-t * 45) * v; x = np.zeros(n, np.float32)
    for q, a, k in ((1, 1, 11), (1.59, .5, 16), (2.14, .32, 22), (2.65, .2, 30), (3.6, .12, 40)): x += np.sin(2 * np.pi * np.cumsum(f * q * g) / SR + r.uniform(0, 1)) * a * np.exp(-t * k * (1.6 if hi else 1))
    add(x, bp(noise(N(.03), r), 500 if not hi else 900, 3800) * np.exp(-T(N(.03)) * 170) * (1.1 if hi else .55), 0); return fade(x, .001, .1) * .42 * v
def tak(m, d, v, r): return bodhran(m, d, v, r, 1)
def snare(m, d, v, r):
    n = N(.30); x = modes(n, [186, 278, 334, 440], np.array([.7, .5, .3, .2]) * v, [.13, .1, .08, .06], r); nz = bp(noise(n, r), 1400, 9000, 1); return fade(x + nz * np.exp(-T(n) * (17 + 10 * (1 - v))) * .55 * v, .0006, .05) * .42
def roll(m, d, v, r, hit=snare, v0=.15):
    o = np.zeros(N(d + .4), np.float32); t = 0
    while t < d: u = t / d; add(o, hit(m, .1, (v0 + (v - v0) * u) * r.uniform(.8, 1.1), r), t); t += r.uniform(.034, .043)
    return o
def cymbal(m, d, v, r, dec=2.2):
    n = N(dec * 1.3); f = np.exp(r.uniform(np.log(320), np.log(13000), 60)); x = modes(n, f, r.uniform(.2, 1, 60) * .05, np.clip(5000 / f, .25, 1.2) * dec * .6, r); w = hp(noise(n, r), 3500, 1) * np.exp(-T(n) * 3.4 / dec) * .30 + bp(noise(n, r), 700, 4000, 1) * np.exp(-T(n) * 9 / dec) * .16; return fade((x + w) * np.minimum(1, T(n) / .004), .001, .3) * .45 * v
def swell(m, d, v, r): n = N(d + .5); e = np.where(T(n) < d, (T(n) / d) ** 2.6, np.exp(-(T(n) - d) * 9)); return fade((bp(noise(n, r), 900, 6000, 1) * .4 + hp(noise(n, r), 5000, 1) * .35) * e, .01, .05) * .3 * v
def triangle(m, d, v, r): return fade(modes(N(2.2), [1650, 2590, 4310, 5240, 6920, 9100, 11600], np.array([.15, .3, .5, .35, .4, .3, .2]) * v, [1.6, 1.7, 1.5, 1.2, 1, .7, .5], r), .0008, .3) * .16
def tamb(m, d, v, r): n = N(.22); x = modes(n, r.uniform(4200, 12000, 24), r.uniform(.3, 1, 24) * .11, r.uniform(.04, .14, 24), r); return fade((x + hp(noise(n, r), 6000, 1) * np.exp(-T(n) * 28) * .28), .002, .04) * .32 * v
def block(m, d, v, r): f = (860 if m < 60 else 1180) * r.uniform(.98, 1.02); return fade(modes(N(.16), [f, f * 1.52, f * 2.6], np.array([1, .5, .25]) * v, [.06, .04, .02], r), .0006, .03) * .4
def bell(m, d, v, r, dec=5):
    f = hz(m); q = np.array([.5, .5015, 1, 1.0022, 1.19, 1.192, 1.5, 2, 2.004, 2.51, 2.66, 3.01, 4.02, 5.3, 6.7]); a = np.array([.5, .25, .6, .25, .55, .2, .25, .8, .4, .28, .22, .3, .2, .1, .06]); x = modes(N(dec * 1.2), f * q, a * v, np.array([1.3, 1.2, .9, .85, .7, .65, .45, .5, .45, .25, .2, .22, .13, .07, .04]) * dec, r); add(x, bp(noise(N(.03), r), 1200, 6000) * np.exp(-T(N(.03)) * 160) * .5 * v, 0); return fade(x, .001, .4) * .28

# ---------- scores
def tune(s, t0=0.0):
    """'D5:1 E5:.5 r:1 | ...' -> [(beat, midi, beats)]. Bars are only for reading."""
    o = []; t = t0
    for w in s.replace('|', ' ').split():
        n, d = w.split(':'); d = float(d)
        if n != 'r': o.append((t, midi(n), d))
        t += d
    return o
CH = {'': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'm7': (0, 3, 7, 10), 'maj7': (0, 4, 7, 11), 'sus4': (0, 5, 7), 'add9': (0, 2, 4, 7), 'dim': (0, 3, 6), '6': (0, 4, 7, 9)}
def chord(s):
    """'F#m7/A' -> (pitch classes, bass pitch class)."""
    c, _, b = s.partition('/'); i = 2 if len(c) > 1 and c[1] in '#b' else 1; root = midi(c[:i] + '4') % 12; pcs = [(root + k) % 12 for k in CH[c[i:]]]; return pcs, (midi(b + '4') % 12 if b else root)
def voices(chords, centre, count=3):
    """Close position chords that move as little as possible from one to the next."""
    prev = [centre + k for k in (-5, 0, 4, 9)][:count]; out = []
    for s in chords:
        pcs, _ = chord(s); pcs = pcs if len(pcs) <= count else [pcs[0], pcs[1], pcs[-1]] if count == 3 else pcs[:count]; best = None; cand = [p for p in range(centre - 11, centre + 13) if p % 12 in pcs]
        from itertools import combinations
        for c in combinations(cand, count):
            if len({q % 12 for q in c}) < min(count, len(pcs)) or c[-1] - c[0] > 15: continue
            k = sum(abs(a - b) for a, b in zip(c, prev)) + .25 * abs(np.mean(c) - centre)
            if best is None or k < best[0]: best = (k, c)
        prev = list(best[1]) if best else prev; out.append(prev)
    return out
def near(pc, m): 
    """The note of this name nearest to m."""
    return min((p for p in range(m - 12, m + 13) if p % 12 == pc), key=lambda p: abs(p - m))
class Bus:
    """One group of players on a stage, with its own room."""
    def __init__(s, sec, seed, bpm): s.x = np.zeros((2, N(sec)), np.float32); s.r = np.random.default_rng(seed); s.b = 60 / bpm
    def n(s, inst, beat, m, beats, v=.7, p=0., g=1., legato=.94, loose=.008, at=None):
        r = s.r; t = max(0, (s.at(beat) if at is None else at) + r.normal(0, loose)); s_ = s.span(beat, beats) * legato; add(s.x, pan(inst(m, s_, float(np.clip(v * r.uniform(.9, 1.08), .05, 1)), r), p), t, g)
    def at(s, beat): return beat * s.b
    def span(s, beat, beats): return s.at(beat + beats) - s.at(beat)
    def line(s, inst, notes, v=.7, p=0., g=1., legato=.94, tr=0, loose=.008, swell=.12, shape=None):
        """A phrase: a little louder where it is high and on the strong beats."""
        if not notes: return
        ms = [q[1] for q in notes]; mid, rg = np.mean(ms), max(3, np.ptp(ms))
        for b, m, d in notes: s.n(inst, b, m + tr, d, v * (1 + swell * (m - mid) / rg * 2 + (.06 if b % 4 == 0 else .02 if b % 2 == 0 else -.04)) * (shape(b) if shape else 1), p, g, legato, loose)
    def out(s, room, wet, dry=1., low=30): return hp(reverb(s.x, room, wet, dry), low)

def lufs(x):
    """Integrated loudness after ITU-R BS.1770."""
    x = np.atleast_2d(x); 
    b1, a1 = [1.5308412300503478, -2.6509799951547297, 1.169079079921587], [1.0, -1.6636551132560204, 0.7125954280732254]; b2, a2 = [1.0, -2.0, 1.0], [1.0, -1.9891696736297957, 0.9891990357870394]
    y = signal.lfilter(b2, a2, signal.lfilter(b1, a1, x, axis=-1), axis=-1); w, h = int(.4 * SR), int(.1 * SR); 
    if y.shape[1] < w: y = np.pad(y, ((0, 0), (0, w - y.shape[1])))
    c = np.cumsum(np.pad(np.sum(y ** 2, 0), (1, 0))); i = np.arange(0, y.shape[1] - w + 1, h); p = (c[i + w] - c[i]) / w; L = -.691 + 10 * np.log10(p + 1e-12); k = p[L > -70]
    if len(k) == 0: return -99.
    t = -.691 + 10 * np.log10(k.mean()) - 10; k = p[(L > -70) & (L > t)]; return float(-.691 + 10 * np.log10(k.mean()))
def limit(x, ceil=.89, look=.004):
    """Soft look-ahead limiter: rides over peaks instead of clipping them."""
    x = np.atleast_2d(x); pk = np.max(np.abs(x), 0); k = N(look); m = signal.convolve(np.pad(np.maximum.reduceat(pk, np.arange(0, len(pk), 32)), 1), [1]); from scipy.ndimage import maximum_filter1d, uniform_filter1d
    m = maximum_filter1d(pk, 2 * k + 1); g = np.minimum(1, ceil / np.maximum(m, 1e-9)); g = uniform_filter1d(g, 2 * k + 1); 
    return (x * g).astype(np.float32)
def save(path, x, q=.4):
    """OGG Vorbis. q: 0..1 quality."""
    os.makedirs(os.path.dirname(path), exist_ok=True); x = np.asarray(x); x = x.T if x.ndim == 2 else x
    with sf.SoundFile(path, 'w', SR, 1 if x.ndim == 1 else x.shape[1], format='OGG', subtype='VORBIS', compression_level=1 - q) as f:
        for i in range(0, len(x), 16384): f.write(x[i:i + 16384].astype(np.float32))
