// The sealed mechanism's own ray tracer and mesh prober, called from Python (solid.py compiles it with g++ on first use).
//   crossings(): how many triangle pairs of two meshes cut each other.   seen(): which triangles any eye could ever see.
//   render(): path tracing with area lights, GGX metal, texture, normal and metallic/smoothness maps.
#include <vector>
#include <array>
#include <cmath>
#include <algorithm>
#include <cstdint>
#include <thread>
#include <atomic>
#include <cstring>
using namespace std;
struct V { float x, y, z; V(float a = 0) : x(a), y(a), z(a) {} V(float a, float b, float c) : x(a), y(b), z(c) {} float operator[](int i) const { return (&x)[i]; } };
static V operator+(V a, V b) { return {a.x + b.x, a.y + b.y, a.z + b.z}; } static V operator-(V a, V b) { return {a.x - b.x, a.y - b.y, a.z - b.z}; } static V operator*(V a, V b) { return {a.x * b.x, a.y * b.y, a.z * b.z}; } static V operator*(V a, float s) { return {a.x * s, a.y * s, a.z * s}; }
static float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; } static V cross(V a, V b) { return {a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x}; } static V unit(V a) { return a * (1 / sqrtf(max(dot(a, a), 1e-20f))); }
static V vmin(V a, V b) { return {min(a.x, b.x), min(a.y, b.y), min(a.z, b.z)}; } static V vmax(V a, V b) { return {max(a.x, b.x), max(a.y, b.y), max(a.z, b.z)}; }
struct Node { V lo, hi; int a, n; };              // n > 0: a leaf of n triangles from a; else children a and a + 1
struct Tree {
    vector<V> p; vector<int> id; vector<Node> t;
    Tree(const float* f, int n) {
        p.resize(3 * n); memcpy((void*)p.data(), f, 36 * (size_t)n); id.resize(n); for (int i = 0; i < n; i++) id[i] = i; vector<V> lo(n), hi(n), c(n);
        for (int i = 0; i < n; i++) { lo[i] = vmin(p[3 * i], vmin(p[3 * i + 1], p[3 * i + 2])); hi[i] = vmax(p[3 * i], vmax(p[3 * i + 1], p[3 * i + 2])); c[i] = (lo[i] + hi[i]) * .5f; }
        t.reserve(2 * n + 2); t.push_back({}); vector<array<int, 3>> st{{0, 0, n}};
        while (!st.empty()) {
            auto [k, a, m] = st.back(); st.pop_back(); V L(1e9), H(-1e9), cl(1e9), ch(-1e9); for (int i = a; i < a + m; i++) { L = vmin(L, lo[id[i]]); H = vmax(H, hi[id[i]]); cl = vmin(cl, c[id[i]]); ch = vmax(ch, c[id[i]]); }
            t[k].lo = L; t[k].hi = H; t[k].a = a; t[k].n = m; if (m <= 3) continue;
            float best = 1e30; int bx = -1, bs = 0; const int B = 12;
            for (int x = 0; x < 3; x++) { float w = ch[x] - cl[x]; if (w < 1e-9) continue; V l[B], h[B]; int cnt[B] = {}; for (int i = 0; i < B; i++) l[i] = V(1e9), h[i] = V(-1e9);
                for (int i = a; i < a + m; i++) { int b = min(B - 1, int((c[id[i]][x] - cl[x]) / w * B)); cnt[b]++; l[b] = vmin(l[b], lo[id[i]]); h[b] = vmax(h[b], hi[id[i]]); }
                auto area = [](V l, V h) { V d = h - l; return d.x < 0 ? 0.f : d.x * d.y + d.y * d.z + d.z * d.x; };
                for (int s = 1; s < B; s++) { V l0(1e9), h0(-1e9), l1(1e9), h1(-1e9); int n0 = 0, n1 = 0; for (int i = 0; i < B; i++) if (i < s) l0 = vmin(l0, l[i]), h0 = vmax(h0, h[i]), n0 += cnt[i]; else l1 = vmin(l1, l[i]), h1 = vmax(h1, h[i]), n1 += cnt[i]; float q = area(l0, h0) * n0 + area(l1, h1) * n1; if (n0 && n1 && q < best) best = q, bx = x, bs = s; } }
            int mid; if (bx < 0) mid = a + m / 2; else { float w = ch[bx] - cl[bx]; mid = partition(id.begin() + a, id.begin() + a + m, [&](int i) { return min(B - 1, int((c[i][bx] - cl[bx]) / w * B)) < bs; }) - id.begin(); }
            int q = t.size(); t.push_back({}); t.push_back({}); t[k].a = q; t[k].n = 0; st.push_back({q, a, mid - a}); st.push_back({q + 1, mid, a + m - mid});
        }
        vector<V> r(3 * n); for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) r[3 * i + j] = p[3 * id[i] + j]; p.swap(r);
    }
    // Nearest hit within tmax (any = stop at the first). Returns the leaf index, or -1.
    int hit(V o, V d, float& tm, float& u, float& v, bool any = false) const {
        V inv(1 / d.x, 1 / d.y, 1 / d.z); int st[64], s = 0, got = -1; st[s++] = 0;
        auto box = [&](const Node& n) { float a = (n.lo.x - o.x) * inv.x, b = (n.hi.x - o.x) * inv.x, l = min(a, b), h = max(a, b); a = (n.lo.y - o.y) * inv.y; b = (n.hi.y - o.y) * inv.y; l = max(l, min(a, b)); h = min(h, max(a, b)); a = (n.lo.z - o.z) * inv.z; b = (n.hi.z - o.z) * inv.z; l = max(l, min(a, b)); h = min(h, max(a, b)); return h >= max(l, 0.f) && l < tm ? max(l, 0.f) : 1e30f; };
        while (s) { const Node& n = t[st[--s]];
            if (n.n) { for (int i = n.a; i < n.a + n.n; i++) { V a = p[3 * i], e = p[3 * i + 1] - a, f = p[3 * i + 2] - a, q = cross(d, f); float det = dot(e, q); if (fabsf(det) < 1e-14f) continue; float k = 1 / det; V w = o - a; float uu = dot(w, q) * k; if (uu < 0 || uu > 1) continue; V r = cross(w, e); float vv = dot(d, r) * k; if (vv < 0 || uu + vv > 1) continue; float tt = dot(f, r) * k; if (tt > 1e-6f && tt < tm) { tm = tt; u = uu; v = vv; got = i; if (any) return i; } } }
            else { float a = box(t[n.a]), b = box(t[n.a + 1]); int x = n.a, y = n.a + 1; if (a > b) swap(a, b), swap(x, y); if (b < 1e29f) st[s++] = y; if (a < 1e29f) st[s++] = x; } }
        return got; }
};
template <class F> static void spread(int n, F f) { atomic<int> k{0}; vector<thread> w; for (unsigned i = 0; i < max(1u, thread::hardware_concurrency()); i++) w.emplace_back([&] { for (int j; (j = k++) < n;) f(j); }); for (auto& t : w) t.join(); }
struct Rng { uint64_t s; float operator()() { s = s * 6364136223846793005ull + 1442695040888963407ull; uint32_t x = uint32_t(((s >> 18) ^ s) >> 27), r = s >> 59; x = (x >> r) | (x << ((32 - r) & 31)); return (x >> 8) * (1.f / 16777216); } };
static void basis(V n, V& a, V& b) { a = unit(fabsf(n.z) < .9f ? cross(V(0, 0, 1), n) : cross(V(1, 0, 0), n)); b = cross(n, a); }
static V around(V n, V l) { V a, b; basis(n, a, b); return a * l.x + b * l.y + n * l.z; }

