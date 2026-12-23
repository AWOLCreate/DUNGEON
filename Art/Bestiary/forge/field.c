// Signed distance fields for sculpting, and the two mesh jobs numpy is too slow for (level-of-detail thinning, weight spreading).
//   gcc -O3 -march=native -ffast-math -fopenmp -shared -fPIC field.c -o /tmp/bestiary_field.so -lm        (forge.py does this)
#include <math.h>
#include <stdlib.h>
#include <string.h>
#define MX(a,b) ((a)>(b)?(a):(b))
#define MN(a,b) ((a)<(b)?(a):(b))
// kind 0: a tapering limb of elliptical section from a to b (w across, t through, at either end). 1: ellipsoid. 2: rounded box. 3: ring. 4: half space (solid below).
typedef struct { int kind, group; float a[3], b[3]; float wa, ta, wb, tb; float u[3], v[3], n[3]; float r[4]; } Prim;
// op 0 add, 1 cut, 2 keep, 3 press in along the surface (negative: raise). k: width of the soft join, or of the pressed line.
typedef struct { int op, first, count; float k, deep; float lo[3], hi[3]; } Group;
static inline float ell(float x,float y,float z,float w,float t,float m){
    float p=x/w,q=y/t,r=z/m,k0=sqrtf(p*p+q*q+r*r);p/=w;q/=t;r/=m;float k1=sqrtf(p*p+q*q+r*r);
    return k1<1e-9f?-MN(w,MN(t,m)):k0*(k0-1)/k1;}
static inline float prim(const Prim*p,const float*x){
    float d0=x[0]-p->a[0],d1=x[1]-p->a[1],d2=x[2]-p->a[2];
    if(p->kind==0){
        float e0=p->b[0]-p->a[0],e1=p->b[1]-p->a[1],e2=p->b[2]-p->a[2],l=e0*e0+e1*e1+e2*e2+1e-12f,s=(d0*e0+d1*e1+d2*e2)/l;s=MX(0,MN(1,s));
        d0-=s*e0;d1-=s*e1;d2-=s*e2;float w=p->wa+(p->wb-p->wa)*s,t=p->ta+(p->tb-p->ta)*s;
        return ell(d0*p->u[0]+d1*p->u[1]+d2*p->u[2],d0*p->v[0]+d1*p->v[1]+d2*p->v[2],d0*p->n[0]+d1*p->n[1]+d2*p->n[2],w,t,MN(w,t));}
    float o0=d0*p->u[0]+d1*p->u[1]+d2*p->u[2],o1=d0*p->v[0]+d1*p->v[1]+d2*p->v[2],o2=d0*p->n[0]+d1*p->n[1]+d2*p->n[2];
    if(p->kind==1)return ell(o0,o1,o2,p->r[0],p->r[1],p->r[2]);
    if(p->kind==2){float q0=fabsf(o0)-p->r[0]+p->r[3],q1=fabsf(o1)-p->r[1]+p->r[3],q2=fabsf(o2)-p->r[2]+p->r[3],a=MX(q0,0),b=MX(q1,0),c=MX(q2,0);return sqrtf(a*a+b*b+c*c)+MN(MX(q0,MX(q1,q2)),0)-p->r[3];}
    if(p->kind==3){float d=sqrtf(o0*o0+o1*o1)-p->r[0];return sqrtf(d*d+o2*o2)-p->r[1];}
    return o2;}
static inline float smin(float a,float b,float k){if(k<=0)return MN(a,b);float h=MX(k-fabsf(a-b),0)/k;return MN(a,b)-h*h*h*k*(1/6.f);}
static inline float join(float d,float e,const Group*g){
    if(g->op==0)return smin(d,e,g->k);
    if(g->op==1)return -smin(-d,e,g->k);
    if(g->op==2)return -smin(-d,-e,g->k);
    float t=MX(0,1-MX(e,0)/g->k);t=t*t*(3-2*t);return d+g->deep*t;}
