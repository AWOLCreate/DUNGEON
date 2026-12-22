// Cloth that is let fall and comes to rest: points kept their distances from one another, put out of a body and out of one another, and slowed.
// Built and called by ../drape.py. (Position based dynamics with small steps; one thread, always the same result.)
#include <math.h>
#include <stdlib.h>
#include <string.h>
typedef struct { const float *d; int n[3]; float o[3], h; } Field;
static float field(const Field *f, const float *p, float *g) {
    // The distance to the body at p, and which way is out.
    float q[3]; int i[3]; for (int k = 0; k < 3; k++) { q[k] = (p[k] - f->o[k]) / f->h; if (q[k] < 0 || q[k] >= f->n[k] - 1.001f) return 1e3f; i[k] = (int)q[k]; q[k] -= i[k]; }
    long a = f->n[1] * (long)f->n[2], b = f->n[2], s = i[0] * a + i[1] * b + i[2]; const float *d = f->d + s; float c[8] = {d[0], d[1], d[b], d[b + 1], d[a], d[a + 1], d[a + b], d[a + b + 1]};
    float x = q[0], y = q[1], z = q[2], c00 = c[0] + (c[1] - c[0]) * z, c01 = c[2] + (c[3] - c[2]) * z, c10 = c[4] + (c[5] - c[4]) * z, c11 = c[6] + (c[7] - c[6]) * z, c0 = c00 + (c01 - c00) * y, c1 = c10 + (c11 - c10) * y;
    if (g) { g[0] = c1 - c0; g[1] = (c01 - c00) * (1 - x) + (c11 - c10) * x; g[2] = ((c[1] - c[0]) * (1 - y) + (c[3] - c[2]) * y) * (1 - x) + ((c[5] - c[4]) * (1 - y) + (c[7] - c[6]) * y) * x; float l = sqrtf(g[0] * g[0] + g[1] * g[1] + g[2] * g[2]) + 1e-9f; g[0] /= l; g[1] /= l; g[2] /= l; }
    return c0 + (c1 - c0) * x;
}
// x: places, three numbers each. w: how freely each moves (0: held). to: where the held ones are taken, a little each step. e, L, k: pairs, their distance, and how much they give.
// thick: how near cloth comes to cloth; skin: to the body. mu: how it holds on to what it lies on. wind: a push that comes and goes.
void drape(float *x, const float *w, const float *to, long n, const int *e, const float *L, const float *k, long ne, const float *sdf, const int *sn, const float *so, float sh, int steps, float dt, float grav, float air, float mu, float thick, float skin, float floor_, int apart, const float *wind, float settle) {
    Field f = {sdf, {sn ? sn[0] : 0, sn ? sn[1] : 0, sn ? sn[2] : 0}, {so ? so[0] : 0, so ? so[1] : 0, so ? so[2] : 0}, sh}; float *p = malloc(n * 12), *v = calloc(n, 12); int *head = malloc(sizeof(int) << 20), *next = malloc(n * 4); const int M = (1 << 20) - 1; float cell = thick * 1.15f; int *pair = malloc(8L * n * 24); long np = 0, most = n * 24L;
    for (int s = 0; s < steps; s++) {
        float u = (float)s / steps, slow = expf(-(air + settle * u * u) * dt), t = s * dt;
        for (long i = 0; i < n; i++) for (int c = 0; c < 3; c++) {
            long j = i * 3 + c; p[j] = x[j]; if (w[i] <= 0) { x[j] += (to[j] - x[j]) * fminf(1, 3.f / (steps * .5f)); continue; }
            float a = c == 2 ? -grav : 0; if (wind) a += wind[c] * (sinf(t * 2.3f + x[i * 3 + 2] * 4 + x[i * 3] * 3) + .6f * sinf(t * 5.1f + x[i * 3 + 1] * 7)) * (1 - u); v[j] = v[j] * slow + a * dt; x[j] += v[j] * dt; }
        if (apart && s % 5 == 0) {
            // Who is near whom, for the next few steps.
            memset(head, 255, sizeof(int) << 20); np = 0; float r = thick * 1.7f, r2 = r * r; float cs = r;
            #define KEY(a, b, c) ((((unsigned)(a) * 73856093u) ^ ((unsigned)(b) * 19349663u) ^ ((unsigned)(c) * 83492791u)) & M)
            for (long i = 0; i < n; i++) {
                int a = (int)floorf(x[i * 3] / cs), b = (int)floorf(x[i * 3 + 1] / cs), c = (int)floorf(x[i * 3 + 2] / cs);
                for (int da = -1; da <= 1; da++) for (int db = -1; db <= 1; db++) for (int dc = -1; dc <= 1; dc++) for (int j = head[KEY(a + da, b + db, c + dc)]; j >= 0; j = next[j]) {
                    float q0 = x[i * 3] - x[j * 3L], q1 = x[i * 3 + 1] - x[j * 3L + 1], q2 = x[i * 3 + 2] - x[j * 3L + 2]; if (q0 * q0 + q1 * q1 + q2 * q2 < r2 && np < most) { pair[np * 2] = (int)i; pair[np * 2 + 1] = j; np++; } }
                unsigned h = KEY(a, b, c); next[i] = head[h]; head[h] = (int)i; }
        }
        for (int pass = 0; pass < 2; pass++) for (long q = 0; q < ne; q++) {
            long c = pass ? ne - 1 - q : q; int i = e[c * 2], j = e[c * 2 + 1]; float wi = w[i], wj = w[j], ws = wi + wj; if (ws <= 0) continue; float d0 = x[i * 3] - x[j * 3], d1 = x[i * 3 + 1] - x[j * 3 + 1], d2 = x[i * 3 + 2] - x[j * 3 + 2], l = sqrtf(d0 * d0 + d1 * d1 + d2 * d2) + 1e-9f, g = (l - L[c]) / (l * (ws + k[c] / (dt * dt))); x[i * 3] -= d0 * g * wi; x[i * 3 + 1] -= d1 * g * wi; x[i * 3 + 2] -= d2 * g * wi; x[j * 3] += d0 * g * wj; x[j * 3 + 1] += d1 * g * wj; x[j * 3 + 2] += d2 * g * wj; }
        if (apart) for (long q = 0; q < np; q++) {
            int i = pair[q * 2], j = pair[q * 2 + 1]; float ws = w[i] + w[j]; if (ws <= 0) continue; float d0 = x[i * 3] - x[j * 3], d1 = x[i * 3 + 1] - x[j * 3 + 1], d2 = x[i * 3 + 2] - x[j * 3 + 2], l2 = d0 * d0 + d1 * d1 + d2 * d2; if (l2 >= thick * thick || l2 < 1e-12f) continue; float l = sqrtf(l2), g = (l - thick) / (l * ws) * .7f; x[i * 3] -= d0 * g * w[i]; x[i * 3 + 1] -= d1 * g * w[i]; x[i * 3 + 2] -= d2 * g * w[i]; x[j * 3] += d0 * g * w[j]; x[j * 3 + 1] += d1 * g * w[j]; x[j * 3 + 2] += d2 * g * w[j]; }
        for (long i = 0; i < n; i++) {
            if (w[i] <= 0) continue; float *q = x + i * 3, g[3];
            if (sdf) { float d = field(&f, q, g); if (d < skin) { float m = skin - d; for (int c = 0; c < 3; c++) q[c] += g[c] * m; float r[3], rn = 0; for (int c = 0; c < 3; c++) { r[c] = q[c] - p[i * 3 + c]; rn += r[c] * g[c]; } float l = 0; for (int c = 0; c < 3; c++) { r[c] -= g[c] * rn; l += r[c] * r[c]; } l = sqrtf(l) + 1e-9f; float hold = fminf(1, mu * (m + .0002f) / l); for (int c = 0; c < 3; c++) q[c] -= r[c] * hold; } }
            if (q[2] < floor_) { float m = floor_ - q[2]; q[2] = floor_; float a = q[0] - p[i * 3], b = q[1] - p[i * 3 + 1], l = sqrtf(a * a + b * b) + 1e-9f, hold = fminf(1, mu * (m + .0002f) / l); q[0] -= a * hold; q[1] -= b * hold; }
            for (int c = 0; c < 3; c++) { v[i * 3 + c] = (q[c] - p[i * 3 + c]) / dt; if (v[i * 3 + c] > 6) v[i * 3 + c] = 6; if (v[i * 3 + c] < -6) v[i * 3 + c] = -6; } }
    }
    free(p); free(v); free(head); free(next); free(pair);
}