static bool pierce(const V* s, const V* t) {       // does an edge of triangle s pass through triangle t
    double e[3], f[3], n[3]; for (int i = 0; i < 3; i++) e[i] = (double)t[1][i] - t[0][i], f[i] = (double)t[2][i] - t[0][i]; n[0] = e[1] * f[2] - e[2] * f[1]; n[1] = e[2] * f[0] - e[0] * f[2]; n[2] = e[0] * f[1] - e[1] * f[0]; double d[3];
    for (int k = 0; k < 3; k++) { d[k] = 0; for (int i = 0; i < 3; i++) d[k] += n[i] * ((double)s[k][i] - t[0][i]); }
    double nn = n[0] * n[0] + n[1] * n[1] + n[2] * n[2]; if (nn < 1e-24) return false;
    for (int k = 0; k < 3; k++) { int j = (k + 1) % 3; if ((d[k] > 0) == (d[j] > 0)) continue; double w = d[k] / (d[k] - d[j]), q[3]; for (int i = 0; i < 3; i++) q[i] = s[k][i] + w * ((double)s[j][i] - s[k][i]) - t[0][i];
        double c[3] = {q[1] * f[2] - q[2] * f[1], q[2] * f[0] - q[0] * f[2], q[0] * f[1] - q[1] * f[0]}, g[3] = {e[1] * q[2] - e[2] * q[1], e[2] * q[0] - e[0] * q[2], e[0] * q[1] - e[1] * q[0]}; double u = (c[0] * n[0] + c[1] * n[1] + c[2] * n[2]) / nn, v = (g[0] * n[0] + g[1] * n[1] + g[2] * n[2]) / nn; if (u >= 0 && v >= 0 && u + v <= 1) return true; }
    return false; }
