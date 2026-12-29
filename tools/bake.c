// Packs a Bloodshot workshop model (.bsm) for the game: turns it left-handed, measures with rays how shut in every corner is, squeezes positions to 16 bits.
//   bake <in.bsm> <out.bytes> [ground 0|1]
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <stdint.h>
typedef struct { float x,y,z; } V; typedef struct { char node[64],mat[64]; int nv,ni; V*p,*n; uint32_t*d; int*i; unsigned char*ao; int dyed; } Part;
static V sub(V a,V b){return (V){a.x-b.x,a.y-b.y,a.z-b.z};} static V add(V a,V b){return (V){a.x+b.x,a.y+b.y,a.z+b.z};} static V mul(V a,float k){return (V){a.x*k,a.y*k,a.z*k};} static float dot(V a,V b){return a.x*b.x+a.y*b.y+a.z*b.z;} static V cross(V a,V b){return (V){a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x};} static V unit(V a){float l=sqrtf(dot(a,a));return l>1e-12f?mul(a,1/l):(V){0,1,0};}
typedef struct { V a,e1,e2; V c; } Tri; static Tri*T; static int NT; typedef struct { V lo,hi; int l,r,s,n; } Node; static Node*N; static int NN; static int*O;
static float ax(V v,int k){return k==0?v.x:k==1?v.y:v.z;}
static int cmpAx; static int cmp(const void*a,const void*b){float x=ax(T[*(int*)a].c,cmpAx),y=ax(T[*(int*)b].c,cmpAx);return x<y?-1:x>y;}
static int build(int s,int n){int me=NN++;Node q;q.lo=(V){1e9,1e9,1e9};q.hi=(V){-1e9,-1e9,-1e9};for(int i=s;i<s+n;i++){Tri*t=&T[O[i]];V p[3]={t->a,add(t->a,t->e1),add(t->a,t->e2)};for(int k=0;k<3;k++){q.lo.x=fminf(q.lo.x,p[k].x);q.lo.y=fminf(q.lo.y,p[k].y);q.lo.z=fminf(q.lo.z,p[k].z);q.hi.x=fmaxf(q.hi.x,p[k].x);q.hi.y=fmaxf(q.hi.y,p[k].y);q.hi.z=fmaxf(q.hi.z,p[k].z);}}
 q.s=s;q.n=n;q.l=q.r=-1;if(n>4){V d=sub(q.hi,q.lo);cmpAx=d.x>d.y&&d.x>d.z?0:d.y>d.z?1:2;qsort(O+s,n,sizeof(int),cmp);N[me]=q;q.l=build(s,n/2);q.r=build(s+n/2,n-n/2);}N[me]=q;return me;}
static float hit(V o,V d,float far){V inv={1/(fabsf(d.x)<1e-9f?1e-9f:d.x),1/(fabsf(d.y)<1e-9f?1e-9f:d.y),1/(fabsf(d.z)<1e-9f?1e-9f:d.z)};int st[96],sp=0;st[sp++]=0;float best=far;while(sp){Node*q=&N[st[--sp]];float a=(q->lo.x-o.x)*inv.x,b=(q->hi.x-o.x)*inv.x,t0=fminf(a,b),t1=fmaxf(a,b);a=(q->lo.y-o.y)*inv.y;b=(q->hi.y-o.y)*inv.y;t0=fmaxf(t0,fminf(a,b));t1=fminf(t1,fmaxf(a,b));a=(q->lo.z-o.z)*inv.z;b=(q->hi.z-o.z)*inv.z;t0=fmaxf(t0,fminf(a,b));t1=fminf(t1,fmaxf(a,b));if(t1<fmaxf(t0,0)||t0>best)continue;if(q->l>=0){st[sp++]=q->l;st[sp++]=q->r;continue;}
 for(int i=q->s;i<q->s+q->n;i++){Tri*t=&T[O[i]];V p=cross(d,t->e2);float det=dot(t->e1,p);if(fabsf(det)<1e-14f)continue;float id=1/det;V s=sub(o,t->a);float u=dot(s,p)*id;if(u<0||u>1)continue;V w=cross(s,t->e1);float v=dot(d,w)*id;if(v<0||u+v>1)continue;float r=dot(t->e2,w)*id;if(r>1e-5f&&r<best)best=r;}}return best;}
