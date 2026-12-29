"""Every effect in the game, computed. Run:  python sfx.py [name ...]   Names ending in _1, _2 ... are takes of the same sound. Anything tuned is in D, the key of the music."""
import sys, json, zlib
from multiprocessing import Pool
from synth import *
OUT = os.path.join(os.path.dirname(HERE), "game/Assets/Resources/Sfx"); ALL = {}
def fx(takes=1, loud=-18.0, loop=False):
    """loud: loudest moment in LUFS. Files are matched to it, and never clip."""
    def w(f): ALL[f.__name__] = (f, takes, loud, loop); return f
    return w
def Z(s): return np.zeros(N(s), np.float32)
def mix(sec, *parts):
    o = Z(sec)
    for x, at, g in parts: add(o, x if x.ndim == 1 else x.mean(0), at, g)
    return o
def dec(n, k): return np.exp(-T(n) * k)
def glide(n, *pts): 
    """Pitch path in Hz through (0..1, Hz), smooth in octaves."""
    t, v = zip(*pts); y = np.interp(np.linspace(0, 1, n), t, np.log2(v)); k = max(3, int(n * .03)) | 1; y = signal.convolve(np.pad(y, k // 2, mode='edge'), np.ones(k) / k, 'valid'); return (2 ** y[:n]).astype(np.float32)
def path(n, *pts): t, v = zip(*pts); return np.interp(np.linspace(0, 1, n), t, v).astype(np.float32)
def whoosh(r, d, f, q=1.2, peak=.4, colour=.6, mode='band'):
    """Air: noise through a filter that moves. f: list of (0..1, Hz)."""
    n = N(d); u = np.linspace(0, 1, n); e = np.where(u < peak, np.sin(u / peak * np.pi / 2) ** 2, np.cos(np.clip((u - peak) / (1 - peak), 0, 1) * np.pi / 2).clip(0) ** 1.6); return svf(pink(n, r, colour), glide(n, *f), q, mode) * e.astype(np.float32)
def click(r, ms, lo, hi, k=400): n = N(ms / 1000 * 4); return bp(noise(n, r), lo, hi, 1) * dec(n, k)
def thump(r, f, d, bend=1.6, k=None): n = N(d); t = T(n); return np.sin(2 * np.pi * np.cumsum(f * (1 + (bend - 1) * np.exp(-t * 40))) / SR).astype(np.float32) * np.exp(-t * (k or 5 / d)) * np.minimum(1, t / .002)
def crackle(r, d, rate, lo=900, hi=9000, k=700):
    o = Z(d)
    for t in r.uniform(0, d, r.poisson(rate * d)): add(o, click(r, r.uniform(1, 5), lo * r.uniform(.7, 1.4), hi * r.uniform(.4, 1), k * r.uniform(.4, 1.6)), t, r.exponential(.4))
    return o
def rustle(r, d, rate=160, lo=1800, hi=9000): o = Z(d); [add(o, bp(noise(N(.03), r), lo * r.uniform(.6, 1.6), hi * r.uniform(.6, 1), 1) * np.hanning(N(.03)).astype(np.float32), t, r.exponential(.35)) for t in r.beta(1.6, 2.2, r.poisson(rate * d)) * d]; return o
def ring(r, d, f0, ratios, amps, t60s, det=.004): q = np.asarray(ratios); return modes(N(d), f0 * q * (1 + r.normal(0, det, len(q))), np.asarray(amps) * r.uniform(.75, 1.2, len(q)), t60s, r)
def wood(r, f, d=.16, v=1): return ring(r, d, f, [1, 1.61, 2.52, 3.9, 5.4], [1, .55, .3, .18, .1], np.array([1, .7, .5, .35, .25]) * d * .8, .02) * v + mix(d, (click(r, 2, 900, 5000), 0, .35 * v))
def metal(r, f, d=.8, v=1): return ring(r, d, f, [1, 1.47, 2.09, 2.56, 3.39, 4.08, 5.38, 6.7, 8.1], [.6, .5, .7, .4, .5, .35, .3, .2, .15], np.array([1, .8, .9, .6, .6, .45, .35, .25, .2]) * d * .8, .015) * v * .5 + mix(d, (click(r, 1.5, 3000, 12000, 900), 0, .3 * v))
def crock(r, f, d=.3, v=1): return ring(r, d, f, [1, 1.33, 2.2, 2.9, 4.1, 5.2], [.8, .7, .6, .5, .3, .2], np.array([1, .8, .6, .45, .3, .2]) * d * .6, .02) * v * .6 + mix(d, (click(r, 2, 2000, 9000, 700), 0, .4 * v))
def sat(x, k=2.0): return np.tanh(x * k) / np.tanh(k)
def debris(r, d, n, big=1.0, stuff=(wood, crock)):
    o = Z(d)
    for t in np.sort(r.beta(1.1, 2.6, n)) * d * .8: s = stuff[r.integers(len(stuff))]; add(o, s(r, np.exp(r.uniform(np.log(180), np.log(1500))) / big, r.uniform(.08, .22) * big ** .4), t, r.uniform(.12, .6) * (1 - .6 * t / d))
    return o
def room(x, kind='barn', wet=.2, tail=.5): x = np.concatenate([x, np.zeros(N(tail), np.float32)]); return fade(reverb(x, kind, wet).mean(0), .0005, .08)
# ---- throats
def voice(r, f0, F, breath=.05, tilt=1.05, rough=0., rrate=70, amp=None, jit=.012, nz=(800, 6000), top=9000):
    """A throat and a mouth. f0: Hz path. F: [(path of Hz, width, loudness path or number)]."""
    n = len(f0); f = f0 * (1 + jit * drift(n, r, 18)); 
    if rough: f = f * (1 + rough * .12 * drift(n, r, rrate))
    src = osc(n, f, 1.0, table(1 / np.arange(1, max(2, int(min(top, SR * .45) / f0.max())) + 1) ** tilt), 0)
    if rough: src *= 1 + rough * (.7 * drift(n, r, rrate) + .4 * np.sin(np.pi * np.cumsum(f) / SR))
    src += bp(noise(n, r), *nz, 1) * breath * (1 + rough); a = 1.0 if amp is None else amp; x = formants(src * a, [p[0] for p in F], [p[1] for p in F], [p[2] * (-1) ** i for i, p in enumerate(F)]); return x
def sylls(n, *pts): return path(n, *pts)

# ================= wings
@fx(4, -21)
def flap_s(r, i): a = whoosh(r, .085, [(0, 900), (.4, 2600 + 300 * i), (1, 1200)], .9, .3); b = whoosh(r, .07, [(0, 1500), (.5, 3200), (1, 1600)], .9, .4); fl = 1 + .7 * np.sign(np.sin(2 * np.pi * 62 * T(len(a)))) ; return mix(.24, (a * fl, 0, 1), (thump(r, 210, .05), .008, .16), (b, .085 + .008 * i, .42), (rustle(r, .12, 90, 3000, 9000), .01, .2))
@fx(4, -19)
def flap_m(r, i): a = whoosh(r, .24, [(0, 260), (.3, 1300 + 90 * i), (1, 300)], .8, .28, 1.0); return mix(.5, (a, 0, 1), (thump(r, 82, .16, 1.5), .035, .50), (whoosh(r, .16, [(0, 500), (.5, 1100), (1, 500)], .8, .5), .23, .3), (rustle(r, .3, 80, 1200, 5000), .03, .22), (click(r, 6, 300, 1600, 90), .055, .35))
@fx(4, -17)
def flap_l(r, i): a = whoosh(r, .62, [(0, 90), (.25, 620 + 60 * i), (.45, 380), (1, 110)], .75, .24, 1.4); fl = np.maximum(0, np.sin(2 * np.pi * np.cumsum(path(N(.4), (0, 34), (1, 15))) / SR)) ** 3 * dec(N(.4), 9); crack = bp(noise(N(.05), r), 700, 5200, 1) * dec(N(.05), 95); return room(mix(1.1, (a, 0, 1), (thump(r, 41, .5, 1.8), .09, .85), (crack, .135, .75), (bp(noise(N(.4), r), 250, 2200, 1) * fl, .15, .6), (whoosh(r, .4, [(0, 160), (.5, 380), (1, 140)], .8, .5, 1.4), .5, .35)), 'valley', .10, .6)
@fx(3, -16)
def bigflap(r, i): return room(mix(1.0, (whoosh(r, .5, [(0, 150), (.22, 2100 + 200 * i), (1, 240)], .8, .2, 1.0), 0, 1), (thump(r, 58, .4, 2.0), .06, .9), (bp(noise(N(.06), r), 500, 4200, 1) * dec(N(.06), 70), .10, .6), (whoosh(r, .8, [(0, 700), (.3, 1900), (1, 500)], 1.6, .2), .1, .3)), 'barn', .10, .4)
@fx(3, -20)
def swoop(r, i): n = N(1.0); wh = osc(n, glide(n, (0, 1150 + 60 * i), (.7, 620), (1, 560)) * (1 + .01 * drift(n, r, 9)), np.sin(np.linspace(0, np.pi, n)) ** 2 * .05, table([1, .1])); return mix(1.1, (whoosh(r, 1.0, [(0, 500), (.55, 2300 + 200 * i), (1, 700)], 1.3, .62, .8), 0, 1), (whoosh(r, .9, [(0, 200), (.6, 700), (1, 250)], .9, .65, 1.2), .05, .7), (wh, 0, 1))
@fx(2, -17)
def gust(r, i): n = N(1.7); return mix(1.7, (whoosh(r, 1.7, [(0, 160), (.2, 1100), (.5, 700 + 100 * i), (1, 180)], .8, .2, 1.2), 0, 1), (whoosh(r, 1.5, [(0, 500), (.3, 2600), (1, 600)], 1.8, .3, .7), .05, .35), (thump(r, 46, .6, 1.8), .05, .6), (rustle(r, 1.3, 120, 1500, 7000), .1, .25))
@fx(2, -21)
def takeoff(r, i): return mix(.55, (flap_m(r, i), 0, .8), (flap_s(r, i), .2, .9), (click(r, 8, 300, 2500, 90), 0, .5), (whoosh(r, .45, [(0, 300), (1, 1500)], .9, .5), .05, .5))
@fx(2, -20)
def land(r, i): return mix(.5, (thump(r, 88, .18, 1.5), .02, 1), (bp(noise(N(.2), r), 200, 1800, 1) * dec(N(.2), 24), .02, .8), (click(r, 5, 1500, 5000), .015, .3), (click(r, 5, 1500, 5000), .06, .25), (whoosh(r, .3, [(0, 900), (1, 250)], .8, .3), 0, .5))
@fx(2, -15)
def land_l(r, i): return room(mix(1.8, (thump(r, 34, .9, 1.9), .02, 1.2), (lp(noise(N(1.0), r), 420) * dec(N(1.0), 6), .02, 1), (debris(r, 1.5, 26, 1.8, (crock, wood)), .08, .35), (whoosh(r, .8, [(0, 500), (1, 90)], .8, .2, 1.4), 0, .7)), 'valley', .14, .8)
@fx(4, -22)
def footfall(r, i): return mix(.2, (thump(r, 130, .07, 1.4), 0, .7), (click(r, 4, 900, 4500, 300), 0, .5), (click(r, 3, 1800, 6000, 400), .018, .3))
@fx(4, -16)
def footfall_l(r, i): return room(mix(1.2, (thump(r, 30 + i, .8, 2.0), 0, 1.2), (lp(noise(N(.7), r), 300 + 40 * i) * dec(N(.7), 9), 0, 1), (debris(r, .9, 12, 1.6, (crock, wood)), .1, .22)), 'valley', .12, .6)

# ================= taking
def thwip(r, i, lift=1.0): n = N(.13); return mix(.2, (whoosh(r, .12, [(0, 700 * lift), (.7, 4200 * lift), (1, 5200 * lift)], 2.2, .75), 0, 1), (click(r, 2, 1500, 8000, 500), .095, .8), (click(r, 2, 1300, 7000, 500), .108 + .003 * i, .6), (thump(r, 230, .05), .10, .35))
@fx(4, -18)
def grab(r, i): return thwip(r, i, .9 + .07 * i)
@fx(3, -17)
def mat_metal(r, i): return mix(.8, (metal(r, 1240 + 190 * i, .7), 0, 1), (metal(r, 1900 - 120 * i, .35), .03, .35))
@fx(3, -18)
def mat_wood(r, i): return mix(.3, (wood(r, 300 + 60 * i, .2), 0, 1), (wood(r, 480 + 40 * i, .12), .028, .5), (thump(r, 120, .08), 0, .5))
@fx(3, -20)
def mat_cloth(r, i): return mix(.3, (bp(noise(N(.14), r), 300, 2400, 1) * dec(N(.14), 30), 0, 1), (rustle(r, .24, 140, 1200, 5000), 0, .6), (thump(r, 105, .09), 0, .6))
@fx(3, -18)
def mat_crock(r, i): return mix(.4, (crock(r, 1500 + 240 * i, .32), 0, 1), (crock(r, 2300 - 160 * i, .2), .045, .45))
@fx(3, -19)
def mat_food(r, i): n = N(.16); sq = formants(noise(n, r) * dec(n, 22), [glide(n, (0, 420), (1, 900 + 150 * i)), glide(n, (0, 1300), (1, 2300))], [160, 300], [1, .5]); return mix(.3, (norm(sq, .8), 0, .8), (thump(r, 150, .08, 1.5), 0, .8), (crackle(r, .1, 160, 700, 4000, 500), .01, .5))
@fx(3, -16)
def mat_stone(r, i): return room(mix(.8, (ring(r, .4, 210 + 30 * i, [1, 1.7, 2.6, 3.7, 5.9], [1, .8, .7, .4, .2], [.16, .12, .09, .07, .04], .03), 0, 1), (bp(noise(N(.3), r), 160, 2600, 1) * dec(N(.3), 18), 0, .9), (thump(r, 60, .3, 1.6), 0, .9), (debris(r, .7, 12, 1.3, (crock,)), .05, .35)), 'barn', .12, .3)
@fx(3, -19)
def mat_straw(r, i): return mix(.4, (rustle(r, .36, 360, 1800, 9500), 0, 1), (bp(noise(N(.2), r), 700, 5000, 1) * dec(N(.2), 20), 0, .5), (thump(r, 90, .1), 0, .5))
@fx(3, -15)
def grabbig(r, i): 
    n = N(.9); cr = formants(osc(n, glide(n, (0, 34), (.5, 62 + 8 * i), (1, 40)) * (1 + .1 * drift(n, r, 30)), .5, table(1 / np.arange(1, 90) ** .6)), [path(n, (0, 380), (.6, 760), (1, 500)), path(n, (0, 1300), (1, 1900))], [70, 120], [1, .6]) * np.sin(np.linspace(0, np.pi, n)) ** 1.5
    return room(mix(1.6, (thump(r, 44, .6, 1.8), 0, 1.1), (lp(noise(N(.8), r), 700) * dec(N(.8), 7), 0, .8), (norm(cr, .5), .04, .6), (debris(r, 1.3, 22, 1.5), .12, .4), (thwip(r, i, .5), 0, .7), (whoosh(r, .7, [(0, 160), (.4, 600), (1, 150)], .8, .35, 1.3), .1, .6)), 'barn', .15, .5)
@fx(2, -23)
def miss(r, i): return mix(.3, (whoosh(r, .22, [(0, 600), (.5, 2600 - 300 * i), (1, 900)], 1.4, .5), 0, 1), (click(r, 2, 1800, 7000, 600), .13, .5), (click(r, 2, 1500, 6000, 600), .148, .4))
@fx(3, -18)
def tooheavy(r, i): n = N(.42); g = voice(r, glide(n, (0, 260), (.35, 330 + 20 * i), (1, 190)), [(path(n, (0, 420), (1, 330)), 90, 1), (path(n, (0, 1300), (1, 900)), 140, .45), (2600, 250, .15)], .10, 1.1, .5, amp=env(n, [(0, 0), (.04, 1), (.25, .8), (.42, 0)])); k = N(.5); cr = formants(osc(k, glide(k, (0, 55), (.7, 95), (1, 70)) * (1 + .08 * drift(k, r, 25)), .5, table(1 / np.arange(1, 80) ** .5)), [path(k, (0, 700), (1, 1100)), 2100], [60, 120], [1, .5]) * np.sin(np.linspace(0, np.pi, k)) ** 2; return mix(.75, (thwip(r, i, .7), 0, .5), (norm(cr, .6), .06, .5), (norm(g, .8), .12, .8), (thump(r, 80, .12), .52, .8))
@fx(2, -20)
def lob(r, i): return mix(.7, (whoosh(r, .55, [(0, 240), (.3, 900), (1, 2600 + 300 * i)], 1.4, .35), 0, 1), (thump(r, 120, .1, 1.5), 0, .5), (string(50 + i * 2, .2, .7, r, .3), .01, .5))
@fx(2, -18)
def catch(r, i): return mix(.35, (thwip(r, i, 1.1), 0, .7), (bp(noise(N(.06), r), 500, 3500, 1) * dec(N(.06), 70), .10, .9), (thump(r, 170, .09, 1.5), .10, .8), (harp(74 + 4 * i, .2, .6, r), .10, .6))
@fx(2, -17)
def swallow(r, i): n = N(.34); g = voice(r, glide(n, (0, 170), (.3, 240), (.55, 130), (1, 90)), [(glide(n, (0, 500), (.35, 260), (.6, 700), (1, 240)), 60, 1), (glide(n, (0, 1000), (.4, 600), (.6, 1500), (1, 700)), 90, .6)], .06, 1.2, .1, amp=env(n, [(0, 0), (.03, 1), (.13, .7), (.15, .1), (.18, 1), (.34, 0)])); b = N(.09); bub = osc(b, glide(b, (0, 240), (1, 620 + 80 * i)), dec(b, 26), table([1, .1])); return mix(.7, (norm(g, .8), 0, 1), (bub, .17, .6), (bub[::1], .30, .3), (thump(r, 70, .2, 1.4), .34, .7))

# ================= the hoard. Tuned to D5 so that Sound can walk them up the scale.
@fx(3, -18)
def clink_metal(r, i): return room(mix(1.0, (modes(N(.95), hz(74) * np.array([1, 2.0, 2.76 + .03 * i, 4.02, 5.4, 8.1]), np.array([.7, .35, .4, .25, .2, .1]), [.8, .6, .45, .3, .2, .1], r), 0, 1), (metal(r, 2900 + 300 * i, .22), .012, .28), (metal(r, 4100 - 200 * i, .12), .05 + .01 * i, .14)), 'den', .16, .5)
@fx(3, -18)
def clink_wood(r, i): return room(mix(.6, (modes(N(.5), hz(74) * np.array([1, 3.94, 9.2]), np.array([1, .25, .08]), [.35, .10, .04], r), 0, 1), (wood(r, 420 + 50 * i, .1), 0, .35)), 'den', .16, .4)
@fx(3, -18)
def clink_soft(r, i): return room(mix(1.0, (harp(74, .5, .7, r), 0, 1.2), (mat_cloth(r, i), 0, .35)), 'den', .18, .4)
@fx(3, -18)
def clink_crock(r, i): return room(mix(.7, (modes(N(.6), hz(74) * np.array([1, 2.32, 4.25, 6.6]), np.array([.8, .5, .3, .15]), [.42, .25, .12, .06], r), 0, 1), (crock(r, 2100 + 260 * i, .16), .004, .4)), 'den', .16, .4)
@fx(1, -17)
def deliver(r, i): return room(mix(1.5, *[(harp(m, .6, .5 + .05 * k, r), .055 * k, .9) for k, m in enumerate((62, 66, 69, 74, 78))], (glock(86, 1, .4, r), .27, .5), (thump(r, 73, .22, 1.3), 0, .5), (crackle(r, .8, 34, 3000, 12000, 700), .1, .3), *[(metal(r, r.uniform(2400, 5200), .2), .2 + t, .10) for t in r.uniform(0, .7, 9)]), 'den', .22, .6)
@fx(4, -23)
def coin(r, i): return mix(.5, (ring(r, .45, 3100 + 260 * i, [1, 1.52, 2.4, 3.1], [1, .8, .5, .2], [.32, .24, .14, .06], .01), 0, .8), (ring(r, .3, 3900 + 210 * i, [1, 1.52, 2.4], [1, .8, .5], [.2, .16, .1], .01), .055, .5))
@fx(4, -19)
def dig(r, i): return mix(.5, (rustle(r, .3, 120, 900, 5000), 0, .7), (bp(noise(N(.25), r), 300, 2600, 1) * np.sin(np.linspace(0, np.pi, N(.25))) ** 2, 0, .6), *[(metal(r, r.uniform(1500, 4600), .25), t, r.uniform(.1, .3)) for t in r.uniform(.02, .3, 9)], *[(crock(r, r.uniform(1300, 2600), .12), t, .2) for t in r.uniform(.02, .3, 3)])
@fx(1, -17)
def find(r, i): return room(mix(1.8, *[(musicbox(m, 1, .7, r), t, 1) for t, m in ((0, 81), (.11, 86), (.22, 90), (.38, 93))], (triangle(60, 1, .5, r), .38, .5), (dig(r, 0), 0, .3)), 'den', .28, .7)
@fx(1, -15)
def levelgrow(r, i):
    o = np.zeros((2, N(3.4)), np.float32); add(o, violins(62, 1.5, .5, r), 0, .6); [add(o, choir(m, 1.7, .8, r, attack=.5), .1, .8) for m in (62, 66, 69, 74)]; add(o, horns(50, 1.6, .7, r), .3, .7); add(o, horns(57, 1.5, .8, r), .5, .7); n = N(1.1); add(o, pan(whoosh(r, 1.2, [(0, 200), (1, 2600)], 1.1, .85), 0), 0, .5)
    for k, m in enumerate((74, 78, 81, 86, 90, 93, 98)): add(o, pan(glock(m, 1, .5, r), .1 * k - .3), .62 + .06 * k, .5)
    add(o, pan(timpani(38, 1, .8, r), 0), 1.0, 1); add(o, pan(cymbal(60, 1, .5, r), .2), 1.0, .5); return room(o.mean(0) * 1.2, 'hall', .3, .8)

# ================= water, fire, weather, wreckage
@fx(4, -22)
def skim(r, i): n = N(.42); return mix(.5, (whoosh(r, .4, [(0, 1400), (.3, 4200), (1, 2200)], .7, .25, .3), 0, 1), (crackle(r, .4, 90, 1500, 8000, 260), 0, .4), *[(osc(N(.04), glide(N(.04), (0, r.uniform(500, 900)), (1, r.uniform(1100, 2000))), dec(N(.04), 70), table([1])), t, .16) for t in r.uniform(0, .35, 7)])
def drops(r, d, n, lo=400, hi=1800): o = Z(d); [add(o, osc(N(.05), glide(N(.05), (0, f), (1, f * r.uniform(1.4, 2.2))), dec(N(.05), 60), table([1, .05])), t, r.uniform(.1, .5)) for t, f in zip(r.beta(1.2, 2.2, n) * (d - .06), np.exp(r.uniform(np.log(lo), np.log(hi), n)))]; return o
@fx(2, -18)
def splash(r, i): return mix(.9, (whoosh(r, .5, [(0, 700), (.15, 2600), (1, 1200)], .7, .12, .6), 0, 1), (thump(r, 130, .14, .6), 0, .7), (drops(r, .85, 26), .05, .5))
@fx(2, -14)
def splash_l(r, i): return room(mix(2.2, (whoosh(r, 1.6, [(0, 160), (.12, 1500), (1, 500)], .7, .12, 1.0), 0, 1.2), (thump(r, 42, .7, 1.7), 0, 1), (whoosh(r, 1.6, [(0, 1500), (.4, 3800), (1, 1800)], .7, .4, .4), .25, .5), (drops(r, 2, 60, 250, 1300), .2, .4)), 'valley', .12, .5)
def flame(r, d, k=1.0): n = N(d); x = lp(pink(n, r, 1.6), 900 * k) * (1 + .5 * drift(n, r, 14)); y = bp(noise(n, r), 900, 5200, 1) * (.35 + .3 * np.abs(drift(n, r, 26))); return x * .55 + y * .30 + crackle(r, d, 26, 700, 6000, 500) * .7
@fx(1, -19, True)
def fire(r, i): return flame(r, 5)
@fx(1, -27, True)
def hearth(r, i): n = N(9); return lp(pink(n, r, 1.8), 420) * (1 + .4 * drift(n, r, 6)) * .30 + crackle(r, 9, 9, 800, 6000, 420) * 1.0 + crackle(r, 9, .8, 300, 2500, 120) * .9
@fx(2, -17)
def ignite(r, i): return mix(1.0, (whoosh(r, .7, [(0, 130), (.2, 900), (1, 260)], .7, .2, 1.3), 0, 1.2), (thump(r, 62, .3, 1.8), .02, .8), (flame(r, .9) * dec(N(.9), 4), .05, .8))
@fx(1, -16)
def brazier(r, i): return room(mix(2.2, (ignite(r, 0), 0, .7), (flame(r, 1.8) * np.sin(np.linspace(0, np.pi, N(1.8))), .2, .22), *[(harp(m, 1.5, .8, r), .16 + .07 * k, 2.4) for k, m in enumerate((50, 57, 62, 66))], (glock(86, 1, .35, r), .42, .35)), 'barn', .2, .6)
@fx(2, -20)
def cook(r, i): n = N(.7); return mix(.9, (hp(noise(n, r), 2600, 1) * env(n, [(0, 0), (.03, 1), (.25, .5), (.7, 0)]) * (1 + .4 * drift(n, r, 40)), 0, .6), (crackle(r, .7, 70, 900, 7000, 500), .02, .8), (thump(r, 180 + 30 * i, .06, 1.6), .06, .5), (kalimba(86 + 2 * i, 1, .5, r), .1, .4))
@fx(1, -20)
def fizzle(r, i): return mix(.7, (hp(noise(N(.6), r), 1800, 1) * dec(N(.6), 6), 0, 1), (crackle(r, .6, 30), 0, .4))
@fx(3, -15)
def bash(r, i):
    return room(mix(1.9, (thump(r, 48, .5, 2), 0, 1.1), (bp(noise(N(.7), r), 180, 3800, 1) * dec(N(.7), 9), 0, .9), (wood(r, 170 + 30 * i, .4), 0, .9), (wood(r, 260 - 20 * i, .3), .03, .8), (debris(r, 1.7, 46, 1.2), .03, .6), (crackle(r, .5, 90, 600, 5000, 200), 0, .7)), 'barn', .18, .5)
@fx(3, -20)
def leaves(r, i): return mix(.7, (rustle(r, .6, 420, 1500, 9000), 0, 1), (whoosh(r, .5, [(0, 1200), (.4, 3600 + 300 * i), (1, 1500)], .7, .4, .3), 0, .5), (click(r, 5, 700, 3000, 200), .1, .5), (click(r, 5, 900, 3500, 200), .2, .35))
@fx(2, -23)
def dust(r, i): return mix(.6, (bp(noise(N(.5), r), 250, 1900, 1) * env(N(.5), [(0, 0), (.03, 1), (.12, .5), (.5, 0)]), 0, 1), (crackle(r, .5, 40, 1200, 5000, 300), .05, .25))
@fx(3, -18)
def bonk(r, i): return mix(.5, (ring(r, .35, 330 + 45 * i, [1, 2.4, 3.9, 5.1], [1, .5, .3, .2], [.18, .1, .07, .04], .02), 0, 1), (metal(r, 760 + 90 * i, .4), 0, .5), (thump(r, 140, .08), 0, .6))
@fx(2, -17)
def tumble(r, i):
    n = N(.8); bo = osc(n, glide(n, (0, 520), (.5, 330), (1, 180)) * (1 + .05 * np.sin(2 * np.pi * 15 * T(n))), env(n, [(0, 0), (.03, .35), (.8, 0)]), table([1, .3, .15])); g = N(.25); y = voice(r, glide(g, (0, 480), (.3, 640), (1, 380)), [(path(g, (0, 700), (1, 480)), 100, 1), (1700, 160, .5), (2900, 200, .2)], .08, 1.1, .5, amp=env(g, [(0, 0), (.02, 1), (.18, .7), (.25, 0)])); return mix(1.1, (bo, .05, .30), (norm(y, .7), 0, .8), *[(thump(r, 110 - 10 * k, .1, 1.5), .05 + .15 * k + .02 * k * k, .8) for k in range(5)], *[(rustle(r, .12, 200, 700, 4000), .04 + .15 * k, .5) for k in range(5)])
@fx(2, -20)
def ring_(r, i): return room(bell(74 - 12 * i, 1, .7, r, 1.8), 'valley', .15, .6)

# ================= the dragon's own voice
def dragon(r, d, f, F, rough, sub=0., k=2.0, br=.25, amp=None): 
    n = N(d); f0 = glide(n, *f); a = np.sin(np.linspace(0, 1, n) ** .55 * np.pi) ** .8 if amp is None else env(n, amp); x = voice(r, f0, [(path(n, *p), w, g) for p, w, g in F], br, .8, rough, 48, a, .03, (300, 5000)); x = norm(x, 1); x = sat(x, k)
    if sub: x = x + sub * lp(osc(n, f0 * .5 * (1 + .05 * drift(n, r, 9)), a, table([1, .5, .3])), 160)
    return x
@fx(3, -17)
def cough(r, i): n = .12; h = dragon(r, .13, [(0, 420), (.4, 760 + 60 * i), (1, 900)], [([(0, 520), (1, 900)], 90, 1), ([(0, 1600), (1, 2300)], 150, .6), ([(0, 3000), (1, 3300)], 200, .25)], .25, k=1.3, amp=[(0, 0), (.01, 1), (.09, .9), (.105, 0), (.13, 0)]); return mix(.6, (click(r, 5, 300, 2000, 120), 0, .5), (h, .012, .9), (whoosh(r, .3, [(0, 2400), (.3, 1300), (1, 500)], .9, .15), .15, .35), (crackle(r, .2, 40), .17, .3))
@fx(2, -16)
def roar_s(r, i): return mix(.9, (dragon(r, .7, [(0, 300), (.25, 470 + 40 * i), (.7, 380), (1, 220)], [([(0, 450), (.3, 850), (1, 500)], 110, 1), ([(0, 1400), (.3, 1800), (1, 1100)], 170, .7), ([(0, 2800), (1, 2600)], 260, .4)], .8, k=2.4), 0, 1), (whoosh(r, .6, [(0, 900), (1, 500)], .8, .3), .05, .3))
@fx(2, -14)
def roar_m(r, i): return room(mix(1.7, (dragon(r, 1.5, [(0, 95), (.22, 175 + 14 * i), (.6, 150), (1, 70)], [([(0, 330), (.25, 720), (.7, 600), (1, 330)], 110, 1), ([(0, 900), (.25, 1350), (1, 800)], 170, .75), ([(0, 2300), (1, 2100)], 260, .4), ([(0, 3400), (1, 3200)], 300, .2)], 1.0, .5, 3.0, .4), 0, 1), (whoosh(r, 1.3, [(0, 500), (.3, 1500), (1, 300)], .7, .3), .05, .3)), 'valley', .15, .8)
@fx(2, -12)
def roar_l(r, i): return room(mix(3.2, (dragon(r, 2.8, [(0, 44), (.2, 88 + 6 * i), (.55, 78), (1, 34)], [([(0, 240), (.2, 560), (.6, 480), (1, 240)], 100, 1), ([(0, 700), (.2, 1080), (1, 620)], 150, .8), ([(0, 1900), (1, 1700)], 240, .45), ([(0, 3000), (1, 2700)], 300, .22)], 1.1, .9, 3.4, .5), 0, 1), (dragon(r, 2.6, [(0, 70), (.25, 131), (.6, 118), (1, 52)], [([(0, 300), (.3, 700), (1, 300)], 120, 1), ([(0, 900), (1, 800)], 180, .6)], 1.2, 0, 3.0, .5), .06, .4), (thump(r, 30, 1.2, 1.7), .1, .8), (debris(r, 2.4, 20, 2.0, (crock,)), .6, .12)), 'valley', .28, 1.6)

# ================= beasts
@fx(5, -19)
def meow(r, i):
    d = (.62, .85, .34, .7, 1.05)[i]; n = N(d); b = (560, 500, 640, 430, 520)[i]; f0 = glide(n, *[[(0, b), (.3, b * 1.45), (.7, b * 1.3), (1, b * .8)], [(0, b * .9), (.2, b * 1.3), (.55, b * 1.5), (1, b * .72)], [(0, b * .9), (.5, b * 1.2), (1, b * 1.6)], [(0, b), (.25, b * 1.7), (.6, b * 1.9), (1, b)], [(0, b * .9), (.15, b * 1.5), (.75, b * 1.35), (1, b * .6)]][i]) * (1 + .012 * np.sin(2 * np.pi * 6.5 * T(n)))
    x = voice(r, f0, [(path(n, (0, 320), (.12, 420), (.4, 950), (.75, 820), (1, 420)), 130, 1), (path(n, (0, 1300), (.12, 2300), (.4, 1750), (.75, 1250), (1, 850)), 180, .9), (path(n, (0, 3000), (.5, 3300), (1, 2700)), 260, .45), (4600, 400, .2)], .03, .75, .25 if i != 3 else .8, 60, env(n, [(0, 0), (.04, .35), (d * .25, .9), (d * .6, 1), (d, 0)]), .008, top=12000); return norm(x)
@fx(1, -21)
def purr(r, i):
    d = 3.2; o = Z(d); t = 0
    while t < d - .05: inn = (t % 1.6) < .75; add(o, bp(noise(N(.03), r), 90, 620 if inn else 420, 1) * dec(N(.03), 110), t, (1 if inn else .7) * r.uniform(.8, 1.2) * min(1, min(abs((t % 1.6) - .78), t % 1.6 + .02) * 9)); t += 1 / ((27 if inn else 23) * r.uniform(.97, 1.03))
    return fade(o, .05, .3)
@fx(3, -18)
def bark(r, i):
    def w(k): n = N(.17); return norm(voice(r, glide(n, (0, 210 * k), (.25, 430 * k), (1, 170 * k)), [(path(n, (0, 420), (.3, 850), (1, 450)), 130, 1), (path(n, (0, 1100), (.3, 1650), (1, 1000)), 200, .8), (2800, 300, .3)], .35, .8, .7, 80, env(n, [(0, 0), (.008, 1), (.07, .8), (.17, 0)])))
    return mix(.7, (w(1 + .1 * i), 0, 1), *([(w(.94 + .1 * i), .23, .85)] if i else []))
@fx(4, -20)
def cluck(r, i):
    def b(f, d, g, up=1.25): n = N(d); return norm(voice(r, glide(n, (0, f), (.35, f * up), (1, f * .8)), [(path(n, (0, 700), (.4, 1050), (1, 700)), 130, 1), (path(n, (0, 1700), (1, 2100)), 220, .7), (3500, 300, .3)], .1, .7, .4, 90, env(n, [(0, 0), (.008, 1), (d * .5, .7), (d, 0)]))) * g
    s = [[(0, 420, .07, .6), (.15, 440, .07, .6), (.28, 430, .07, .7)], [(0, 430, .06, .5), (.13, 440, .06, .6), (.25, 450, .06, .7), (.37, 520, .34, 1)], [(0, 480, .09, .8), (.2, 430, .06, .5)], [(0, 560, .3, 1), (.36, 430, .06, .5), (.47, 430, .06, .4)]][i]; return mix(.9, *[(b(f, d, g, 1.7 if d > .2 else 1.25), t, 1) for t, f, d, g in s])
@fx(3, -17)
def moo(r, i): d = (1.5, 1.9, 1.1)[i]; n = N(d); b = (118, 100, 135)[i]; return room(norm(voice(r, glide(n, (0, b * .85), (.2, b), (.55, b * 1.28), (.85, b * 1.18), (1, b * .8)), [(path(n, (0, 230), (.25, 280), (.5, 520), (.85, 430), (1, 280)), 80, 1), (path(n, (0, 650), (.3, 720), (.5, 1050), (1, 740)), 110, .55), (2300, 260, .13), (3200, 300, .05)], .05, .95, .35, 40, env(n, [(0, 0), (.12, .5), (d * .4, 1), (d * .8, .85), (d, 0)]))), 'valley', .08, .3)
@fx(3, -18)
def baa(r, i): d = (.85, .62, 1.1)[i]; n = N(d); b = (300, 420, 240)[i]; w = 2 * np.pi * np.cumsum(path(n, (0, 7.5), (1, 9.5))) / SR; return norm(voice(r, glide(n, (0, b * .9), (.15, b * 1.12), (.8, b), (1, b * .85)) * (1 + .035 * np.sin(w)), [(path(n, (0, 300), (.12, 780), (1, 690)), 120, 1), (path(n, (0, 1100), (.12, 1650), (1, 1550)), 170, .8), (2700, 240, .4), (3700, 300, .2)], .06, .75, .5, 60, env(n, [(0, 0), (.05, .5), (.12, 1), (d * .8, .8), (d, 0)]) * (.62 + .38 * np.sin(w))))
@fx(3, -18)
def oink(r, i):
    def g(f, d, a): n = N(d); return norm(voice(r, glide(n, (0, f), (.4, f * 1.35), (1, f * .85)), [(path(n, (0, 420), (.5, 640), (1, 380)), 120, 1), (path(n, (0, 1200), (.5, 1500), (1, 1050)), 170, .7), (2500, 300, .3)], .6, .6, 1.0, 55, env(n, [(0, 0), (.015, 1), (d * .6, .8), (d, 0)]), .05)) * a
    n = N(.45); sq = norm(voice(r, glide(n, (0, 620), (.3, 1150), (.7, 1000), (1, 700)) * (1 + .03 * drift(n, r, 25)), [(1100, 200, 1), (2400, 300, .8), (3900, 400, .4)], .12, .6, .8, 90, env(n, [(0, 0), (.03, 1), (.35, .8), (.45, 0)]), top=12000)); return mix(.8, (g(92, .16, .8), 0, 1), (g(105, .22, 1), .21, 1)) if i == 0 else mix(.6, (g(80, .26, 1), 0, 1)) if i == 1 else mix(.8, (g(100, .12, .7), 0, 1), (sq, .15, .8))
@fx(3, -17)
def honk(r, i):
    def h(b, d): n = N(d); return norm(voice(r, glide(n, (0, b * .72), (.16, b * .78), (.2, b * 1.25), (.8, b * 1.18), (1, b * .8)), [(path(n, (0, 700), (.25, 980), (1, 800)), 140, 1), (path(n, (0, 1700), (.25, 2150), (1, 1800)), 200, .8), (3300, 300, .45)], .06, .45, .45, 80, env(n, [(0, 0), (.012, .8), (d * .3, 1), (d * .8, .8), (d, 0)]), top=12000))
    return mix(.95, *[(h(b, d), t, g) for t, b, d, g in ([(0, 330, .30, 1)], [(0, 300, .18, .8), (.24, 350, .30, 1)], [(0, 370, .14, .9), (.2, 350, .14, .9), (.4, 330, .28, 1)])[i]])
@fx(3, -20)
def caw(r, i):
    def c(b, d): n = N(d); return norm(voice(r, glide(n, (0, b), (.25, b * 1.5), (1, b * .75)), [(path(n, (0, 1300), (.4, 1900), (1, 1300)), 220, 1), (path(n, (0, 2900), (1, 3300)), 320, .8), (4700, 500, .4)], .4, .5, .8, 110, env(n, [(0, 0), (.006, 1), (d * .5, .7), (d, 0)]), top=13000))
    return mix(.6, (click(r, 3, 2500, 9000, 400), 0, .5), (c(760 + 90 * i, .15), .004, 1), *([(c(700 + 60 * i, .13), .21, .8)] if i else []))

# ================= people. No words, only throats.
V_ = dict(a=(730, 1200, 2600), e=(520, 1850, 2550), i=(300, 2250, 3000), o=(480, 850, 2500), u=(330, 800, 2350), m=(260, 1000, 2200))
def say(r, f, d, vow, high=1.0, br=.05, rough=.12, amp=None, tilt=1.05): 
    n = N(d); u = np.linspace(0, 1, len(vow)); tr = [[(a, V_[c][k] * high) for a, c in zip(u, vow)] for k in range(3)]; return norm(voice(r, glide(n, *f), [(path(n, *tr[0]), 90 * high, 1), (path(n, *tr[1]), 120 * high, .6), (path(n, *tr[2]), 180, .25), (3600 * high, 260, .12)], br, tilt, rough, 60, amp if amp is not None else env(n, [(0, 0), (.03, 1), (d * .75, .8), (d, 0)])))
@fx(6, -21)
def murmur(r, i):
    b = (118, 205, 140, 240, 100, 180)[i]; hi = 1.17 if b > 170 else 1.0; o = Z(1.5); t = 0; k = int(r.integers(3, 7))
    for q in range(k): d = r.uniform(.09, .24) * (1.5 if q == k - 1 else 1); up = 1 + .25 * r.uniform(-1, 1) + (.3 if i % 2 and q == k - 1 else -.12 * q / k); vw = r.choice(list('aeiou'), 2); add(o, say(r, [(0, b * up), (1, b * up * r.uniform(.85, 1.2))], d, list('m' if r.random() < .4 else '') + list(vw), hi, .06), t, r.uniform(.6, 1)); t += d + r.uniform(-.01, .06)
    return fade(o[:N(min(1.5, t + .1))], .002, .05)
@fx(4, -20)
def gasp(r, i): d = .42; n = N(d); hi = (1.15, 1.0, 1.2, 1.0)[i]; nz = formants(noise(n, r) * env(n, [(0, 0), (.16, 1), (.24, .25), (.42, 0)]), [path(n, (0, 600), (1, 900)) * hi, path(n, (0, 1500), (1, 1900)) * hi, 3100], [160, 220, 300], [1, .8, .6]); oh = say(r, [(0, (420, 230, 480, 200)[i]), (.3, (520, 290, 600, 250)[i]), (1, (380, 200, 430, 180)[i])], .36, 'oo' if i % 2 else 'ao', hi); return mix(.75, (norm(nz, .6), 0, .8), (oh, .2, .8))
@fx(6, -18)
def scream(r, i):
    if i == 0: x = say(r, [(0, 420), (.15, 820), (.7, 760), (1, 430)], .9, 'aaaa', 1.18, .06, .4)
    elif i == 1: n = N(1.1); x = say(r, [(0, 260), (.1, 430), (.8, 380), (1, 180)], 1.1, 'oaao', 1.0, .06, .5); x *= 1 + .35 * np.sin(2 * np.pi * 7 * T(n))
    elif i == 2: x = say(r, [(0, 900), (.4, 1250), (1, 1100)], .22, 'ii', 1.25, .05, .1)
    elif i == 3: x = mix(1.1, *[(say(r, [(0, 330), (.3, 560 - 50 * k), (1, 300)], .2, 'ua', 1.1), .22 * k, 1 - .1 * k) for k in range(5)])
    elif i == 4: x = say(r, [(0, 300), (.2, 700), (1, 130)], 1.3, 'aaou', 1.05, .06, .3)
    else: x = mix(.9, (say(r, [(0, 500), (.5, 640), (1, 600)], .25, 'uo', 1.15), 0, .8), (say(r, [(0, 640), (.2, 960), (1, 520)], .5, 'aae', 1.18, .06, .3), .28, 1))
    return room(x, 'valley', .07, .3)
def crowd(r, d, k, vow, lo=130, hi=520, start=.5): o = Z(d); [add(o, say(r, [(0, f), (.25, f * r.uniform(1.1, 1.5)), (1, f * r.uniform(.7, 1))], dd, vow[int(r.integers(len(vow)))], 1.18 if f > 220 else 1.0, .08, .3), t, r.uniform(.3, 1)) for f, t, dd in [(np.exp(r.uniform(np.log(lo), np.log(hi))), r.beta(1, 2.5) * d * start, r.uniform(.45, .5) * d) for _ in range(k)]]; return o
def claps(r, d, k): o = Z(d); [add(o, bp(noise(N(.03), r), r.uniform(700, 1200), r.uniform(2200, 4200), 1) * dec(N(.03), 150), t, r.uniform(.2, .8)) for t in r.uniform(0, d - .05, k)]; return o
@fx(3, -17)
def cheer(r, i): return room(mix(2.4, (crowd(r, 2.0, 22, ['eea', 'aaa', 'uaa', 'ee', 'oo']), 0, .4), (claps(r, 2.3, 110) * env(N(2.3), [(0, .3), (.5, 1), (1.6, .8), (2.3, 0)]), .1, .55), (say(r, [(0, 500), (.5, 900 + 100 * i), (1, 800)], .35, 'ui', 1.2), .5 + .2 * i, .3)), 'barn', .16, .5)
@fx(2, -21)
def bow(r, i): return mix(1.1, (crowd(r, .9, 9, ['oo', 'oa', 'mo'], 110, 260, .3), 0, .4), (rustle(r, .7, 150, 700, 3800), .15, .6), (thump(r, 90, .1), .5, .3), (thump(r, 100, .1), .58, .25))
@fx(3, -19)
def arrow(r, i): n = N(.3); return mix(.55, (string(45 + 2 * i, .08, .9, r, .16), 0, .7), (whoosh(r, .30, [(0, 1600), (.5, 3800), (1, 1500)], 3, .45), .03, 1), (osc(n, glide(n, (0, 2100 + 150 * i), (1, 1200)), np.sin(np.linspace(0, np.pi, n)) ** 2 * .06, table([1, .3])), .04, 1), (click(r, 3, 900, 5000, 300), .36, .5 if i else 0))
@fx(3, -18)
def broom(r, i): return mix(.5, (whoosh(r, .2, [(0, 500), (.7, 2200), (1, 1500)], .9, .7), 0, .8), (rustle(r, .16, 420, 2200, 9000), .17, 1), (bp(noise(N(.08), r), 500, 4000, 1) * dec(N(.08), 50), .18, 1), (wood(r, 240 + 30 * i, .12), .18, .6), (thump(r, 120, .08), .18, .6))
@fx(2, -19)
def boo(r, i): return crowd(r, 1.1, 6, ['uu', 'ou'], 110, 240, .2)

# ================= wood and paper
@fx(3, -29)
def hover(r, i): return mix(.09, (wood(r, 940 + 70 * i, .06), 0, .8), (click(r, 1, 2000, 7000, 800), 0, .2))
@fx(3, -25)
def tick(r, i): return mix(.12, (wood(r, 620 + 50 * i, .09), 0, 1))
def paper(r, d, up): n = N(d); return svf(noise(n, r), glide(n, (0, 1500 if up else 4200), (1, 4600 if up else 1300)), .8, 'band') * np.abs(drift(n, r, 34)) * np.sin(np.linspace(0, np.pi, n)) ** 1.2
@fx(1, -22)
def open(r, i): return mix(.42, (paper(r, .3, 1), 0, 1.6), (wood(r, 520, .1), .02, .5), (thump(r, 160, .05), .25, .3))
@fx(1, -22)
def close(r, i): return mix(.38, (paper(r, .2, 0), 0, 1.4), (wood(r, 330, .12), .16, .8), (bp(noise(N(.08), r), 200, 1600, 1) * dec(N(.08), 55), .16, .8))
@fx(2, -18)
def buy(r, i): return room(mix(1.2, (wood(r, 240, .16), 0, .8), (thump(r, 95, .14, 1.5), 0, .9), (paper(r, .1, 0), 0, .5), *[(kalimba(m, 1, .75, r), .05 + .065 * k, .8) for k, m in enumerate(((74, 78, 81, 86), (69, 74, 78, 81))[i])], (coin(r, i), .1, .3)), 'den', .2, .5)
@fx(1, -20)
def refund(r, i): return room(mix(.9, *[(kalimba(m, 1, .6, r), .06 * k, .8) for k, m in enumerate((81, 78, 74, 69))], (coin(r, 1), .04, .35), (coin(r, 3), .14, .3), (paper(r, .2, 1), 0, .5)), 'den', .2, .4)
@fx(1, -22)
def nope(r, i): return mix(.34, (wood(r, 210, .12), 0, 1), (wood(r, 176, .14), .11, 1), (thump(r, 85, .08), .11, .4))

# ================= big moments
def tut(o, f, t, m, d, v, r, g): add(o, pan(f(m, d, v, r), 0), t, g)
@fx(1, -15)
def act(r, i):
    o = np.zeros((2, N(5.2)), np.float32); q = lambda f, t, m, d, v, g=1: tut(o, f, t, m, d, v, r, g)
    q(timpani, 0, 38, 1, .9, 1.1); q(bell, 0, 50, 4, .7, .8)
    for m in (50, 57, 62, 66): q(horns, 0, m, .9, .7, .6)
    for t, m, d in ((0, 74, .34), (.36, 74, .24), (.62, 76, .12), (.76, 78, .4), (1.18, 81, 2.4)): q(horns, t, m - 12, d, .85, .9); q(violins, t, m, d, .8, .8)
    for m in (50, 57, 61, 64, 69): q(horns if m < 60 else violins, 1.18, m, 2.2, .7, .5)
    q(tuba, 1.18, 45, 2.2, .8, .7); q(timpani, 1.18, 45, 1, .9, 1); [q(timpani, 2.4 + .1 * k, 45, 1, .25 + .04 * k, .8) for k in range(9)]; q(cymbal, 1.18, 60, 1, .5, .6); return room(o.mean(0), 'hall', .32, 1.2)
@fx(3, -18)
def skinrip(r, i): n = N(.7); a = np.abs(drift(n, r, 70)) * np.sin(np.linspace(0, np.pi, n)); return mix(.8, (svf(noise(n, r), glide(n, (0, 900), (1, 2600 + 300 * i)), 1.0, 'band') * a, 0, 1.6), (crackle(r, .65, 160, 700, 6000, 300), .02, .7), (mat_cloth(r, 0), 0, .5))
@fx(1, -15)
def shed(r, i):
    o = np.zeros((2, N(5.0)), np.float32); [add(o, pan(skinrip(r, k), .3 * (k - 1)), t, .5) for k, t in ((0, 0), (1, .55), (2, 1.05))]
    [add(o, choir(m, 2.2, .85, r, attack=.9), .5, .8) for m in (55, 59, 62, 67)]; [add(o, choir(m, 1.8, .95, r, attack=.12), 2.75, 1) for m in (50, 57, 62, 66, 74)]; add(o, pan(whoosh(r, 2.3, [(0, 200), (1, 4200)], 1.0, .93), 0), .45, .8); [add(o, pan(glock(m, 1, .6, r), .1 * k - .3), 2.75 + .06 * k, .5) for k, m in enumerate((86, 90, 93, 98))]; add(o, pan(timpani(38, 1, 1, r), 0), 2.75, 1.2); add(o, pan(cymbal(60, 1, .7, r), .2), 2.75, .7); return room(o.mean(0), 'minster', .3, 1.4)
def quake(r, d): n = N(d); return lp(pink(n, r, 2.2), 95) * (1 + .5 * drift(n, r, 7)) * 1.0 + lp(noise(n, r), 260) * np.abs(drift(n, r, 5)) * .35
@fx(1, -15)
def rumble(r, i): d = 4.0; return mix(d, (quake(r, d) * np.sin(np.linspace(0, np.pi, N(d))) ** .8, 0, 1), (debris(r, 3.6, 34, 2.2, (crock,)), .2, .16))
@fx(1, -12)
def wake(r, i): d = 8.0; n = N(d); return room(mix(d, (quake(r, d) * env(n, [(0, 0), (1.5, .7), (3, 1), (5.5, .7), (8, 0)]), 0, 1), (dragon(r, 4.6, [(0, 24), (.3, 41), (.6, 36), (1, 20)], [([(0, 160), (.35, 400), (1, 170)], 80, 1), ([(0, 480), (.35, 800), (1, 430)], 120, .7), ([(0, 1500), (1, 1200)], 220, .3)], 1.1, .9, 3.0, .5), 2.2, .8), *[(mat_stone(r, k % 3), t, .5) for k, t in enumerate((.4, .9, 1.3, 2.0, 2.3, 3.1, 4.2))], (debris(r, 6, 90, 2.0, (crock,)), .6, .22), (thump(r, 26, 1.6, 1.8), 2.2, 1.2)), 'valley', .3, 2)
@fx(2, -20)
def breath(r, i):
    a = whoosh(r, 2.6, [(0, 120), (.6, 420 + 40 * i), (1, 300)], .8, .7, 1.5); b = whoosh(r, 3.6, [(0, 380), (.2, 300), (1, 80)], .8, .18, 1.7); n = N(3.0); s = norm(voice(r, glide(n, (0, 27), (1, 21)), [(210, 60, 1), (470, 100, .4)], .1, .9, .6, 30, np.sin(np.linspace(0, np.pi, n)) ** 2), .5); return room(mix(6.8, (a, 0, .8), (b, 2.9, 1.1), (s, 3.0, .35)), 'valley', .3, 1.2)
@fx(3, -17)
def giveback(r, i):
    ch = ((62, 66, 69), (59, 62, 67), (57, 62, 66))[i]; o = np.zeros((2, N(2.6)), np.float32); [add(o, violas(m, 1.3, .5, r), 0, .8) for m in ch]; [add(o, pan(musicbox(m + 24, 1, .6, r), .1 * k), .09 * k, .8) for k, m in enumerate(ch)]; add(o, pan(harp(ch[0] - 12, 1.5, .6, r), 0), 0, 1); return room(o.mean(0), 'hall', .3, .8)
@fx(5, -20)
def window(r, i): m = (74, 78, 81, 83, 86)[i]; return room(mix(1.4, (musicbox(m, 1, .6, r), .06, .8), (harp(m - 12, 1, .4, r), .06, .7), (crock(r, 2900 + 200 * i, .08), 0, .2), (whoosh(r, .3, [(0, 500), (1, 1500)], .8, .3), 0, .12)), 'barn', .24, .6)
@fx(1, -17)
def spoon(r, i):
    q = lambda f, d, v: modes(N(d), f * np.array([1, 2.71, 5.18, 8.4, 11.9]), np.array([.7, .6, .4, .25, .12]) * v, np.array([1.4, 1.0, .6, .3, .15]) * d * .7, r); return room(mix(3.0, (q(hz(86), 2.4, 1), 0, .8), (click(r, 2, 1500, 8000, 500), 0, .4), (q(hz(86) * 1.003, .5, 1), .16, .45), (q(hz(86) * .998, .4, 1), .27, .28), (q(hz(86), .3, 1), .345, .18), (q(hz(86), .3, 1), .40, .12), (q(hz(86), .3, 1), .44, .08), (ring(r, .2, 240, [1, 1.7, 2.6], [1, .7, .5], [.08, .06, .04]), 0, .5)), 'hall', .4, 1.4)
@fx(1, -17)
def credits(r, i): o = np.zeros((2, N(4)), np.float32); [add(o, pan(harp(m, 3, .5, r), -.3 + .1 * k), .09 * k, 1) for k, m in enumerate((50, 57, 62, 66, 69, 74, 78, 81))]; [add(o, choir(m, 2.2, .4, r), .1, .4) for m in (62, 66, 69)]; return room(o.mean(0), 'hall', .3, 1)

# ================= things that go on. Faded at both ends, so that two copies can be laid end over end.
@fx(1, -22, True)
def wind(r, i): n = N(12); return svf(pink(n, r, .9), 420 * 2 ** (drift(n, r, .7) * .9), .7, 'low') * (1 + .35 * drift(n, r, .9)) + svf(pink(n, r, .6), 900 * 2 ** (drift(n, r, .5) * .6), 5, 'band') * .10 * (1 + .6 * drift(n, r, .6))
@fx(1, -19, True)
def rush(r, i): n = N(10); x = pink(n, r, .5); return svf(x, 1500 * 2 ** (drift(n, r, 1.3) * .5), .8, 'band') * (1 + .25 * drift(n, r, 9)) + lp(pink(n, r, 1.5), 260) * (1 + .5 * drift(n, r, 11)) * .55 + bp(noise(n, r), 3500, 9000, 1) * .05
def bird(r, kind):
    if kind == 0: s = [(2900, 3600, .07), (3600, 3100, .07), (2900, 3600, .07), (3600, 3100, .09)]
    elif kind == 1: s = [(2300, 4300, .05)] * 6
    elif kind == 2: s = [(1500, 1900, .22), (1900, 1300, .28), (1500, 1620, .16)]
    elif kind == 3: s = [(5200, 4300, .035)] * 9 + [(3800, 2600, .22)]
    else: s = [(580, 560, .20), (450, 440, .34)]
    k = r.uniform(.92, 1.08); return np.concatenate([np.concatenate([osc(N(d), glide(N(d), (0, a * k), (1, b * k)), np.sin(np.linspace(0, np.pi, N(d))) ** .8, table([1, .12, .03])), Z(d * .35 + .01)]) for a, b, d in s])
@fx(1, -28, True)
def amb_day(r, i): n = N(24); o = lp(pink(n, r, .8), 2600) * .05 * (1 + .5 * drift(n, r, .4)); [add(o, lp(bird(r, k), r.uniform(4000, 9000), 1), t, r.uniform(.05, .35)) for k, t in zip(r.choice([0, 0, 1, 1, 2, 2, 3, 4], 26), r.uniform(.8, 22, 26))]; [add(o, lp(cluck(r, int(r.integers(4))), 1500), t, .10) for t in (4.5, 15.2)]; add(o, lp(moo(r, 1), 700), 9.8, .22); add(o, lp(baa(r, 2), 900), 18.6, .16); return reverb(o, 'valley', .25).mean(0)
@fx(1, -28, True)
def amb_town(r, i): n = N(22); o = lp(pink(n, r, 1.0), 1200) * .04; [add(o, lp(murmur(r, int(r.integers(6))), 1100, 1), t, r.uniform(.08, .30)) for t in r.uniform(.2, 20, 58)]; [add(o, lp(wood(r, 700, .1), 2500), 5 + .42 * k, .35) for k in range(6)]; [add(o, lp(metal(r, 1500, .5), 3000), 13 + .55 * k, .16) for k in range(5)]; add(o, lp(bark(r, 1), 1200), 8.5, .18); add(o, bell(74, 1, .3, r, 3), 17, .12); [add(o, lp(bird(r, 1), 6000), t, .1) for t in (3, 11, 16)]; return reverb(o, 'barn', .4).mean(0)
@fx(1, -28, True)
def amb_high(r, i): n = N(16); return svf(pink(n, r, 1.1), 520 * 2 ** (drift(n, r, .35) * 1.2), .7, 'low') * (1 + .5 * drift(n, r, .4)) + svf(noise(n, r), 1300 * 2 ** (drift(n, r, .3) * .5), 14, 'band') * .05 * np.maximum(0, .4 + drift(n, r, .4))
@fx(1, -28, True)
def amb_water(r, i): n = N(14); return bp(noise(n, r), 500, 2600, 1) * .10 * (1 + .6 * drift(n, r, 1.2)) + drops(r, 14, 240, 300, 1100) * .22 + lp(pink(n, r, 1.2), 500) * .08 * (1 + .6 * drift(n, r, .7))
@fx(1, -29, True)
def amb_den(r, i): n = N(18); o = lp(pink(n, r, 1.9), 240) * .10 * (1 + .5 * np.sin(2 * np.pi * T(n) / 4.5)); [add(o, osc(N(.09), glide(N(.09), (0, f), (1, f * 1.5)), dec(N(.09), 45), table([1])), t, .16) for t, f in ((2.2, 900), (7.9, 1180), (8.25, 820), (13.4, 1010))]; return reverb(o, 'den', .8).mean(0)
FILE = {'ring_': 'ring', 'bash': 'break', 'open': 'open', 'close': 'close'}

def loudest(x):
    """Loudest 300 ms (or the whole of a short sound), K-weighted."""
    w = N(.3); x = np.pad(x, (0, max(0, w - len(x)))); b1, a1 = [1.5308412300503478, -2.6509799951547297, 1.169079079921587], [1.0, -1.6636551132560204, 0.7125954280732254]; y = signal.lfilter([1, -2, 1], [1, -1.9891696736297957, 0.9891990357870394], signal.lfilter(b1, a1, x)); c = np.cumsum(np.pad(y ** 2, (1, 0))); return -.691 + 10 * np.log10((c[w:] - c[:-w]).max() / w + 1e-12)
def job(a):
    name, i = a; f, takes, loud, loop = ALL[name]; r = np.random.default_rng(zlib.crc32(f'{name}{i}'.encode())); x = np.asarray(f(r, i), np.float32); x = hp(x - x.mean(), 22 if loud > -17 else 35)
    x = x * db(loud - loudest(x)); x = limit(x, .92)[0]
    if loop: k = N(1.0); x = x[N(.2):]; u = np.linspace(0, np.pi / 2, k); x[:k] *= np.sin(u); x[-k:] *= np.cos(u); x = x.astype(np.float32)
    else:
        e = np.sqrt(signal.convolve(x ** 2, np.ones(441) / 441, 'same').clip(0)); on = np.nonzero(e > 2.5e-4)[0]; x = x[:on[-1] + N(.02)] if len(on) else x; x = fade(x, .0004, min(.03, len(x) / SR * .3))
    n = FILE.get(name, name) + (f'_{i + 1}' if takes > 1 else ''); save(os.path.join(OUT, n + '.ogg'), x, .05 if loop else .14); np.save(os.path.join(BUILD, 'fx_' + n + '.npy'), x); return n, len(x) / SR, float(np.abs(x).max()), loudest(x), bool(np.isnan(x).any()), abs(float(x[0])), abs(float(x[-1]))
if __name__ == '__main__':
    want = sys.argv[1:] or list(ALL); info = {}; bad = 0
    with Pool(10) as pool:
        for n, d, p, l, nan, a, z in pool.imap_unordered(job, [(k, i) for k in want for i in range(ALL[k][1])]):
            info[n] = dict(sec=round(d, 2), peak=round(p, 2), lufs=round(l, 1)); flag = ' <-- BAD' if nan or p < .02 or a > .02 or z > .02 else ''; bad += bool(flag); print(f'{n:16s} {d:5.2f}s peak {p:.2f} loud {l:6.1f}{flag}', flush=True)
    p = os.path.join(BUILD, 'sfx.json'); old = json.load(__builtins__.open(p)) if os.path.exists(p) else {}; old.update(info); json.dump(old, __builtins__.open(p, 'w'), indent=1); print(len(info), 'files', bad, 'bad')
