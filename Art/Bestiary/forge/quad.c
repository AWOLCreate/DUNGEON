// A surface laid out again in squares whose edges run where they are told to: along a limb and round it, round an eye, round a mouth.
// First a cross is found for every point (four ways, a quarter turn apart) that agrees with its neighbours and with the guide; then a
// lattice that follows the crosses; its knots are the new corners. The old surface is shared out between the knots, and three shares that
// touch make a triangle: so the new skin is closed wherever the old one was. quad.py puts the triangles together in pairs.
//   gcc -O3 -march=native -ffast-math -fopenmp -shared -fPIC quad.c -o /tmp/bestiary_quad.so -lm        (quad.py does this)
#include <math.h>
#include <stdlib.h>
#include <string.h>
typedef float F3[3];
#define DOT(a,b) ((a)[0]*(b)[0]+(a)[1]*(b)[1]+(a)[2]*(b)[2])
static inline void cross(const float*a,const float*b,float*c){c[0]=a[1]*b[2]-a[2]*b[1];c[1]=a[2]*b[0]-a[0]*b[2];c[2]=a[0]*b[1]-a[1]*b[0];}
static inline float norm(float*a){float l=sqrtf(DOT(a,a));if(l>1e-20f){a[0]/=l;a[1]/=l;a[2]/=l;}return l;}
static inline void flat(float*q,const float*n){float d=DOT(q,n);for(int k=0;k<3;k++)q[k]-=d*n[k];if(norm(q)<1e-6f){float e[3]={fabsf(n[0])<.8f?1:0,fabsf(n[0])<.8f?0:1,0};d=DOT(e,n);for(int k=0;k<3;k++)q[k]=e[k]-d*n[k];norm(q);}}
typedef struct{int n;F3*v,*nn,*q,*o,*cq;float*a,*s,*cw;int*h,*nb;float*w;int*up;}Level;
typedef struct{float c;int a,b;}Pair;
static int pcmp(const void*x,const void*y){float a=((Pair*)x)->c,b=((Pair*)y)->c;return a>b?-1:a<b;}
typedef struct{int a,b;float w;}Arc;
static int acmp(const void*x,const void*y){const Arc*a=x,*b=y;return a->a!=b->a?(a->a<b->a?-1:1):a->b<b->b?-1:a->b>b->b;}
static void arcs(Level*L,Arc*e,long m){
    qsort(e,m,sizeof(Arc),acmp);long o=0;for(long i=0;i<m;i++){if(o && e[o-1].a==e[i].a && e[o-1].b==e[i].b)e[o-1].w+=e[i].w;else e[o++]=e[i];}
    L->h=calloc(L->n+1,sizeof(int));L->nb=malloc(sizeof(int)*(o+1));L->w=malloc(sizeof(float)*(o+1));for(long i=0;i<o;i++){L->h[e[i].a+1]++;L->nb[i]=e[i].b;L->w[i]=e[i].w;}for(int i=0;i<L->n;i++)L->h[i+1]+=L->h[i];}
static void room(Level*L,int n){L->n=n;L->v=calloc(n,12);L->nn=calloc(n,12);L->q=calloc(n,12);L->o=calloc(n,12);L->cq=calloc(n,12);L->a=calloc(n,4);L->s=calloc(n,4);L->cw=calloc(n,4);L->up=0;}
static void gone(Level*L){free(L->v);free(L->nn);free(L->q);free(L->o);free(L->cq);free(L->a);free(L->s);free(L->cw);free(L->h);free(L->nb);free(L->w);free(L->up);}
static void coarser(Level*L,Level*M){
    int n=L->n;long m=L->h[n];Pair*p=malloc(sizeof(Pair)*(m/2+1));long k=0;
    for(int i=0;i<n;i++)for(int e=L->h[i];e<L->h[i+1];e++){int j=L->nb[e];if(j>i){float r=L->a[i]/L->a[j];if(r>1)r=1/r;p[k].c=DOT(L->nn[i],L->nn[j])*r;p[k].a=i;p[k++].b=j;}}
    qsort(p,k,sizeof(Pair),pcmp);L->up=malloc(sizeof(int)*n);for(int i=0;i<n;i++)L->up[i]=-1;int c=0;
    for(long i=0;i<k;i++)if(p[i].c>0 && L->up[p[i].a]<0 && L->up[p[i].b]<0)L->up[p[i].a]=L->up[p[i].b]=c++;
    for(int i=0;i<n;i++)if(L->up[i]<0)L->up[i]=c++;free(p);room(M,c);
    for(int i=0;i<n;i++){int j=L->up[i];float a=L->a[i];M->a[j]+=a;M->s[j]+=a*L->s[i];for(int z=0;z<3;z++){M->v[j][z]+=a*L->v[i][z];M->nn[j][z]+=a*L->nn[i][z];}
        if(L->cw[i]>M->cw[j]){M->cw[j]=L->cw[i];memcpy(M->cq[j],L->cq[i],12);}}
    for(int j=0;j<c;j++){for(int z=0;z<3;z++)M->v[j][z]/=M->a[j];M->s[j]/=M->a[j];norm(M->nn[j]);flat(M->cq[j],M->nn[j]);}
    Arc*e=malloc(sizeof(Arc)*(m+1));long u=0;for(int i=0;i<n;i++)for(int x=L->h[i];x<L->h[i+1];x++){int a=L->up[i],b=L->up[L->nb[x]];if(a!=b){e[u].a=a;e[u].b=b;e[u++].w=L->w[x];}}
    arcs(M,e,u);free(e);}
