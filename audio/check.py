"""Numbers for docs/SOUND.md: are the joints smooth, is anything clipped, is everything as loud as it should be?  python check.py"""
import glob, subprocess, re, json
from synth import *
R = os.path.join(os.path.dirname(HERE), "game/Assets/Resources"); BODY = dict(theme=60., den=40., title=48., storm=40., giving=54., credits=64.)
def ebu(p): e = subprocess.run(['ffmpeg', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True).stderr; e = e[e.rfind('Summary'):]; return float(re.search(r'I:\s*(-?[\d.]+)', e)[1]), float(re.search(r'Peak:\s*(-?[\d.]+)', e)[1])
def main():
    tot = 0; bad = []; mix = {}
    print(f"{'music':10s} {'seconds':>9s} {'samples':>9s} {'LUFS':>6s} {'peak dB':>7s} {'joint':>7s} {'usual':>7s} {'kB':>5s}")
    for p in sorted(glob.glob(R + '/Music/*.ogg')):
        n = os.path.basename(p)[:-4]; x, sr = sf.read(p, dtype='float32', always_2d=True); x = x.T; I, pk = ebu(p); kb = os.path.getsize(p) / 1024; tot += kb; b = BODY.get(n.split('_')[0]); j = u = 0
        if b:
            k = int(b * sr); y = x[:, :k].copy(); t = x[:, k:]; y[:, :t.shape[1]] += t; d = np.abs(np.diff(np.concatenate([y[:, -2000:], y[:, :2000]], 1))); j = float(d[:, 1996:2003].max()); u = float(np.quantile(np.abs(np.diff(y)), .999)); 
            if j > u * 1.5: bad.append(n + ' joint')
            if n.startswith('theme'): mix[n] = y
        if pk > -.3: bad.append(n + ' peak')
        print(f"{n:10s} {x.shape[1] / sr:9.3f} {x.shape[1]:9d} {I:6.1f} {pk:7.1f} {j:7.4f} {u:7.4f} {kb:5.0f}")
    if len({v.shape for v in mix.values()}) > 1: bad.append('stems differ in length')
    # the band as Sound.cs mixes it, at five sizes
    ramp = lambda x, a, b, c, d, e: 0 if x < a else (x - a) / (b - a) if x < b else 1 if x < c else 1 + (e - 1) * min(1, (x - c) / (d - c)); L = [-21, -20.5, -20, -19, -18, -18]
    for size, who in ((.4, 'chicken'), (2, 'pig'), (12, 'market'), (60, 'castle'), (420, 'mountain')):
        q = np.log(size / .4) / np.log(1050); w = [ramp(q, -1, -.9, .5, 1, .5), ramp(q, -1, -.9, .45, .9, .38), ramp(q, .09, .2, .6, 1, .55), ramp(q, .31, .43, .9, 1, .9), ramp(q, .53, .65, .95, 1, .9), ramp(q, .73, .87, 2, 3, 1)]; g = np.sin(np.array(w) * np.pi / 2); P = np.sqrt(np.sum((g * 10 ** ((np.array(L) + 18) / 20)) ** 2)); lev = min(1, (1.05 + .25 * q) / max(.2, P)); m = sum(mix[f'theme_{i + 1}'] * g[i] for i in range(6)) * lev; print(f"band at {size:5.1f} m ({who}): {lufs(m):.1f} LUFS, peak {np.abs(m).max():.2f}, weights {np.round(w, 2)}")
        if np.abs(m).max() > 1: bad.append(f'band clips at {size}')
    s = [os.path.getsize(p) for p in glob.glob(R + '/Sfx/*.ogg')]; print(f"effects {len(s)} files {sum(s) / 1e6:.2f} MB, music {tot / 1024:.2f} MB"); print('BAD: ' + ', '.join(bad) if bad else 'all good')
main()
