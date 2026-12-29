"""Pictures of the valley to look at while making it."""
from util import *
from PIL import Image, ImageDraw, ImageFont
def shade(H, sd=None, az=300, alt=38, k=1.0):
    gz, gx = np.gradient(H, C); n = np.stack([-gx * k, np.ones_like(H), -gz * k], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); a, e = np.radians(az), np.radians(alt); l = np.array([np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e)]); return np.clip(n @ l, 0, 1)
def colour(H, ground=None, crops=None):
    s = shade(H); c = np.zeros(H.shape + (3,)); G = np.array([112, 134, 60.]); c[:] = G; hi = ss(140, 330, H)[..., None]; c = lerp(c, np.array([128, 120, 104.]), hi); c = lerp(c, np.array([236, 240, 246.]), ss(395, 470, H)[..., None])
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
