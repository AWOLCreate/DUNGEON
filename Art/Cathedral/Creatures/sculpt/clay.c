// Clay: signed distances blended like clay, sampled on a grid block by block, and the noises that roughen what comes out.
//   gcc -O3 -march=native -ffast-math -fopenmp -shared -fPIC clay.c -o /tmp/clay.so -lm      (clay.py does this)
#include <math.h>
#include <stdlib.h>
#include <string.h>
typedef struct { int kind, op; float k; float a[3], b[3], r[4], q[4]; } Prim;   // q: world to local
static inline float mx(float a,float b){return a>b?a:b;} static inline float mn(float a,float b){return a<b?a:b;}
static inline void turn(const float*q,const float*v,float*o){ // rotate v by quaternion (w,x,y,z)
    float tx=2*(q[2]*v[2]-q[3]*v[1]),ty=2*(q[3]*v[0]-q[1]*v[2]),tz=2*(q[1]*v[1]-q[2]*v[0]);
    o[0]=v[0]+q[0]*tx+q[2]*tz-q[3]*ty;o[1]=v[1]+q[0]*ty+q[3]*tx-q[1]*tz;o[2]=v[2]+q[0]*tz+q[1]*ty-q[2]*tx;}
static float one(const Prim*p,const float*x){
    float v[3]={x[0]-p->a[0],x[1]-p->a[1],x[2]-p->a[2]};
    if(p->kind==1){ // round cone from a to b
        float ba[3]={p->b[0]-p->a[0],p->b[1]-p->a[1],p->b[2]-p->a[2]};float l2=ba[0]*ba[0]+ba[1]*ba[1]+ba[2]*ba[2]+1e-12f,rr=p->r[0]-p->r[1],a2=l2-rr*rr,il2=1/l2;
        float y=v[0]*ba[0]+v[1]*ba[1]+v[2]*ba[2],z=y-l2;float w[3]={v[0]*l2-ba[0]*y,v[1]*l2-ba[1]*y,v[2]*l2-ba[2]*y};float x2=w[0]*w[0]+w[1]*w[1]+w[2]*w[2],y2=y*y*l2,z2=z*z*l2,k=(rr>0?1:-1)*rr*rr*x2;
        if((z>0?1:-1)*a2*z2>k)return sqrtf(x2+z2)*il2-p->r[1];
        if((y>0?1:-1)*a2*y2<k)return sqrtf(x2+y2)*il2-p->r[0];
        return (sqrtf(x2*mx(a2,0)*il2)+y*rr)*il2-p->r[0];}
    float o[3];turn(p->q,v,o);
    if(p->kind==0){float k0=sqrtf((o[0]/p->r[0])*(o[0]/p->r[0])+(o[1]/p->r[1])*(o[1]/p->r[1])+(o[2]/p->r[2])*(o[2]/p->r[2]));
        float a=o[0]/(p->r[0]*p->r[0]),b=o[1]/(p->r[1]*p->r[1]),c=o[2]/(p->r[2]*p->r[2]),k1=sqrtf(a*a+b*b+c*c);return k1<1e-9f?-mn(p->r[0],mn(p->r[1],p->r[2])):k0*(k0-1)/k1;}
    if(p->kind==2){float q0=fabsf(o[0])-p->r[0]+p->r[3],q1=fabsf(o[1])-p->r[1]+p->r[3],q2=fabsf(o[2])-p->r[2]+p->r[3];float a=mx(q0,0),b=mx(q1,0),c=mx(q2,0);return sqrtf(a*a+b*b+c*c)+mn(mx(q0,mx(q1,q2)),0)-p->r[3];}
    if(p->kind==3){float d=sqrtf(o[0]*o[0]+o[1]*o[1])-p->r[0];return sqrtf(d*d+o[2]*o[2])-p->r[1];}
    if(p->kind==4)return o[2];   // half space: solid below its plane
    return 1e9f;}
static inline float join(float d,float e,const Prim*p){
    float k=p->k;
    if(p->op==0){if(k<=0)return mn(d,e);float h=mx(k-fabsf(d-e),0)/k;return mn(d,e)-h*h*h*k*(1/6.f);}
    if(p->op==1){e=-e;if(k<=0)return mx(d,e);float h=mx(k-fabsf(d-e),0)/k;return mx(d,e)+h*h*h*k*(1/6.f);}
    if(p->op==2){if(k<=0)return mx(d,e);float h=mx(k-fabsf(d-e),0)/k;return mx(d,e)+h*h*h*k*(1/6.f);}
    // op 3: a groove or a rib laid along the surface: r[3] deep (negative: raised), as wide as the shape
    {float t=mx(0,1-mx(e,0)/k);t=t*t*(3-2*t);return d+p->r[3]*t;}}