// Of the four ways of each cross, the two that agree best.
static inline void agree(const float*q0,const float*n0,const float*q1,const float*n1,float*a,float*b){
    float t0[3],t1[3];cross(n0,q0,t0);cross(n1,q1,t1);const float*A[2]={q0,t0},*B[2]={q1,t1};float best=-1;int x=0,y=0;float sg=1;
    for(int i=0;i<2;i++)for(int j=0;j<2;j++){float d=DOT(A[i],B[j]);if(fabsf(d)>best){best=fabsf(d);x=i;y=j;sg=d<0?-1:1;}}
    for(int k=0;k<3;k++){float u=A[x][k],v=B[y][k]*sg;a[k]=u;b[k]=v;}}
static void turnq(Level*L,int sweeps){
    for(int s=0;s<sweeps;s++)for(int i=0;i<L->n;i++){
        float*n=L->nn[i],sum[3],W=0;memcpy(sum,L->q[i],12);
        for(int e=L->h[i];e<L->h[i+1];e++){int j=L->nb[e];float w=L->w[e],a[3],b[3];agree(sum,n,L->q[j],L->nn[j],a,b);for(int k=0;k<3;k++)sum[k]=a[k]*W+b[k]*w;W+=w;flat(sum,n);}
        if(L->cw[i]>0){float a[3],b[3],c=L->cw[i];agree(sum,n,L->cq[i],n,a,b);for(int k=0;k<3;k++)sum[k]=a[k]*(1-c)+b[k]*c;flat(sum,n);}
        memcpy(L->q[i],sum,12);}}
static inline void between(const float*p0,const float*n0,const float*p1,const float*n1,float*m){
    float a=DOT(n0,p0),b=DOT(n0,p1),c=DOT(n1,p0),d=DOT(n1,p1),k=DOT(n0,n1),z=1/(1-k*k+1e-4f),x=2*(b-a-k*(c-d))*z,y=2*(c-d-k*(b-a))*z;for(int i=0;i<3;i++)m[i]=.5f*(p0[i]+p1[i])-.25f*(n0[i]*x+n1[i]*y);}
static inline void near4(const float*p0,const float*n0,const float*q0,const float*o0,float s0,const float*p1,const float*n1,const float*q1,const float*o1,float s1,float*a,float*b){
    float t0[3],t1[3],m[3],c0[3],c1[3];cross(n0,q0,t0);cross(n1,q1,t1);between(p0,n0,p1,n1,m);
    float d0[3]={m[0]-o0[0],m[1]-o0[1],m[2]-o0[2]},d1[3]={m[0]-o1[0],m[1]-o1[1],m[2]-o1[2]};float u=floorf(DOT(q0,d0)/s0)*s0,v=floorf(DOT(t0,d0)/s0)*s0,x=floorf(DOT(q1,d1)/s1)*s1,y=floorf(DOT(t1,d1)/s1)*s1;
    for(int k=0;k<3;k++){c0[k]=o0[k]+q0[k]*u+t0[k]*v;c1[k]=o1[k]+q1[k]*x+t1[k]*y;}
    float best=1e30f;int I=0,J=0;for(int i=0;i<4;i++){float g[3];for(int k=0;k<3;k++)g[k]=c0[k]+(i&1)*s0*q0[k]+(i>>1)*s0*t0[k];for(int j=0;j<4;j++){float c=0;for(int k=0;k<3;k++){float h=g[k]-(c1[k]+(j&1)*s1*q1[k]+(j>>1)*s1*t1[k]);c+=h*h;}if(c<best){best=c;I=i;J=j;}}}
    for(int k=0;k<3;k++){a[k]=c0[k]+(I&1)*s0*q0[k]+(I>>1)*s0*t0[k];b[k]=c1[k]+(J&1)*s1*q1[k]+(J>>1)*s1*t1[k];}}