static inline float whole(const Prim*ps,const Group*g,const float*x){float e=1e9f;for(int i=0;i<g->count;i++){float q=prim(ps+g->first+i,x);e=MN(e,q);}return e;}
static inline float boxd(const Group*g,const float*x){float s=0;for(int i=0;i<3;i++){float q=MX(MX(g->lo[i]-x[i],x[i]-g->hi[i]),0);s+=q*q;}return sqrtf(s);}
void field(const Prim*ps,const Group*gs,int n,const float*org,float step,const int*dim,float*out){
    const int B=8;int bx=(dim[0]+B-1)/B,by=(dim[1]+B-1)/B,bz=(dim[2]+B-1)/B;float half=step*(B-1)*.5f,diag=half*1.7321f;
    #pragma omp parallel for schedule(dynamic,4) collapse(2)
    for(int i=0;i<bx;i++)for(int j=0;j<by;j++){
        int*keep=malloc(sizeof(int)*n);float*dc=malloc(sizeof(float)*n);
        for(int l=0;l<bz;l++){
            float c[3]={org[0]+(i*B)*step+half,org[1]+(j*B)*step+half,org[2]+(l*B)*step+half};float d=1e9f,near=1e9f;
            for(int m=0;m<n;m++){float q=boxd(gs+m,c);dc[m]=q>.35f+gs[m].k?q:whole(ps,gs+m,c);if(gs[m].op==2)dc[m]=whole(ps,gs+m,c);if(gs[m].op==0)near=MN(near,dc[m]);d=join(d,dc[m],gs+m);}
            int x1=MN((i+1)*B,dim[0]),y1=MN((j+1)*B,dim[1]),z1=MN((l+1)*B,dim[2]);
            if(fabsf(d)>diag*3.2f+.03f){for(int x=i*B;x<x1;x++)for(int y=j*B;y<y1;y++)for(int z=l*B;z<z1;z++)out[(x*(long)dim[1]+y)*dim[2]+z]=d;continue;}
            int q=0;for(int m=0;m<n;m++){float r=diag*3+gs[m].k*1.5f;int o=gs[m].op;if(o==0?dc[m]<near+r+diag*3:o==3?dc[m]<gs[m].k+diag*3:o==1?dc[m]<r+diag:1)keep[q++]=m;}
            for(int x=i*B;x<x1;x++)for(int y=j*B;y<y1;y++)for(int z=l*B;z<z1;z++){float v[3]={org[0]+x*step,org[1]+y*step,org[2]+z*step},e=1e9f;for(int m=0;m<q;m++)e=join(e,whole(ps,gs+keep[m],v),gs+keep[m]);out[(x*(long)dim[1]+y)*dim[2]+z]=e;}}
        free(keep);free(dc);}}
void at(const Prim*ps,const Group*gs,int n,const float*x,long m,float*out){
    #pragma omp parallel for
    for(long i=0;i<m;i++){float d=1e9f;for(int g=0;g<n;g++)d=join(d,whole(ps,gs+g,x+3*i),gs+g);out[i]=d;}}
// For every point, how far each bone's own shapes are (groups are told apart by bone[]).
void owners(const Prim*ps,const Group*gs,int n,const int*bone,int bones,const float*x,long m,float*out){
    #pragma omp parallel for
    for(long i=0;i<m;i++){float*o=out+i*bones;for(int b=0;b<bones;b++)o[b]=1e3f;for(int g=0;g<n;g++)if(gs[g].op==0 && bone[g]>=0){float e=whole(ps,gs+g,x+3*i);o[bone[g]]=MN(o[bone[g]],e);}}}

