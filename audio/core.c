// The inner loops of the instruments: wavetable oscillator, plucked string, ringing modes, moving filters. Built by synth.py on first use.
#include <math.h>
#include <string.h>
#include <stdlib.h>
#define TAU 6.283185307179586
// Adds a wavetable voice. f: Hz per sample. b: 0..1 per sample, walks through the tables from soft to loud. a: loudness per sample.
void osc(float*o,int n,const float*f,const float*a,const float*b,const float*tab,int nt,int sz,double ph,double sr){
  double k=1.0/sr; for(int i=0;i<n;i++){ double x=ph*sz; int j=(int)x; float u=(float)(x-j); float l=b[i]*(nt-1); if(l<0)l=0; int t=(int)l; if(t>nt-2)t=nt-2; if(t<0)t=0; float w=nt>1?l-t:0; if(w>1)w=1;
    const float*p=tab+t*(sz+1); float s=p[j]+(p[j+1]-p[j])*u; if(nt>1){const float*q=p+sz+1; float r=q[j]+(q[j+1]-q[j])*u; s+=(r-s)*w;} o[i]+=s*a[i]; ph+=f[i]*k; ph-=floor(ph);} }
// Karplus-Strong string: burst of e into a delay line with a two-point loss filter and an allpass for exact tuning. g: loop gain, s: 0 bright .. .5 dull, st: stiffness allpass.
void pluck(float*o,int n,double f0,double g,double s,double st,const float*e,int ne,double sr){
  double P=sr/f0; double w=TAU*f0/sr; int ns=st>0?3:0; double pd=s; // phase delay of the loss filter near f0
  pd=atan2(s*sin(w),(1-s)+s*cos(w))/w; double apd=0; if(ns){ double A=-st; double num=atan2(-sin(w),A+cos(w)),den=atan2(-A*sin(w),1+A*cos(w)); apd=-(num-den)/w; }
  double L=P-pd-ns*apd; int N=(int)(L-.2); if(N<2)N=2; double d=L-N; double c=(1-d)/(1+d); float*b=calloc(N+1,4); int p=0; double lp=0,x1=0,y1=0; double sx[3]={0},sy[3]={0};
  for(int i=0;i<n;i++){ double v=b[p]; double y=g*((1-s)*v+s*lp); lp=v; for(int q=0;q<ns;q++){ double t=-st*y+sx[q]+st*sy[q]; sx[q]=y; sy[q]=t; y=t; } double z=c*y+x1-c*y1; x1=y; y1=z; double in=i<ne?e[i]:0; b[p]=(float)(z+in); o[i]+=b[p]; if(++p>=N)p=0; } free(b); }
// Adds K decaying sines.
void modes(float*o,int n,int K,const double*f,const double*a,const double*t60,const double*ph,double sr){
  for(int k=0;k<K;k++){ if(f[k]>=sr*.48||f[k]<=0)continue; double r=exp(-6.9078/(t60[k]*sr)),w=TAU*f[k]/sr; double cr=r*cos(w),ci=r*sin(w); double x=a[k]*sin(ph[k]),y=a[k]*cos(ph[k]); int m=n; double lim=t60[k]*1.5*sr; if(lim<m)m=(int)lim; for(int i=0;i<m;i++){ o[i]+=(float)x; double t=y*cr-x*ci; x=x*cr+y*ci; y=t; } } }
// State variable filter whose cutoff moves. mode 0 low, 1 band, 2 high.
void svf(float*o,const float*in,int n,const float*fc,double q,int mode,double sr){
  double a=0,b=0,g=0,R=1/q; for(int i=0;i<n;i++){ if((i&7)==0){double f=fc[i]; if(f>sr*.45)f=sr*.45; if(f<5)f=5; g=tan(3.14159265*f/sr);} double h=(in[i]-(R+g)*a-b)/(1+g*(g+R)); double bp=g*h+a; a=g*h+bp; double lp=g*bp+b; b=g*bp+lp; o[i]=(float)(mode==0?lp:mode==1?bp*R:h); } }
// One moving resonance (a formant), added to o.
void reson(float*o,const float*in,int n,const float*fc,const float*bw,const float*am,double sr){
  double y1=0,y2=0,a1=0,a2=0,g=0; for(int i=0;i<n;i++){ if((i&15)==0){ double f=fc[i]; if(f>sr*.45)f=sr*.45; double r=exp(-3.14159265*bw[i]/sr); a1=2*r*cos(TAU*f/sr); a2=-r*r; g=(1-r*r)*sin(TAU*f/sr)*am[i]*1.0; } double y=in[i]+a1*y1+a2*y2; y2=y1; y1=y; o[i]+=(float)(y*g); } }