void field(const Prim*ps,int n,const float*org,float step,const int*dim,float*out){
    const int B=8;int bx=(dim[0]+B-1)/B,by=(dim[1]+B-1)/B,bz=(dim[2]+B-1)/B;float half=step*B*.5f,diag=half*1.7321f;
    #pragma omp parallel for schedule(dynamic,4) collapse(2)
    for(int i=0;i<bx;i++)for(int j=0;j<by;j++){
        int*keep=malloc(sizeof(int)*n);float*dc=malloc(sizeof(float)*n);
        for(int l=0;l<bz;l++){
            float c[3]={org[0]+(i*B)*step+half,org[1]+(j*B)*step+half,org[2]+(l*B)*step+half};float near=1e9f,d=1e9f;
            for(int m=0;m<n;m++){dc[m]=one(ps+m,c);if(ps[m].op==0)near=mn(near,dc[m]);d=join(d,dc[m],ps+m);}
            int x1=mn((i+1)*B,dim[0]),y1=mn((j+1)*B,dim[1]),z1=mn((l+1)*B,dim[2]);
            if(fabsf(d)>diag*2.2f+.02f){for(int x=i*B;x<x1;x++)for(int y=j*B;y<y1;y++)for(int z=l*B;z<z1;z++)out[(x*(long)dim[1]+y)*dim[2]+z]=d;continue;}
            int q=0;for(int m=0;m<n;m++){const Prim*p=ps+m;float reach=diag*3+p->k*1.5f;if(p->op==0?dc[m]<near+reach+diag*2:p->op==3?dc[m]<p->k+diag*2.5f:p->op==1?dc[m]<reach:1)keep[q++]=m;}
            for(int x=i*B;x<x1;x++)for(int y=j*B;y<y1;y++)for(int z=l*B;z<z1;z++){float v[3]={org[0]+x*step,org[1]+y*step,org[2]+z*step};float e=1e9f;for(int m=0;m<q;m++)e=join(e,one(ps+keep[m],v),ps+keep[m]);out[(x*(long)dim[1]+y)*dim[2]+z]=e;}}
        free(keep);free(dc);}}
static inline unsigned hash(int x,int y,int z){unsigned h=x*374761393u+y*668265263u+z*2147483647u;h=(h^(h>>13))*1274126177u;return h^(h>>16);}
static inline float grad(unsigned h,float x,float y,float z){h&=15;float u=h<8?x:y,v=h<4?y:(h==12||h==14?x:z);return ((h&1)?-u:u)+((h&2)?-v:v);}
static float perlin(float x,float y,float z){int X=floorf(x),Y=floorf(y),Z=floorf(z);x-=X;y-=Y;z-=Z;float u=x*x*x*(x*(x*6-15)+10),v=y*y*y*(y*(y*6-15)+10),w=z*z*z*(z*(z*6-15)+10);
    #define G(a,b,c) grad(hash(X+a,Y+b,Z+c),x-a,y-b,z-c)
    #define L(t,a,b) ((a)+(t)*((b)-(a)))
    return L(w,L(v,L(u,G(0,0,0),G(1,0,0)),L(u,G(0,1,0),G(1,1,0))),L(v,L(u,G(0,0,1),G(1,0,1)),L(u,G(0,1,1),G(1,1,1))));}
void fbm(const float*p,long n,float scale,int oct,float gain,float*out){
    #pragma omp parallel for
    for(long i=0;i<n;i++){float a=1,s=scale,t=0;for(int o=0;o<oct;o++){t+=a*perlin(p[i*3]*s+o*17.3f,p[i*3+1]*s,p[i*3+2]*s);a*=gain;s*=2.03f;}out[i]=t;}}
// Nearest and second nearest of scattered points: scales, granules, cracks.
void cells(const float*p,long n,float scale,float loose,float*f1,float*f2){
    #pragma omp parallel for
    for(long i=0;i<n;i++){float x=p[i*3]*scale,y=p[i*3+1]*scale,z=p[i*3+2]*scale;int X=floorf(x),Y=floorf(y),Z=floorf(z);float a=9,b=9;
        for(int u=-1;u<2;u++)for(int v=-1;v<2;v++)for(int w=-1;w<2;w++){unsigned h=hash(X+u,Y+v,Z+w);float cx=X+u+.5f+loose*((h&1023)/1023.f-.5f)-x,cy=Y+v+.5f+loose*(((h>>10)&1023)/1023.f-.5f)-y,cz=Z+w+.5f+loose*(((h>>20)&1023)/1023.f-.5f)-z;float d=cx*cx+cy*cy+cz*cz;if(d<a){b=a;a=d;}else if(d<b)b=d;}
        f1[i]=sqrtf(a);f2[i]=sqrtf(b);}}
