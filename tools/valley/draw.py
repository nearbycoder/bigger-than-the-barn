"""Pictures of the valley to look at while making it."""
import os
from util import *
from PIL import Image, ImageDraw, ImageFont
def shade(H, sd=None, az=300, alt=38, k=1.0):
    gz, gx = np.gradient(H, C); n = np.stack([-gx * k, np.ones_like(H), -gz * k], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); a, e = np.radians(az), np.radians(alt); l = np.array([np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e)]); return np.clip(n @ l, 0, 1)
def colour(H, ground=None, crops=None):
    s = shade(H); c = np.zeros(H.shape + (3,)); G = np.array([112, 134, 60.]); c[:] = G; hi = ss(140, 330, H)[..., None]; c = lerp(c, np.array([128, 120, 104.]), hi); c = lerp(c, np.array([236, 240, 246.]), ss(400, 520, H + 60 * fbm(X, Z, 120, 3, 77))[..., None])
    if ground is not None:
        up = lambda a: np.pad(a, ((0, 1), (0, 1)) + ((0, 0),) * (a.ndim - 2), mode='edge').astype(float); g = up(ground) / 255; r = up(crops); kind = np.rint(r[..., 0] / 51).astype(int); pal = np.array([[132, 150, 66], [214, 172, 78], [96, 140, 52], [124, 88, 58], [196, 168, 98], [120, 142, 60]], float)[kind]; pal *= (.86 + .28 * r[..., 2:3] / 255); c = lerp(c, np.array([52, 80, 40.]), .8 * r[..., 3:4] / 255); c = lerp(c, pal, g[..., 1:2]); c = lerp(c, np.array([128, 118, 104.]), g[..., 2:3]); c = lerp(c, np.array([206, 186, 140.]), g[..., 3:4]); c = lerp(c, np.array([190, 160, 112.]), g[..., 0:1])
    c = c * (.30 + .95 * s[..., None]); w = H < 0; d = np.clip(-H / 6, 0, 1)[..., None]; c = np.where(w[..., None], lerp(np.array([112, 170, 170.]), np.array([34, 76, 104.]), d ** .6), c); return np.clip(c, 0, 255).astype(np.uint8)
def save(img, path, size=None, box=None):
    a = img[::-1]; im = Image.fromarray(a)
    if box: x0, z0, x1, z1 = box; f = img.shape[0] / 4096; im = im.crop((int((x0 + HALF) * f), int((HALF - z1) * f), int((x1 + HALF) * f), int((HALF - z0) * f)))
    if size: im = im.resize((size, int(size * im.height / im.width)), Image.LANCZOS)
    im.save(path); return im