// ---- Thinning: half-edge collapses only, so what is left is a subset of the points and keeps its texture places, normals and weights ----
typedef struct { double c; int a,b; unsigned sa,sb; } Edge;
static void quad(double*Q,const double*n,double d,double w){int k=0;double p[4]={n[0],n[1],n[2],d};for(int i=0;i<4;i++)for(int j=i;j<4;j++)Q[k++]+=w*p[i]*p[j];}
static double qv(const double*Q,const float*p){double x=p[0],y=p[1],z=p[2];return Q[0]*x*x+2*Q[1]*x*y+2*Q[2]*x*z+2*Q[3]*x+Q[4]*y*y+2*Q[5]*y*z+2*Q[6]*y+Q[7]*z*z+2*Q[8]*z+Q[9];}
static void tn(const float*a,const float*b,const float*c,double*n){double u[3],v[3];for(int i=0;i<3;i++){u[i]=b[i]-a[i];v[i]=c[i]-a[i];}n[0]=u[1]*v[2]-u[2]*v[1];n[1]=u[2]*v[0]-u[0]*v[2];n[2]=u[0]*v[1]-u[1]*v[0];}
static int cmp(const void*a,const void*b){double x=((Edge*)a)->c,y=((Edge*)b)->c;return x<y?-1:x>y;}
// f: places; w: which copy of the place each corner uses (a seam has two). A seam may shorten along itself, never tear. lock: 1 a point that must stay. Returns how many triangles are left; f is rewritten.
long thin(const float*v,long nv,int*f,int*w,long nf,const unsigned char*lock,const float*guard,long want,float turn){
    double*Q=calloc(nv*10,sizeof(double));long left=nf;char*dead=calloc(nf,1);
    for(long i=0;i<nf;i++){int*t=f+3*i;double n[3];tn(v+3*t[0],v+3*t[1],v+3*t[2],n);double l=sqrt(n[0]*n[0]+n[1]*n[1]+n[2]*n[2])+1e-20;for(int k=0;k<3;k++)n[k]/=l;double d=-(n[0]*v[3*t[0]]+n[1]*v[3*t[0]+1]+n[2]*v[3*t[0]+2]);for(int k=0;k<3;k++)quad(Q+10*t[k],n,d,l*.5);}
    int*head=malloc(sizeof(int)*nv),*next=malloc(sizeof(int)*nf*3);char*moved=malloc(nv);Edge*es=malloc(sizeof(Edge)*nf*6);
    for(int round=0;round<60 && left>want;round++){
        for(long i=0;i<nv;i++)head[i]=-1;memset(moved,0,nv);
        for(long i=0;i<nf;i++)if(!dead[i])for(int k=0;k<3;k++){int p=f[3*i+k];next[3*i+k]=head[p];head[p]=(int)(3*i+k);}
        long ne=0;for(long i=0;i<nf;i++)if(!dead[i])for(int k=0;k<3;k++){int a=f[3*i+k],b=f[3*i+(k+1)%3];for(int s=0;s<2;s++){int p=s?b:a,q=s?a:b;if(lock[p])continue;double S[10];for(int z=0;z<10;z++)S[z]=Q[10*p+z]+Q[10*q+z];double l=0;for(int z=0;z<3;z++){double e=v[3*p+z]-v[3*q+z];l+=e*e;}es[ne].c=(qv(S,v+3*q)+l*1e-7)*guard[p];es[ne].a=p;es[ne].b=q;ne++;}}
        if(!ne)break;qsort(es,ne,sizeof(Edge),cmp);long did=0,limit=MX(1,ne/12);
        for(long e=0;e<limit && left>want;e++){int p=es[e].a,q=es[e].b;if(moved[p]||moved[q])continue;
            // Nothing may turn over, and the two may share only the faces between them.
            int bad=0,shared=0;for(int h=head[p];h>=0 && !bad;h=next[h]){long t=h/3;int*T=f+3*t;int has=T[0]==q||T[1]==q||T[2]==q;if(moved[T[0]]||moved[T[1]]||moved[T[2]]){bad=1;break;}if(has){shared++;continue;}
                double n0[3],n1[3];tn(v+3*T[0],v+3*T[1],v+3*T[2],n0);const float*P[3];for(int k=0;k<3;k++)P[k]=v+3*(T[k]==p?q:T[k]);tn(P[0],P[1],P[2],n1);double dt=n0[0]*n1[0]+n0[1]*n1[1]+n0[2]*n1[2],l0=sqrt(n0[0]*n0[0]+n0[1]*n0[1]+n0[2]*n0[2]),l1=sqrt(n1[0]*n1[0]+n1[1]*n1[1]+n1[2]*n1[2]);if(dt<turn*l0*l1||l1<1e-12)bad=1;}
            if(bad||!shared)continue;
            int from[8],to[8],pairs=0;for(int h=head[p];h>=0;h=next[h]){long t=h/3;for(int k=1;k<3;k++){int c=(h%3+k)%3;if(f[3*t+c]==q){int a=w[h],z=0;for(;z<pairs;z++)if(from[z]==a)break;if(z==pairs){if(pairs==8){bad=1;break;}from[pairs]=a;to[pairs++]=w[3*t+c];}else if(to[z]!=w[3*t+c])bad=1;}}}
            for(int h=head[p];h>=0 && !bad;h=next[h]){int z=0;for(;z<pairs;z++)if(from[z]==w[h])break;if(z==pairs)bad=1;}
            if(bad)continue;
            int common=0;for(int h=head[p];h>=0;h=next[h])for(int k=1;k<3;k++){int o=f[(h/3)*3+(h%3+k)%3];if(o==q)continue;for(int g=head[q];g>=0;g=next[g]){int*T=f+3*(g/3);if(T[0]==o||T[1]==o||T[2]==o){common++;break;}}}
            if(common>shared*2)continue;
            for(int h=head[p];h>=0;h=next[h]){long t=h/3;int*T=f+3*t;if(T[0]==q||T[1]==q||T[2]==q){dead[t]=1;left--;}else{T[h%3]=q;for(int z=0;z<pairs;z++)if(from[z]==w[h]){w[h]=to[z];break;}}moved[T[0]]=moved[T[1]]=moved[T[2]]=1;}
            for(int z=0;z<10;z++)Q[10*q+z]+=Q[10*p+z];moved[p]=moved[q]=1;did++;}
        if(!did)break;}
    long o=0;for(long i=0;i<nf;i++)if(!dead[i]){for(int k=0;k<3;k++){f[3*o+k]=f[3*i+k];w[3*o+k]=w[3*i+k];}o++;}
    free(Q);free(dead);free(head);free(next);free(moved);free(es);return o;}