static void turno(Level*L,int sweeps){
    for(int s=0;s<sweeps;s++)for(int i=0;i<L->n;i++){
        float*n=L->nn[i],*v=L->v[i],*q=L->q[i],sum[3],W=0,z=L->s[i];memcpy(sum,L->o[i],12);
        for(int e=L->h[i];e<L->h[i+1];e++){int j=L->nb[e];float w=L->w[e],a[3],b[3];near4(v,n,q,sum,z,L->v[j],L->nn[j],L->q[j],L->o[j],L->s[j],a,b);W+=w;float r=w/W;for(int k=0;k<3;k++)sum[k]=a[k]*(1-r)+b[k]*r;float d=0;for(int k=0;k<3;k++)d+=n[k]*(sum[k]-v[k]);for(int k=0;k<3;k++)sum[k]-=n[k]*d;}
        float t[3],d[3];cross(n,q,t);for(int k=0;k<3;k++)d[k]=v[k]-sum[k];float x=roundf(DOT(q,d)/z)*z,y=roundf(DOT(t,d)/z)*z;for(int k=0;k<3;k++)L->o[i][k]=sum[k]+q[k]*x+t[k]*y;}}
// v, n: the old surface; s: how long an edge is to be there; cq, cw: the guide and how strictly it holds. Out: q (a way of the cross) and o (the nearest knot).
void crosses(const float*v,const float*n,const float*s,const float*cq,const float*cw,int nv,const int*f,long nf,int sweeps,float*q,float*o){
    Level L[40];int k=0;room(L,nv);memcpy(L->v,v,12L*nv);memcpy(L->nn,n,12L*nv);memcpy(L->s,s,4L*nv);memcpy(L->cq,cq,12L*nv);memcpy(L->cw,cw,4L*nv);
    for(int i=0;i<nv;i++){L->a[i]=1e-12f;norm(L->nn[i]);flat(L->cq[i],L->nn[i]);}
    Arc*e=malloc(sizeof(Arc)*nf*6);for(long i=0;i<nf;i++){const int*t=f+3*i;float a[3],b[3],c[3];for(int z=0;z<3;z++){a[z]=v[3*t[1]+z]-v[3*t[0]+z];b[z]=v[3*t[2]+z]-v[3*t[0]+z];}cross(a,b,c);float A=sqrtf(DOT(c,c))/6;for(int z=0;z<3;z++){L->a[t[z]]+=A;e[6*i+2*z]=(Arc){t[z],t[(z+1)%3],.5f};e[6*i+2*z+1]=(Arc){t[(z+1)%3],t[z],.5f};}}
    arcs(L,e,nf*6);free(e);
    while(k<38 && L[k].n>60){coarser(L+k,L+k+1);k++;if(L[k].n>L[k-1].n*.97){break;}}
    unsigned r=7;for(int i=0;i<L[k].n;i++){if(L[k].cw[i]>0)memcpy(L[k].q[i],L[k].cq[i],12);else for(int z=0;z<3;z++){r=r*1664525u+1013904223u;L[k].q[i][z]=(r>>8)/8388608.f-1;}flat(L[k].q[i],L[k].nn[i]);}
    for(int l=k;l>=0;l--){turnq(L+l,sweeps);if(l)for(int i=0;i<L[l-1].n;i++){memcpy(L[l-1].q[i],L[l].q[L[l-1].up[i]],12);flat(L[l-1].q[i],L[l-1].nn[i]);}}
    for(int i=0;i<L[k].n;i++)memcpy(L[k].o[i],L[k].v[i],12);
    for(int l=k;l>=0;l--){turno(L+l,sweeps);if(l)for(int i=0;i<L[l-1].n;i++){float*p=L[l-1].o[i],*w=L[l-1].v[i],*m=L[l-1].nn[i];memcpy(p,L[l].o[L[l-1].up[i]],12);float d=0;for(int z=0;z<3;z++)d+=m[z]*(p[z]-w[z]);for(int z=0;z<3;z++)p[z]-=d*m[z];}}
    memcpy(q,L->q,12L*nv);memcpy(o,L->o,12L*nv);for(int l=0;l<=k;l++)gone(L+l);}
