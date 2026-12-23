// Noise and rasterising for the forge. gcc -O3 -march=native -ffast-math -fopenmp -shared -fPIC forge.c -o forge.so -lm
#include <math.h>
#include <stdint.h>
#include <omp.h>
static inline uint32_t mixi(int x, int y, int z) { uint32_t h = (uint32_t)x * 374761393u + (uint32_t)y * 668265263u + (uint32_t)z * 2147483647u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h *= 2246822519u; return h ^ (h >> 13); }
static inline float grad(uint32_t h, float x, float y, float z) { h &= 15; float u = h < 8 ? x : y, v = h < 4 ? y : (h == 12 || h == 14 ? x : z); return ((h & 1) ? -u : u) + ((h & 2) ? -v : v); }
static inline float fade(float t) { return t * t * t * (t * (t * 6 - 15) + 10); }
static float perlin(float x, float y, float z) {
  int i = (int)floorf(x), j = (int)floorf(y), k = (int)floorf(z); float a = x - i, b = y - j, c = z - k, u = fade(a), v = fade(b), w = fade(c), r[8];
  for (int n = 0; n < 8; n++) r[n] = grad(mixi(i + (n & 1), j + ((n >> 1) & 1), k + (n >> 2)), a - (n & 1), b - ((n >> 1) & 1), c - (n >> 2));
  for (int n = 0; n < 4; n++) r[n] = r[2 * n] + u * (r[2 * n + 1] - r[2 * n]);
  float p = r[0] + v * (r[1] - r[0]), q = r[2] + v * (r[3] - r[2]); return p + w * (q - p); }
void fbm(const float *p, long n, float s, int oct, float gain, float *o) {
#pragma omp parallel for schedule(static, 4096)
  for (long i = 0; i < n; i++) { float a = 1, f = s, t = 0, m = 0; for (int k = 0; k < oct; k++) { t += a * perlin(p[3*i] * f + 17.3f * k, p[3*i+1] * f - 9.1f * k, p[3*i+2] * f + 5.7f * k); m += a; a *= gain; f *= 2.03f; } o[i] = t / m * 1.6f; } }
// Cells: nearest and second nearest distance, and the number of the nearest (0..1).
void cells(const float *p, long n, float s, float loose, float *d1, float *d2, float *id) {
#pragma omp parallel for schedule(static, 4096)
  for (long i = 0; i < n; i++) { float x = p[3*i] * s, y = p[3*i+1] * s, z = p[3*i+2] * s, a = 1e9f, b = 1e9f, w = 0; int I = (int)floorf(x), J = (int)floorf(y), K = (int)floorf(z);
    for (int q = 0; q < 27; q++) { int u = I + q % 3 - 1, v = J + (q / 3) % 3 - 1, t = K + q / 9 - 1; uint32_t h = mixi(u, v, t); float X = u + .5f + loose * ((h & 1023) / 1023.f - .5f) - x, Y = v + .5f + loose * (((h >> 10) & 1023) / 1023.f - .5f) - y, Z = t + .5f + loose * (((h >> 20) & 1023) / 1023.f - .5f) - z, d = X * X + Y * Y + Z * Z; if (d < a) { b = a; a = d; w = (mixi(v, t, u) & 4095) / 4095.f; } else if (d < b) b = d; }
    d1[i] = sqrtf(a) / s; d2[i] = sqrtf(b) / s; id[i] = w; } }
// Fills UV triangles: which triangle covers each texel and where in it (two shares). Edges are widened a little so no seam texel is missed.
void raster(const float *xy, const int *tri, long nt, int w, int h, int *id, float *bary) {
#pragma omp parallel
  { int n = omp_get_num_threads(), me = omp_get_thread_num(), y0 = (long)h * me / n, y1 = (long)h * (me + 1) / n;
    for (long t = 0; t < nt; t++) { const int *q = tri + 3 * t; float ax = xy[2*q[0]], ay = xy[2*q[0]+1], bx = xy[2*q[1]], by = xy[2*q[1]+1], cx = xy[2*q[2]], cy = xy[2*q[2]+1];
      int a = (int)floorf(fminf(ay, fminf(by, cy))) - 1, b = (int)ceilf(fmaxf(ay, fmaxf(by, cy))) + 1; if (a < y0) a = y0; if (b >= y1) b = y1 - 1; if (a > b) continue;
      float d = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (fabsf(d) < 1e-9f) continue; float inv = 1.f / d; int x0 = (int)floorf(fminf(ax, fminf(bx, cx))) - 1, x1 = (int)ceilf(fmaxf(ax, fmaxf(bx, cx))) + 1; if (x0 < 0) x0 = 0; if (x1 >= w) x1 = w - 1;
      for (int y = a; y <= b; y++) for (int x = x0; x <= x1; x++) { float px = x + .5f, py = y + .5f, v = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) * inv, u = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) * inv, s = 1 - u - v; if (s < -1e-4f || u < -1e-4f || v < -1e-4f) continue;
        long i = (long)y * w + x; id[i] = (int)t; bary[2*i] = v; bary[2*i+1] = u; } } } }