static void wi(FILE*f,int v){fwrite(&v,4,1,f);} static void ws(FILE*f,const char*s){wi(f,strlen(s));fwrite(s,1,strlen(s),f);}
int main(int c,char**v){FILE*f=fopen(v[1],"rb");if(!f){fprintf(stderr,"no %s\n",v[1]);return 1;}fseek(f,0,SEEK_END);long z=ftell(f);rewind(f);unsigned char*b=malloc(z);if(fread(b,1,z,f)!=(size_t)z)return 1;fclose(f);int ground=c>3?atoi(v[3]):1;long o=0;
#define U() (o+=4,*(int*)(b+o-4))
#define F_() (o+=4,*(float*)(b+o-4))
 int n=U();o+=n;int np=U();Part*P=calloc(np,sizeof(Part));int total=0;V lo={1e9,1e9,1e9},hi={-1e9,-1e9,-1e9};
 for(int k=0;k<np;k++){Part*p=P+k;n=U();memcpy(p->node,b+o,n<63?n:63);o+=n;n=U();memcpy(p->mat,b+o,n<63?n:63);o+=n;p->nv=U();p->p=malloc(p->nv*12+1);p->n=malloc(p->nv*12+1);p->d=malloc(p->nv*4+1);p->ao=calloc(p->nv+1,1);for(int i=0;i<p->nv;i++){p->p[i].x=-F_();p->p[i].y=F_();p->p[i].z=F_();p->n[i].x=-F_();p->n[i].y=F_();p->n[i].z=F_();p->n[i]=unit(p->n[i]);p->d[i]=U();if(p->d[i]>>24)p->dyed=1;V q=p->p[i];lo.x=fminf(lo.x,q.x);lo.y=fminf(lo.y,q.y);lo.z=fminf(lo.z,q.z);hi.x=fmaxf(hi.x,q.x);hi.y=fmaxf(hi.y,q.y);hi.z=fmaxf(hi.z,q.z);}p->ni=U();p->i=malloc(p->ni*4+1);for(int i=0;i<p->ni;i+=3){p->i[i]=U();p->i[i+2]=U();p->i[i+1]=U();}total+=p->ni/3;}
 T=malloc((total+2)*sizeof(Tri));for(int k=0;k<np;k++)for(int i=0;i<P[k].ni;i+=3){V a=P[k].p[P[k].i[i]],q=P[k].p[P[k].i[i+1]],r=P[k].p[P[k].i[i+2]];T[NT++]=(Tri){a,sub(q,a),sub(r,a),mul(add(add(a,q),r),1/3.f)};}
 if(ground){float e=40*(hi.x-lo.x+hi.z-lo.z);V a={-e,lo.y-.0005f,-e},q={e,lo.y-.0005f,-e},r={-e,lo.y-.0005f,e},s={e,lo.y-.0005f,e};T[NT++]=(Tri){a,sub(q,a),sub(r,a),mul(add(add(a,q),r),1/3.f)};T[NT++]=(Tri){s,sub(q,s),sub(r,s),mul(add(add(s,q),r),1/3.f)};}
 N=malloc((NT*2+4)*sizeof(Node));O=malloc(NT*4);for(int i=0;i<NT;i++)O[i]=i;build(0,NT);float size=fmaxf(hi.x-lo.x,fmaxf(hi.y-lo.y,hi.z-lo.z)),far=size*.28f;const int R=48;
 for(int k=0;k<np;k++){Part*p=P+k;
  #pragma omp parallel for schedule(dynamic,256)
  for(int i=0;i<p->nv;i++){V q=p->n[i],t=unit(fabsf(q.y)<.9f?cross(q,(V){0,1,0}):cross(q,(V){1,0,0})),s=cross(q,t);V from=add(p->p[i],mul(q,size*.0015f));float open=0;unsigned h=(unsigned)(i*2654435761u);float ph=(h>>16)/65536.f;for(int r=0;r<R;r++){float u=(r+.5f)/R,a=6.2831853f*(r*.61803399f+ph),cs=sqrtf(1-u),sn=sqrtf(u);V d=add(add(mul(t,cosf(a)*sn),mul(s,sinf(a)*sn)),mul(q,cs));float e=hit(from,d,far);open+=e>=far?1:powf(e/far,.7f);}float shut=1-open/R;p->ao[i]=(unsigned char)(fminf(1,fmaxf(0,shut))*127);}}
 FILE*w=fopen(v[2],"wb");if(!w){fprintf(stderr,"cannot write %s\n",v[2]);return 1;}ws(w,"BTM1");wi(w,np);long verts=0;double dark=0;int bad=0;
 for(int k=0;k<np;k++){Part*p=P+k;V l={1e9,1e9,1e9},u={-1e9,-1e9,-1e9};for(int i=0;i<p->nv;i++){V q=p->p[i];l.x=fminf(l.x,q.x);l.y=fminf(l.y,q.y);l.z=fminf(l.z,q.z);u.x=fmaxf(u.x,q.x);u.y=fmaxf(u.y,q.y);u.z=fmaxf(u.z,q.z);}if(!p->nv)l=u=(V){0,0,0};V s=sub(u,l);ws(w,p->node);ws(w,p->mat);wi(w,p->nv);wi(w,p->dyed);fwrite(&l,12,1,w);fwrite(&s,12,1,w);
  for(int i=0;i<p->nv;i++){V q=sub(p->p[i],l);uint16_t g[3]={(uint16_t)(s.x>0?q.x/s.x*65535+.5f:0),(uint16_t)(s.y>0?q.y/s.y*65535+.5f:0),(uint16_t)(s.z>0?q.z/s.z*65535+.5f:0)};fwrite(g,2,3,w);}for(int i=0;i<p->nv;i++){signed char g[4]={(signed char)lrintf(p->n[i].x*127),(signed char)lrintf(p->n[i].y*127),(signed char)lrintf(p->n[i].z*127),(signed char)p->ao[i]};fwrite(g,1,4,w);dark+=p->ao[i];}verts+=p->nv;
  if(p->dyed)for(int i=0;i<p->nv;i++){uint32_t d=p->d[i];unsigned char g[4]={d>>16&255,d>>8&255,d&255,d>>24};fwrite(g,1,4,w);}wi(w,p->ni);for(int i=0;i<p->ni;i++)if(p->nv>65535)wi(w,p->i[i]);else{uint16_t g=p->i[i];fwrite(&g,2,1,w);}
  for(int i=0;i<p->ni;i+=3){V a=p->p[p->i[i]],q=p->p[p->i[i+1]],r=p->p[p->i[i+2]];if(dot(cross(sub(q,a),sub(r,a)),add(add(p->n[p->i[i]],p->n[p->i[i+1]]),p->n[p->i[i+2]]))<0)bad++;}}
 long sz=ftell(w);fclose(w);if(!strstr(v[2],"_l1")&&!strstr(v[2],"_l2"))printf("%-18s %6d tris %6ld corners  shut %.2f  inside-out %.1f%%  size %.2f x %.2f x %.2f  floor %.2f  %ld kB\n",strrchr(v[2],'/')?strrchr(v[2],'/')+1:v[2],total,verts,dark/127/(verts?verts:1),total?100.*bad/total:0,hi.x-lo.x,hi.y-lo.y,hi.z-lo.z,lo.y,sz/1024);return 0;}