// Knots: the lattice places best agreed on, no two of one side of the skin nearer than `apart` edges. Returns how many; at: the old point each stands on.
typedef struct{int x,y,z,i;}Cell;
int knots(const float*v,const float*n,const float*s,const float*o,int nv,float apart,const int*order,int*at){
    float big=0;for(int i=0;i<nv;i++)if(s[i]>big)big=s[i];float g=big*apart;int H=1<<20;int*head=malloc(sizeof(int)*H),*next=malloc(sizeof(int)*nv);for(int i=0;i<H;i++)head[i]=-1;int c=0;
    #define HASH(x,y,z) (((unsigned)(x)*73856093u^(unsigned)(y)*19349663u^(unsigned)(z)*83492791u)&(H-1))
    for(int u=0;u<nv;u++){int i=order[u];const float*p=o+3*i;int X=(int)floorf(p[0]/g),Y=(int)floorf(p[1]/g),Z=(int)floorf(p[2]/g),bad=0;
        for(int a=-1;a<=1 && !bad;a++)for(int b=-1;b<=1 && !bad;b++)for(int d=-1;d<=1 && !bad;d++)for(int j=head[HASH(X+a,Y+b,Z+d)];j>=0;j=next[j]){int k=at[j];const float*r=o+3*k;float x=p[0]-r[0],y=p[1]-r[1],z=p[2]-r[2],m=apart*(s[i]<s[k]?s[i]:s[k]);if(x*x+y*y+z*z<m*m && DOT(n+3*i,n+3*k)>.1f){bad=1;break;}}
        if(bad)continue;int h=HASH(X,Y,Z);at[c]=i;next[c]=head[h];head[h]=c++;}
    free(head);free(next);return c;}
// Every old point goes to the knot it is squarest to, and only through its neighbours, so a share is always one patch.
typedef struct{float d;int i,l;}Item;
static void push(Item**h,long*n,long*cap,Item x){if(*n==*cap){*cap*=2;*h=realloc(*h,sizeof(Item)**cap);}long i=(*n)++;Item*a=*h;while(i && a[(i-1)/2].d>x.d){a[i]=a[(i-1)/2];i=(i-1)/2;}a[i]=x;}
static Item pop(Item*a,long*n){Item r=a[0],x=a[--(*n)];long i=0;while(1){long c=2*i+1;if(c>=*n)break;if(c+1<*n && a[c+1].d<a[c].d)c++;if(a[c].d>=x.d)break;a[i]=a[c];i=c;}a[i]=x;return r;}
void shares(const float*v,const float*n,const float*q,const float*s,int nv,const int*h,const int*nb,const float*c,const int*at,int nc,int*label){
    for(int i=0;i<nv;i++)label[i]=-1;long m=0,cap=1<<16;Item*heap=malloc(sizeof(Item)*cap);for(int k=0;k<nc;k++)push(&heap,&m,&cap,(Item){-1,at[k],k});
    while(m){Item x=pop(heap,&m);if(label[x.i]>=0)continue;label[x.i]=x.l;const float*C=c+3*x.l;int a=at[x.l];float t[3];cross(n+3*a,q+3*a,t);
        for(int e=h[x.i];e<h[x.i+1];e++){int j=nb[e];if(label[j]>=0)continue;float d[3];for(int k=0;k<3;k++)d[k]=v[3*j+k]-C[k];float u=fabsf(DOT(d,q+3*a)),w=fabsf(DOT(d,t)),z=fabsf(DOT(d,n+3*a)),b=u>w?u:w;b=(b+.12f*(u+w)+.5f*z)/s[a];push(&heap,&m,&cap,(Item){b>x.d?b:x.d+1e-6f,j,x.l});}}
    free(heap);}
