# Pictures to check by: each layer lit from the upper left in its material's colour, as the game would show it.   look.py <root> <outdir> [3] names...
import sys, numpy as np
from PIL import Image
R, O = sys.argv[1:3]; T = R + "/build/tex"; D = 512
C = dict(metal="A3A8AD", planks="8A6238", bark="6B5440", leaf="5E8A2E", grass="6F8A34", dirt="6A4B32", gravel="9A8C78", rock="857B6E", snow="E8EEF6", plaster="E6D9BE", brick="A25A40", cobble="8E8676", ashlar="B3A891", fieldstone="978C7A", thatch="B08E52", rooftile="A9553A", cloth="C9B48A", fur="8A6A48", feather="B98A5A", leather="6B4327", wicker="B98A4E", scales="3F7F5A", wheat="D6B25E", moss_rock="857B6E")
def lin(x): return np.where(x < .04045, x / 12.92, ((x + .055) / 1.055) ** 2.4)
def gam(x): x = np.clip(x, 0, 1); return np.where(x < .0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - .055)
def shot(n):
    s = np.fromfile(f"{T}/{n}.surface", np.uint8).reshape(D, D, 4) / 255.; b = np.fromfile(f"{T}/{n}.bump", np.uint8).reshape(D, D, 4) / 255.
    c = lin(np.array([int(C[n][i:i + 2], 16) for i in (0, 2, 4)]) / 255.) * lin(s[..., :3]) / .214
    x, y = b[..., 0] * 2 - 1, b[..., 1] * 2 - 1; z = np.sqrt(np.clip(1 - x * x - y * y, 0, 1)); l = np.array([-.55, .6, .62]); l /= np.linalg.norm(l); h = l + [0, 0, 1]; h /= np.linalg.norm(h)
    d = np.clip(x * l[0] + y * l[1] + z * l[2], 0, 1)[..., None]; r = b[..., 3:4]; a = r * r + .002; nh = np.clip(x * h[0] + y * h[1] + z * h[2], 0, 1)[..., None]; g = a * a / (np.pi * ((nh * nh * (a * a - 1) + 1) ** 2)); m = .9 if n == "metal" else 0; f = .04 * (1 - m) + c * m
    sun = np.array([1, .86, .66]) * 2.6; sky = np.array([.42, .52, .7]) * .75
    return (gam((c * (1 - m * .8) * (d * sun * (0.35 + 0.65 * b[..., 2:3]) + sky * b[..., 2:3]) + f * g * d * sun * .25) * .72) * 255).astype(np.uint8)
names = sys.argv[3:]; rep = 1
if names and names[0].isdigit(): rep = int(names.pop(0))
if len(names) > 1 and rep == 1:
    k = 3 if len(names) > 4 else 2; rows = (len(names) + k - 1) // k; im = np.zeros((rows * D, k * D, 3), np.uint8)
    for i, n in enumerate(names): im[i // k * D:i // k * D + D, i % k * D:i % k * D + D] = shot(n)
    Image.fromarray(im).save(f"{O}/look.png")
else:
    k = 3 if len(names) > 4 else 2; k = min(k, len(names)); rows = (len(names) + k - 1) // k; im = np.zeros((rows * 768, k * 768, 3), np.uint8)
    for i, n in enumerate(names):
        t = Image.fromarray(np.tile(shot(n), (rep, rep, 1))); im[i // k * 768:i // k * 768 + 768, i % k * 768:i % k * 768 + 768] = np.array(t.resize((768, 768), Image.LANCZOS))
    Image.fromarray(im).save(f"{O}/look.png")
