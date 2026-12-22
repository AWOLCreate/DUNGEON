// Flipbooks for DUNGEON's effects: 8x8 frames of 128. R lit from above, G lit from below, B heat, A density.
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#define C 128
static float sm(float a,float b,float x){x=(x-a)/(b-a);x=x<0?0:x>1?1:x;return x*x*(3-2*x);}
static float cl(float x){return x<0?0:x>1?1:x;}
static float H3(int x,int y,int z,int s){unsigned h=x*374761393u+y*668265263u+z*1274126177u+s*974634777u;h=(h^h>>13)*1274126177u;h^=h>>16;h*=2654435769u;return ((h>>12)&0xffff)/65535.f;}
static int md(int a,int m){return m>0?((a%m)+m)%m:a;}
static float n3(float x,float y,float z,int s,int py,int pz){int a=floorf(x),b=floorf(y),c=floorf(z);float f=x-a,g=y-b,h=z-c;f=f*f*(3-2*f);g=g*g*(3-2*g);h=h*h*(3-2*h);
#define P(i,j,k) H3(a+i,md(b+j,py),md(c+k,pz),s)
 float q=(P(0,0,0)*(1-f)+P(1,0,0)*f)*(1-g)+(P(0,1,0)*(1-f)+P(1,1,0)*f)*g,r=(P(0,0,1)*(1-f)+P(1,0,1)*f)*(1-g)+(P(0,1,1)*(1-f)+P(1,1,1)*f)*g;return q*(1-h)+r*h;}
// Each octave is turned, so the lattice never shows as boxes.
static void turn(float*x,float*y,float*z){float a=*x,b=*y,c=*z;*x=.00f*a+.80f*b+.60f*c;*y=-.80f*a+.36f*b-.48f*c;*z=-.60f*a-.48f*b+.64f*c;}
static float fb(float x,float y,float z,int s){float r=0;turn(&x,&y,&z);r+=n3(x+.3f*y,y,z,s,0,0)*.54f;turn(&x,&y,&z);r+=n3(x*2.03f,y*2.03f,z*2.03f,s+1,0,0)*.28f;turn(&x,&y,&z);r+=n3(x*4.1f,y*4.1f,z*4.1f,s+2,0,0)*.18f;return r;}
static unsigned char*O;static void put(int k,int x,int y,float r,float g,float b,float a){unsigned char*o=O+(((k/8)*C+y)*1024+(k%8)*C+x)*4;o[0]=cl(r)*255+.5f;o[1]=cl(g)*255+.5f;o[2]=cl(b)*255+.5f;o[3]=cl(a)*255+.5f;}
static void save(const char*n){FILE*f=fopen(n,"wb");fwrite(O,1,1024*1024*4,f);fclose(f);}
// ---- a tongue of fire that repeats after 64 frames. x -1..1, y 0 (foot) .. 1 (tip)
static float flame(float x,float y,float t,float*heat){
 // scroll: whole periods in one loop so that it closes
 float w1=n3(x*1.6f+7,y*2.2f-t*4,3.3f,11,4,0)-.5f,w2=n3(x*3.4f+3,y*4.4f-t*9,8.1f,13,9,0)-.5f;
 float sway=(w1*.62f*y+w2*.26f*y)*1.1f;float X=x+sway;
 float wide=.50f*powf(sm(-.10f,.22f,y),.8f)*powf(cl(1-y*.98f),.72f)+.012f;
 float tongues=n3(X*4.2f+20,y*2.7f-t*6,1.7f,17,6,0),fine=n3(X*8.5f,y*6.2f-t*14,5.2f,19,14,0);
 float d=1-fabsf(X)/wide;                                  // 1 on the axis, 0 at the edge
 float bite=(tongues*.95f+fine*.42f-.42f)*(.25f+1.55f*y);
 float v=d-bite;v-=sm(.70f,1,y)*.65f;
 // the hot heart: low and in the middle
 *heat=cl(v*1.05f*(1.12f-y*.72f)+.10f*(1-y)-.02f);
 return sm(0,.16f,v)*sm(-.02f,.10f,y+.02f*(1-X*X*6));}
