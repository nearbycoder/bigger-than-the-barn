// Rain on a height field: droplets run downhill, carry earth from steep places and leave it in flat ones. gcc -O3 -shared -fPIC
#include <math.h>
#include <stdlib.h>
static unsigned long long S = 88172645463325252ULL; static float rnd(void) { S ^= S << 13; S ^= S >> 7; S ^= S << 17; return (float)((S >> 40) / 16777216.0); }
// h: metres, n x n. hard: 0 soft .. 1 stone, per cell. wear: how much water passed, per cell.
void rain(float *h, const float *hard, float *wear, int n, float cell, int drops, int seed, float strength) {
  S = 88172645463325252ULL ^ ((unsigned long long)seed * 0x9E3779B97F4A7C15ULL); const int R = 3; float W[49]; float ws = 0; for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) { float w = R - sqrtf(x * x + y * y); if (w < 0) w = 0; W[(y + R) * 7 + x + R] = w; ws += w; } for (int i = 0; i < 49; i++) W[i] /= ws;
  for (int d = 0; d < drops; d++) {
    float px = rnd() * (n - 9) + 4, py = rnd() * (n - 9) + 4, dx = 0, dy = 0, v = 1, water = 1, sed = 0;
    for (int step = 0; step < 90; step++) {
      int ix = (int)px, iy = (int)py; float u = px - ix, w = py - iy; float *q = h + iy * n + ix; float a = q[0], b = q[1], c = q[n], e = q[n + 1];
      float gx = ((b - a) * (1 - w) + (e - c) * w) / cell, gy = ((c - a) * (1 - u) + (e - b) * u) / cell, h0 = a * (1 - u) * (1 - w) + b * u * (1 - w) + c * (1 - u) * w + e * u * w;
      dx = dx * .12f - gx * .88f; dy = dy * .12f - gy * .88f; float l = sqrtf(dx * dx + dy * dy); if (l < 1e-6f) break; dx /= l; dy /= l; wear[iy * n + ix] += water;
      px += dx; py += dy; if (px < 4 || py < 4 || px > n - 6 || py > n - 6) break;
      int jx = (int)px, jy = (int)py; float s = px - jx, t = py - jy; float *r = h + jy * n + jx; float h1 = r[0] * (1 - s) * (1 - t) + r[1] * s * (1 - t) + r[n] * (1 - s) * t + r[n + 1] * s * t, dh = h1 - h0;
      float slope = -dh / cell; float cap = (slope > .02f ? slope : .02f) * v * water * strength;
      if (dh > 0 || sed > cap) { float drop = dh > 0 ? (dh < sed ? dh : sed) : (sed - cap) * .28f; sed -= drop; q[0] += drop * (1 - u) * (1 - w); q[1] += drop * u * (1 - w); q[n] += drop * (1 - u) * w; q[n + 1] += drop * u * w; }
      else { float take = (cap - sed) * .22f * (1 - hard[iy * n + ix]); if (take > -dh) take = -dh; for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) h[(iy + y) * n + ix + x] -= take * W[(y + R) * 7 + x + R]; sed += take; }
      v = sqrtf(fmaxf(.05f, v * v * .92f + slope * 6.f)); if (v > 5) v = 5; water *= .975f;
    }
  }
}
