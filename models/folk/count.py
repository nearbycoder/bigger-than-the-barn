# python3 models/folk/count.py name...   triangles of every part of a built model
import struct,sys,os
r=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../build/models/')
for name in sys.argv[1:]:
    b=open(r+name+'.bsm','rb').read(); o=0
    def U():
        global o; x=struct.unpack_from('<I',b,o)[0]; o+=4; return x
    def T():
        global o; n=U(); s=b[o:o+n].decode(); o+=n; return s
    T(); L=[]
    for k in range(U()):
        n,m=T(),T(); c=U(); o+=28*c; i=U(); o+=4*i; L.append((i//3,n,m))
    print(name,sum(x[0] for x in L),' '.join(f'{i}:{n}/{m}={t}' for i,(t,n,m) in enumerate(L)))