extern "C" {
Tree* tree(const float* f, int n) { return new Tree(f, n); } void drop(Tree* t) { delete t; }
int crossings(Tree* A, Tree* B, const double* m) {  // m: 3x4, carries B's points into A's frame
    int n = B->p.size() / 3; atomic<int> c{0};
    for (int i = 0; i < n; i++) { V q[3], lo(1e9), hi(-1e9); for (int k = 0; k < 3; k++) { V p = B->p[3 * i + k]; float r[3]; for (int j = 0; j < 3; j++) r[j] = m[4 * j] * p.x + m[4 * j + 1] * p.y + m[4 * j + 2] * p.z + m[4 * j + 3]; q[k] = {r[0], r[1], r[2]}; lo = vmin(lo, q[k]); hi = vmax(hi, q[k]); }
        int st[64], s = 0; st[s++] = 0; while (s) { const Node& d = A->t[st[--s]]; if (d.lo.x > hi.x || d.lo.y > hi.y || d.lo.z > hi.z || d.hi.x < lo.x || d.hi.y < lo.y || d.hi.z < lo.z) continue; if (d.n) { for (int j = d.a; j < d.a + d.n; j++) if (pierce(q, &A->p[3 * j]) || pierce(&A->p[3 * j], q)) c++; } else st[s++] = d.a, st[s++] = d.a + 1; } }
    return c; }
void seen(const float* f, int n, int first, int count, int rays, uint8_t* out) {   // marks triangles first..first+count that some open line of sight above the floor reaches from their front
    Tree T(f, n); const V* P = (const V*)f;
    spread(count, [&](int k) { if (out[k]) return; const V* q = P + 3 * (first + k); V g = unit(cross(q[1] - q[0], q[2] - q[0])); Rng r{(uint64_t)k * 7919 + 13}; static const float W[7][3] = {{.34f, .33f, .33f}, {.9f, .05f, .05f}, {.05f, .9f, .05f}, {.05f, .05f, .9f}, {.48f, .48f, .04f}, {.48f, .04f, .48f}, {.04f, .48f, .48f}};
        for (int j = 0; j < rays; j++) for (auto& w : W) { V o = q[0] * w[0] + q[1] * w[1] + q[2] * w[2] + g * 2e-5f; float z = r(), a = 6.2831853f * r(), s = sqrtf(1 - z * z); V d = around(g, {s * cosf(a), s * sinf(a), z}); if (d.z < 0 && o.z - 3 * d.z * d.z < 0) {} float tm = d.z < -1e-6f ? o.z / -d.z : 1e9f, u, v; if (d.z < -1e-6f && tm * sqrtf(max(0.f, 1 - d.z * d.z)) < 1.2f) continue; if (T.hit(o, d, tm, u, v, true) < 0) { out[k] = 1; return; } } }); }
struct Mat { const uint8_t *c, *n, *m; int size; float metres; float tint[3]; float rough; int flat; };     // flat: plain tint, no maps
struct Light { float at[3], x[3], y[3], col[3]; };                                                            // a rectangle, x and y its half sides; shines along x cross y
static V sky(V d) { float h = d.z * .5f + .5f; V a(.055f, .06f, .07f), b(.42f, .46f, .52f); return a + (b - a) * (h * h); }
static float lin(uint8_t b) { static float T[256]; static bool k = [] { for (int i = 0; i < 256; i++) { float c = i / 255.f; T[i] = c <= .04045f ? c / 12.92f : powf((c + .055f) / 1.055f, 2.4f); } return true; }(); (void)k; return T[b]; }
static void sample(const uint8_t* t, int S, int ch, float u, float v, float* o, bool srgb) { u = (u - floorf(u)) * S - .5f; v = (1 - (v - floorf(v))) * S - .5f; int x = floorf(u), y = floorf(v); float a = u - x, b = v - y; for (int c = 0; c < ch; c++) { float s = 0; for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { uint8_t q = t[(((y + j + S) % S) * S + (x + i + S) % S) * ch + c]; s += (i ? a : 1 - a) * (j ? b : 1 - b) * (srgb ? lin(q) : q / 255.f); } o[c] = s; } }
// P, N: 9 floats a triangle; T: 6; M: a material each. cam: eye, right, up, forward (right and up scaled to the half picture at distance 1).
void render(const float* P, const float* N, const float* UV, const int* M, int n, const Mat* mats, const Light* L, int nl, const float* cam, int w, int h, int spp, float* out, float* alb, float* nor) {
    Tree T(P, n); const V *nn = (const V*)N, *C = (const V*)cam; const V floorc(.10f, .105f, .11f);
    spread(h, [&](int y) { for (int x = 0; x < w; x++) { Rng r{(uint64_t)(y * w + x) * 2654435761u + 77}; r(); V sum(0), A(0), Q(0);
        for (int s = 0; s < spp; s++) { float px = (x + r()) / w * 2 - 1, py = 1 - (y + r()) / h * 2; V o = C[0], d = unit(C[1] * px + C[2] * py + C[3]), thr(1), got(0); float lastpdf = -1;
            for (int b = 0; b < 5; b++) { float tm = 1e9, u, v; int i = T.hit(o, d, tm, u, v); bool fl = false; if (d.z < 0) { float tf = -o.z / d.z; if (tf > 1e-5f && tf < tm) tm = tf, fl = true, i = -1; }
                for (int k = 0; b && k < nl; k++) { V lx(L[k].x[0], L[k].x[1], L[k].x[2]), ly(L[k].y[0], L[k].y[1], L[k].y[2]), a(L[k].at[0], L[k].at[1], L[k].at[2]), g = unit(cross(lx, ly)); float c = -dot(d, g); if (c <= 1e-4f) continue; float tl = dot(a - o, g) / dot(d, g); if (tl < 1e-4f || tl > tm) continue; V q = o + d * tl - a; if (fabsf(dot(q, lx)) > dot(lx, lx) || fabsf(dot(q, ly)) > dot(ly, ly)) continue; float area = 4 * sqrtf(dot(lx, lx) * dot(ly, ly)), pl = tl * tl / (c * area), wt = lastpdf < 0 ? 1 : lastpdf * lastpdf / (lastpdf * lastpdf + pl * pl); got = got + thr * V(L[k].col[0], L[k].col[1], L[k].col[2]) * wt; }
                if (i < 0 && !fl) { got = got + thr * sky(d); if (!b) A = A + V(.5f); break; }
                V p = o + d * tm, ns, ng, base; float me = 0, ro = .9f;
                if (fl) { ns = ng = V(0, 0, 1); float e = min(1.f, sqrtf(p.x * p.x + p.y * p.y) / 9); base = floorc * (1 - .6f * e); }
                else { int t = T.id[i]; ng = unit(cross(T.p[3 * i + 1] - T.p[3 * i], T.p[3 * i + 2] - T.p[3 * i])); ns = unit(nn[3 * t] * (1 - u - v) + nn[3 * t + 1] * u + nn[3 * t + 2] * v); const Mat& m = mats[M[t]];
                    if (m.flat) { base = V(m.tint[0], m.tint[1], m.tint[2]); ro = m.rough; }
                    else { const float* q = UV + 6 * t; float tu = q[0] * (1 - u - v) + q[2] * u + q[4] * v, tv = q[1] * (1 - u - v) + q[3] * u + q[5] * v; float c[4]; sample(m.c, m.size, 3, tu, tv, c, true); base = V(c[0], c[1], c[2]); sample(m.m, m.size, 4, tu, tv, c, false); me = c[0]; ro = 1 - c[3]; sample(m.n, m.size, 3, tu, tv, c, false); c[0] = c[0] * 2 - 1; c[1] = c[1] * 2 - 1; c[2] = c[2] * 2 - 1;
                        V e1 = T.p[3 * i + 1] - T.p[3 * i], e2 = T.p[3 * i + 2] - T.p[3 * i]; float a1 = q[2] - q[0], b1 = q[3] - q[1], a2 = q[4] - q[0], b2 = q[5] - q[1], det = a1 * b2 - a2 * b1; if (fabsf(det) > 1e-12f) { V tg = (e1 * b2 - e2 * b1) * (1 / det); tg = unit(tg - ns * dot(ns, tg)); V bt = cross(ns, tg) * (det > 0 ? 1.f : -1.f); ns = unit(tg * c[0] + bt * c[1] + ns * c[2]); } } }
                if (dot(ng, d) > 0) ng = ng * -1, ns = ns * -1; V wo = d * -1; if (dot(ns, wo) < .02f) ns = unit(ns + wo * (.03f - dot(ns, wo)));
                if (!b) { A = A + (me > .3f ? base * .7f + V(.2f) : base); Q = Q + ns; }
                float al = max(ro * ro, .012f); V F0 = V(.04f) * (1 - me) + base * me, df = base * (1 - me); float ps = min(.95f, max(.2f, (F0.x + F0.y + F0.z) / 3 * 1.5f)); V po = p + ng * 1.5e-5f; float nv = max(dot(ns, wo), 1e-3f);
                auto f = [&](V wi, float& pdf) { float nl_ = dot(ns, wi); if (nl_ <= 0 || dot(ng, wi) <= 0) { pdf = 0; return V(0); } V H = unit(wi + wo); float nh = dot(ns, H), vh = max(dot(wo, H), 1e-4f), a2 = al * al, dd = nh * nh * (a2 - 1) + 1, D = a2 / (3.14159265f * dd * dd), g1 = 2 * nv / (nv + sqrtf(a2 + (1 - a2) * nv * nv)), g2 = 2 * nl_ / (nl_ + sqrtf(a2 + (1 - a2) * nl_ * nl_)), k = powf(1 - vh, 5); V Fr = F0 + (V(1) - F0) * k; pdf = ps * D * nh / (4 * vh) + (1 - ps) * nl_ / 3.14159265f; return Fr * (D * g1 * g2 / (4 * nv)) + df * (V(1) - Fr) * (nl_ / 3.14159265f); };
                for (int k = 0; k < nl; k++) { if (b && r() > .5f) continue; V lx(L[k].x[0], L[k].x[1], L[k].x[2]), ly(L[k].y[0], L[k].y[1], L[k].y[2]), a(L[k].at[0], L[k].at[1], L[k].at[2]), q = a + lx * (2 * r() - 1) + ly * (2 * r() - 1), g = unit(cross(lx, ly)), wi = q - po; float di = sqrtf(dot(wi, wi)); wi = wi * (1 / di); float c = -dot(wi, g); if (c <= 0) continue; float pb; V e = f(wi, pb); if (pb <= 0) continue; float td = di - 1e-4f, uu, vv; if (T.hit(po, wi, td, uu, vv, true) >= 0) continue; float area = 4 * sqrtf(dot(lx, lx) * dot(ly, ly)), pl = di * di / (c * area), wt = pl * pl / (pl * pl + pb * pb); V ad = thr * e * V(L[k].col[0], L[k].col[1], L[k].col[2]) * (wt / pl * (b ? 2 : 1)); float mx = max(ad.x, max(ad.y, ad.z)); if (mx > 12) ad = ad * (12 / mx); got = got + ad; }
                V wi; if (r() < ps) { float a = 6.2831853f * r(), z = r(), ct = sqrtf((1 - z) / (1 + (al * al - 1) * z)), st = sqrtf(max(0.f, 1 - ct * ct)); V H = around(ns, {st * cosf(a), st * sinf(a), ct}); wi = H * (2 * dot(wo, H)) - wo; } else { float a = 6.2831853f * r(), z = r(), st = sqrtf(z); wi = around(ns, {st * cosf(a), st * sinf(a), sqrtf(1 - z)}); }
                float pdf; V e = f(wi, pdf); if (pdf <= 1e-7f) break; thr = thr * e * (1 / pdf); lastpdf = pdf; float mx = max(thr.x, max(thr.y, thr.z)); if (mx < .02f) break; if (mx > 6) thr = thr * (6 / mx); if (b > 1) { float q = min(.95f, mx); if (r() > q) break; thr = thr * (1 / q); } o = po; d = wi; }
            sum = sum + got; }
        float k = 1.f / spp; int q = 3 * (y * w + x); for (int c = 0; c < 3; c++) out[q + c] = sum[c] * k, alb[q + c] = min(1.f, A[c] * k), nor[q + c] = Q[c] * k; } }); }
}
