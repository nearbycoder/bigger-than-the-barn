"""Do the coarser copies of the models have holes? Drawn as the game draws them (back faces are not), new against an older commit:   git diff --name-only | ... | tools/lodcheck.py [names]      (compares with 3828ce4~1)"""
import sys, os, subprocess, struct, numpy as np
from multiprocessing import Pool
def parse(b):
    assert b[4:8]==b'BTM1'; o=8; out=[]
    def u():
        nonlocal o; v=struct.unpack_from('<I',b,o)[0]; o+=4; return v
    def t():
        nonlocal o; n=u(); s=b[o:o+n]; o+=n; return s
    for _ in range(u()):
        node,mat=t(),t(); n,dy=u(),u(); lo=np.frombuffer(b,'<f4',3,o); sz=np.frombuffer(b,'<f4',3,o+12); o+=24
        p=np.frombuffer(b,'<u2',n*3,o).reshape(n,3)/65535*sz+lo; o+=6*n; nn=np.frombuffer(b,'i1',n*4,o).reshape(n,4)[:,:3]/127.; o+=4*n+(4*n if dy else 0)
        m=u(); w=n>65535; i=np.frombuffer(b,'<u4' if w else '<u2',m,o).astype(int); o+=m*(4 if w else 2); out.append((mat,p,nn,i.reshape(-1,3)))
    return out
SKIP={b'membrane',b'leaves',b'leaves_gold',b'needles',b'blades',b'petal',b'grass'}
def surf(parts,N):
    T=[];S=[]
    for mat,p,nn,i in parts:
        if mat in SKIP or not len(i): continue
        a=p[i]; f=np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]); T.append(a); S.append(f)
    if not T: return None
    T=np.concatenate(T); F=np.concatenate(S); ar=np.linalg.norm(F,axis=1); k=ar>0; T,F,ar=T[k],F[k],ar[k]; n=F/ar[:,None]; r=np.random.default_rng(1); q=r.choice(len(T),N,p=ar/ar.sum()); u=np.sqrt(r.random(N)); v=r.random(N)
    return (T[q,0]*(1-u)[:,None]+T[q,1]*(u*(1-v))[:,None]+T[q,2]*(u*v)[:,None]), n[q]
V=[np.array(d,float)/np.linalg.norm(d) for d in [(1,1,1),(-1,1,1),(1,1,-1),(-1,1,-1),(1,.3,.2),(-1,.3,-.2)]]
G=240
def img(s,c,R,d,sign):
    P,n=s; k=(n@d)*sign>0.02; P=P[k]-c; up=np.array([0,1.,0]) if abs(d[1])<.95 else np.array([1.,0,0]); x=np.cross(up,d); x/=np.linalg.norm(x); y=np.cross(d,x)
    a=np.clip(((P@x)/R*.5+.5)*G,0,G-1).astype(int); b=np.clip(((P@y)/R*.5+.5)*G,0,G-1).astype(int); D=np.full(G*G,-9.); np.maximum.at(D,b*G+a,(P@d)/R); return D.reshape(G,G)
def bad(f,l,sign,wsign):
    from scipy.ndimage import grey_dilation
    c=(f[0].max(0)+f[0].min(0))/2; R=np.linalg.norm(np.ptp(f[0],axis=0))/2; w=[]
    for d in V:
        A=img(f,c,R,d,sign); B=grey_dilation(img(l,c,R,d,sign),3); s=A>-5; w.append((s&(B<A-.05)).sum()/max(1,s.sum()))
    return max(w),float(np.mean(w))
def one(n):
    M='game/Assets/Resources/Models/'; base=n[:-3]
    try:
        fp=parse(open(M+base+'.bytes','rb').read()); 
        mat=[(p,nn,i) for m,p,nn,i in fp if m not in SKIP and len(i)]; sg=np.sign(sum((np.einsum('ij,ij->i',np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]]),nn[i].mean(1))).sum() for p,nn,i in mat)) or 1
        f=surf(fp,700000); a=surf(parse(open(M+n+'.bytes','rb').read()),700000); b=surf(parse(subprocess.run(['git','show','3828ce4~1:'+M+n+'.bytes'],capture_output=True).stdout),700000)
        return n,*bad(f,a,sg,sg),*bad(f,b,sg,sg)
    except Exception as e: return n,9,9,0,0,repr(e)[:90]
if __name__=='__main__':
    names=sys.argv[1:] or open('/dev/stdin').read().split()
    with Pool(6) as p: R=p.map(one,names,4)
    import json; json.dump(R,open('/dev/null','w'))
    R.sort(key=lambda r:r[3]-r[1]); w=[r for r in R if r[2]>r[4]+.01 or r[1]>r[3]+.03]
    print(len(R),'worse now',len(w),'mean new %.3f old %.3f'%(np.mean([r[2] for r in R]),np.mean([r[4] for r in R])))
    for r in w[:45]: print('%-22s new worst %.2f mean %.3f   old worst %.2f mean %.3f'%r[:5],*r[5:])
