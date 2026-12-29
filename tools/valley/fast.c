// The two slow parts of util.py: gradient noise, and the nearest point of a line for many places at once.
#include <math.h>
#include <stdlib.h>
#include <string.h>
static inline unsigned hsh(long ix, long iz, int seed) { unsigned h = (unsigned)((unsigned long)ix * 374761393UL + (unsigned long)iz * 668265263UL + (unsigned long)seed * 974126177UL); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); }
static float GX[256], GZ[256]; static int ready;
static inline float g(long ix, long iz, int seed, float dx, float dz) { int a = hsh(ix, iz, seed) & 255; return GX[a] * dx + GZ[a] * dz; }
void perlin(const double *x, const double *z, float *o, long n, double sx, double sz, double ox, double oz, int seed) {
  if (!ready) { for (int i = 0; i < 256; i++) { GX[i] = cosf(i * 6.2831853f / 256); GZ[i] = sinf(i * 6.2831853f / 256); } ready = 1; }
  for (long k = 0; k < n; k++) { double X = x[k] * sx + ox, Z = z[k] * sz + oz; double fx0 = floor(X), fz0 = floor(Z); long ix = (long)fx0, iz = (long)fz0; float u = (float)(X - fx0), w = (float)(Z - fz0), a = u * u * u * (u * (u * 6 - 15) + 10), b = w * w * w * (w * (w * 6 - 15) + 10);
    float p = g(ix, iz, seed, u, w), q = g(ix + 1, iz, seed, u - 1, w), r = g(ix, iz + 1, seed, u, w - 1), s = g(ix + 1, iz + 1, seed, u - 1, w - 1); p += (q - p) * a; r += (s - r) * a; o[k] = 1.5f * (p + (r - p) * b); }
}
// p: m points x z. Runs of 32 queries share a short list (queries come in rows, so neighbours are close).
void nearest(const double *x, const double *z, float *d, int *id, long n, const double *p, int m) {
  int *c = malloc(sizeof(int) * m); float *q = malloc(sizeof(float) * m);
  for (long k = 0; k < n; k += 32) { long e = k + 32 < n ? k + 32 : n; double cx = 0, cz = 0, R = 0; for (long i = k; i < e; i++) { cx += x[i]; cz += z[i]; } cx /= e - k; cz /= e - k; for (long i = k; i < e; i++) { double r = hypot(x[i] - cx, z[i] - cz); if (r > R) R = r; }
    float lo = 1e30f; for (int j = 0; j < m; j++) { float a = (float)(p[2 * j] - cx), b = (float)(p[2 * j + 1] - cz); q[j] = a * a + b * b; } for (int j = 0; j < m; j++) if (q[j] < lo) lo = q[j]; float lim = sqrtf(lo) + 2 * (float)R + .01f; lim *= lim; int t = 0; for (int j = 0; j < m; j++) if (q[j] <= lim) c[t++] = j;
    for (long i = k; i < e; i++) { double b = 1e30; int w = 0; for (int j = 0; j < t; j++) { double a = p[2 * c[j]] - x[i], f = p[2 * c[j] + 1] - z[i], s = a * a + f * f; if (s < b) { b = s; w = c[j]; } } d[i] = (float)sqrt(b); id[i] = w; } }
  free(c); free(q);
}