// ---- billows: a heap of balls, roughened, thrown apart, then eaten away
typedef struct{float x,y,z,r,d;}Ball;static Ball B[40];static int nb;
static void heap(int s,int n,float spread,float r0,float r1){nb=n;for(int i=0;i<n;i++){float a=(i*2.39996f+H3(i,1,0,s)),c=(2*((i*.618034f+.3f)-floorf(i*.618034f+.3f))-1),q=sqrtf(1-c*c),k=i==0?0:.35f+.65f*cbrtf(H3(i,3,0,s));
 B[i]=(Ball){cosf(a)*q*k*spread,c*k*spread*.92f,sinf(a)*q*k*spread,(r0+(r1-r0)*H3(i,4,0,s))*(i==0?1.35f:1),H3(i,5,0,s)};}}
static float grow,rise,rough,eat,T;static int S;
static float dens(float x,float y,float z){y-=rise;float best=-9;for(int i=0;i<nb;i++){float dx=x-B[i].x*grow,dy=y-B[i].y*grow,dz=z-B[i].z*grow,r=B[i].r*(.55f+.45f*grow);float d=1-sqrtf(dx*dx+dy*dy+dz*dz)/r;if(d>best)best=d;}
 if(best<-.9f)return 0;
 float k=2.6f/(.6f+.4f*grow);float f=fb(x*k+S,y*k-T*1.1f,z*k+T*.35f,S);float bx=x*k*2.1f,by=y*k*2.1f-T*1.6f,bz=z*k*2.1f;turn(&bx,&by,&bz);float b=1-fabsf(2*n3(bx,by,bz,S+7,0,0)-1);
 return cl((best+(f-.52f)*rough+(b-.5f)*rough*.35f-eat)*3.4f);}
static void billow(int k,int blast,float hot0){
 float t=k/63.f;for(int py=0;py<C;py++)for(int px=0;px<C;px++){float x=(px+.5f)/C*2-1,y=1-(py+.5f)/C*2;float tr=1,top=0,bot=0,he=0,wt=0;
  float e=fmaxf(fabsf(x),fabsf(y)),edge=1-sm(.86f,.99f,e);
  if(edge>0)for(int i=0;i<44&&tr>.02f;i++){float z=1-(i+.5f)/22.f;float d=dens(x,y,z);if(d<=.003f)continue;float a=1-expf(-d*.62f),w=tr*a;
   float s=0,q=0;for(int j=1;j<=5;j++){float h=j*.085f;s+=dens(x-h*.35f,y+h,z+h*.45f);q+=dens(x,y-h,z+h*.25f);}
   top+=w*expf(-s*.52f);bot+=w*expf(-q*.52f);wt+=w;
   if(blast){float n=fb(x*3.1f+40,y*3.1f-T*2,z*3.1f,S+31);float H=hot0*1.5f-(1-hot0)*1.1f*n*1.5f-.25f*n+.35f*d*hot0;he+=w*cl(H);}
   tr*=1-a;}
  float A=1-tr;if(wt>1e-4f){top/=wt;bot/=wt;he/=wt;}put(k,px,py,top,bot,he,A*edge);}}
int main(){O=calloc(1,1024*1024*4);
 for(int k=0;k<64;k++)for(int py=0;py<C;py++)for(int px=0;px<C;px++){float d=0,h=0;for(int j=0;j<3;j++)for(int i=0;i<3;i++){float x=(px+(i+.5f)/3)/C*2-1,y=1-(py+(j+.5f)/3)/C,q;d+=flame(x*1.05f,(y-.03f)/.94f,k/64.f,&q);h+=q;}put(k,px,py,1,1,h/9*1.05f,d/9);}
 save("flame.raw");
 memset(O,0,1<<22);S=60;heap(5,22,.52f,.26f,.40f);for(int k=0;k<64;k++){float t=k/63.f,o=1-powf(1-t,3.2f);T=t;grow=.22f+.98f*o;rise=-.06f+.16f*t;rough=.75f+.75f*t;eat=-.10f+1.35f*powf(t,2.1f);billow(k,1,powf(1-t,1.5f));}
 save("blast.raw");
 memset(O,0,1<<22);S=90;heap(12,16,.46f,.26f,.42f);for(int k=0;k<64;k++){float t=k/63.f,o=1-powf(1-t,2.f);T=t*.9f;grow=.55f+.55f*o;rise=-.05f+.10f*t;rough=.70f+.75f*t;eat=-.06f+1.25f*powf(t,1.7f);billow(k,0,0);}
 save("smoke.raw");}
