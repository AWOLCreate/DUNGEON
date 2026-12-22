// Fills triangles into a picture: with a depth test it is a quick look at a sculpt, without one it is a baker that works in texture space.
// attr: k numbers for each corner of each triangle's points (shared points). out: h*w*k. zb: h*w, nearest z kept (smaller is nearer). id: triangle.
#include <math.h>
#include <omp.h>
void raster(const float *xy, const float *z, const int *tri, long nt, const int *atri, const float *attr, int k, int w, int h, float *out, float *zb, int *id, int depth, float grow) {
#pragma omp parallel
  { int n = omp_get_num_threads(), me = omp_get_thread_num(), y0 = (long)h * me / n, y1 = (long)h * (me + 1) / n;
    for (long t = 0; t < nt; t++) {
      const int *q = tri + 3 * t, *aq = atri + 3 * t; float ax = xy[2*q[0]], ay = xy[2*q[0]+1], bx = xy[2*q[1]], by = xy[2*q[1]+1], cx = xy[2*q[2]], cy = xy[2*q[2]+1];
      float lo = fminf(ay, fminf(by, cy)) - grow, hi = fmaxf(ay, fmaxf(by, cy)) + grow; int a = (int)floorf(lo), b = (int)ceilf(hi); if (a < y0) a = y0; if (b >= y1) b = y1 - 1; if (a > b) continue;
      float d = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (fabsf(d) < 1e-12f) continue; float inv = 1.f / d;
      float l = fminf(ax, fminf(bx, cx)) - grow, r = fmaxf(ax, fmaxf(bx, cx)) + grow; int x0 = (int)floorf(l), x1 = (int)ceilf(r); if (x0 < 0) x0 = 0; if (x1 >= w) x1 = w - 1;
      for (int y = a; y <= b; y++) for (int x = x0; x <= x1; x++) {
        float px = x + .5f, py = y + .5f, v = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) * inv, u = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) * inv, s = 1 - u - v, e = -1e-5f; if (s < e || u < e || v < e) continue;
        long i = (long)y * w + x; float zz = z ? s * z[q[0]] + v * z[q[1]] + u * z[q[2]] : 0; if (depth && zz >= zb[i]) continue; zb[i] = zz; id[i] = (int)t;
        const float *A = attr + (long)k * aq[0], *B = attr + (long)k * aq[1], *C = attr + (long)k * aq[2]; float *o = out + i * k; for (int j = 0; j < k; j++) o[j] = s * A[j] + v * B[j] + u * C[j]; } } } }
// The same with a cut-out: corners are not shared (3 a triangle), attr holds everything, columns ux and ux+1 are where to look in the alpha picture.
void raster_cut(const float *xy, const float *z, long nt, const float *attr, int k, int ux, const float *al, int aw, int ah, float cut, int w, int h, float *out, float *zb, int *id) {
#pragma omp parallel
  { int n = omp_get_num_threads(), me = omp_get_thread_num(), y0 = (long)h * me / n, y1 = (long)h * (me + 1) / n;
    for (long t = 0; t < nt; t++) {
      const float *p = xy + 6 * t; float ax = p[0], ay = p[1], bx = p[2], by = p[3], cx = p[4], cy = p[5]; int a = (int)floorf(fminf(ay, fminf(by, cy))), b = (int)ceilf(fmaxf(ay, fmaxf(by, cy))); if (a < y0) a = y0; if (b >= y1) b = y1 - 1; if (a > b) continue;
      float d = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (fabsf(d) < 1e-9f) continue; float inv = 1.f / d; int x0 = (int)floorf(fminf(ax, fminf(bx, cx))), x1 = (int)ceilf(fmaxf(ax, fmaxf(bx, cx))); if (x0 < 0) x0 = 0; if (x1 >= w) x1 = w - 1; const float *A = attr + (long)k * 3 * t, *B = A + k, *C = B + k; const float *q = z + 3 * t;
      for (int y = a; y <= b; y++) for (int x = x0; x <= x1; x++) {
        float px = x + .5f, py = y + .5f, v = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) * inv, u = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) * inv, s = 1 - u - v, e = -1e-5f; if (s < e || u < e || v < e) continue;
        long i = (long)y * w + x; float zz = s * q[0] + v * q[1] + u * q[2]; if (zz >= zb[i]) continue;
        if (al) { float U = (s * A[ux] + v * B[ux] + u * C[ux]) * aw - .5f, W = (1 - (s * A[ux+1] + v * B[ux+1] + u * C[ux+1])) * ah - .5f; int i0 = (int)floorf(U), j0 = (int)floorf(W); float fu = U - i0, fv = W - j0; i0 = i0 < 0 ? 0 : i0 > aw - 2 ? aw - 2 : i0; j0 = j0 < 0 ? 0 : j0 > ah - 2 ? ah - 2 : j0; const float *m = al + (long)j0 * aw + i0; float g = (m[0] * (1 - fu) + m[1] * fu) * (1 - fv) + (m[aw] * (1 - fu) + m[aw + 1] * fu) * fv; if (g < cut) continue; }
        zb[i] = zz; id[i] = (int)t; float *o = out + i * k; for (int j = 0; j < k; j++) o[j] = s * A[j] + v * B[j] + u * C[j]; } } } }