def view(H, col, eye, at, path, w=1200, h=600, fov=50, far=5200):
    """A quick look from somewhere: marches each column of the picture outward and paints what rises above what came before."""
    eye = np.array(eye, float); at = np.array(at, float); d = at - eye; yaw = np.arctan2(d[0], d[2]); pitch = np.arctan2(d[1], np.hypot(d[0], d[2])); f = w / 2 / np.tan(np.radians(fov / 2)); xs = np.arange(w) - w / 2; out = np.zeros((h, w, 3)); sky = np.linspace(0, 1, h)[:, None, None]; out[:] = lerp(np.array([110, 150, 190.]), np.array([246, 214, 164.]), sky)
    top = np.full(w, h, int); r = 1.0 * max(1, eye[1] * .05); hy = h / 2 + f * np.tan(pitch); k = 1 / np.cos(np.arctan(xs / f)); rows = np.arange(h)[:, None]
    while r < far:
        px = eye[0] + (np.sin(yaw) + np.cos(yaw) * xs / f) * r; pz = eye[2] + (np.cos(yaw) - np.sin(yaw) * xs / f) * r; ok = (np.abs(px) < HALF - 2) & (np.abs(pz) < HALF - 2); y = np.maximum(height(H, px, pz), 0); sy = np.where(ok, hy - (y - eye[1]) / r * f, h).astype(int); sy = np.clip(sy, 0, h); c = pick(col, px, pz).astype(float); fog = 1 - np.exp(-r / 4200); c = lerp(c, np.array([232, 206, 170.]), fog); m = (rows >= sy) & (rows < top); out = np.where(m[..., None], c[None], out); top = np.minimum(top, sy); r *= 1.0035; r += .15
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save(path)
DOT = dict(oak=(46,74,30), birch=(96,122,52), pine=(30,58,40), willow=(110,134,64), hedge=(52,80,34), fieldwall=(150,142,126), fence=(120,92,60), bush=(66,94,40), appletree=(120,140,50), haystack=(240,206,110), hay=(240,206,110), boulder=(150,144,134), reeds=(150,160,90), lily=(120,180,120), flowers_a=(214,60,40), flowers_b=(230,230,250))
def plan(H, col, G, places, x0, z0, size, px, labels=True, skip=('cloud',)):
    """A piece of the map drawn large: the ground, and every thing on it in its true size."""
    from kit import half
    f = px / size; e = .5 / f; xs = x0 + np.arange(px) / f + e; zs = z0 + np.arange(px) / f + e; gx, gz = np.meshgrid(xs, zs); im = np.zeros((px, px, 3))
    i, j = np.clip(grid(gx), 0, N - 1.001), np.clip(grid(gz), 0, N - 1.001); a, b = i.astype(int), j.astype(int); t, u = (i - a)[..., None], (j - b)[..., None]; c = col.astype(float); im = lerp(lerp(c[b, a], c[b, a + 1], t), lerp(c[b + 1, a], c[b + 1, a + 1], t), u)
    big = Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)[::-1]); d = ImageDraw.Draw(big); q = lambda x, z: ((x - x0) * f, px - (z - z0) * f)
    for k, x, y, z, yaw, s, up in sorted((o for o in G.out if x0 - 60 < o[1] < x0 + size + 60 and z0 - 60 < o[3] < z0 + size + 60), key=lambda o: half(o[0])[2] * o[5] + o[2] * .2):
        if k in skip: continue
        hx, hz, h = half(k); r = max(hx, hz) * s; u, v = q(x, z)
        if k in ('hedge', 'fence', 'fieldwall', 'gate') or (r * f > 2.5 and k not in DOT): a = np.radians(yaw); c_, s_ = np.cos(a), np.sin(a); hz = max(hz, .8 / f / s); d.polygon([q(x + (m * hx * c_ + n * hz * s_) * s, z + (-m * hx * s_ + n * hz * c_) * s) for m, n in ((-1, -1), (1, -1), (1, 1), (-1, 1))], fill=DOT.get(k) or ((176, 84, 58) if h > 5 else (226, 200, 160)), outline=None if k in DOT or r * f < 6 else (70, 40, 30)); r * f > 9 and h > 3 and k not in DOT and d.line([q(x, z), q(x + s_ * hz * s, z + c_ * hz * s)], fill=(255, 230, 150), width=2)
        else: e = max(.7, r * f * .85); d.ellipse([u - e, v - e, u + e, v + e], fill=DOT.get(k, (255, 236, 120)))
    if labels:
        font = ImageFont.load_default(15)
        for p in places.values():
            u, v = q(p[1], p[3])
            if 0 < u < px and 0 < v < px and not p[0].startswith('give'): d.ellipse([u - 4, v - 4, u + 4, v + 4], outline=(255, 255, 255), width=2); d.text((u + 7, v - 9), p[0], fill=(255, 255, 255), stroke_width=3, stroke_fill=(30, 26, 20), font=font)
    return big
def sheet(H, col, G, places, L, F):
    a = plan(H, col, G, places, -2048, -2048, 4096, 2048); out = Image.new('RGB', (3072, 2048)); out.paste(a, (0, 0)); out.paste(plan(H, col, G, places, -110, -110, 220, 1024), (2048, 0)); out.paste(plan(H, col, G, places, 270, -290, 420, 1024), (2048, 1024)); out.save(os.path.join(ROOT, 'docs', 'valley.png'))
    plan(H, col, G, places, -900, 500, 360, 1024).save(os.path.join(ROOT, 'build', 'valley_castle.png'))
    for n, eye, at in (('farm', (0, 14, -60), (150, 120, 1400)), ('up', (200, 700, -900), (50, 100, 900)), ('lake', (700, 60, -1250), (200, 60, 200)), ('west', (-1500, 420, -600), (300, 60, 500))): view(H, col, eye, at, os.path.join(ROOT, 'build', 'valley_%s.png' % n))
