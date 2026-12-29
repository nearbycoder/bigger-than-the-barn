# compiles the passes of a Unity shader with Unity's own dxc:  python3 sc.py file.shader [extra defines...]
import ctypes as C, sys, re, os, uuid
D=os.path.expanduser('~/Unity/Hub/Editor/7000.0.0b2/Editor/Data/Tools/libdxcompiler.so'); SH=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../game/Assets/Shaders'); HERE=os.path.dirname(os.path.abspath(__file__))
L=C.CDLL(D)
def G(s): return (C.c_char*16).from_buffer_copy(uuid.UUID(s).bytes_le)
def make(cls,iid):
    p=C.c_void_p(); h=L.DxcCreateInstance(G(cls),G(iid),C.byref(p)); assert h==0,hex(h&0xffffffff); return p
def call(obj,slot,*a,types=None,res=C.c_int):
    vt=C.cast(obj,C.POINTER(C.POINTER(C.c_void_p)))[0]; f=C.CFUNCTYPE(res,C.c_void_p,*types)(vt[slot]); return f(obj,*a)
OFF=int(os.environ.get('OFF','0'))
utils=make('6245d6af-66e0-48fd-80b4-4d271796748c','4605C4CB-2019-492A-ADA4-65F20BB7D67F'); comp=make('73e22d93-e6ce-47f3-b5bf-f0664f39c1b0','228B4687-5A6A-4730-900C-9702B2203F54')
inc=C.c_void_p(); call(utils,9+OFF,C.byref(inc),types=[C.c_void_p])
class Buf(C.Structure): _fields_=[('p',C.c_void_p),('n',C.c_size_t),('e',C.c_uint32)]
def compile(src,prof,entry,defs):
    a=['-T',prof,'-E',entry,'-I',HERE+'/inc','-I',SH,'-HV','2018','-Wno-everything','-spirv','-fspv-target-env=vulkan1.1','-Vd'] if os.environ.get('SPV') else ['-T',prof,'-E',entry,'-I',HERE+'/inc','-I',SH,'-HV','2018','-Wno-conversion','-Wno-parentheses-equality','-Vd']
    for d in defs: a+=['-D',d]
    arr=(C.c_wchar_p*len(a))(*a); b=src.encode(); buf=Buf(C.cast(C.c_char_p(b),C.c_void_p),len(b),65001); r=C.c_void_p()
    h=call(comp,3+OFF,C.byref(buf),arr,len(a),inc,G('58346CDA-DDE7-4497-9461-6F87AF5E0659'),C.byref(r),types=[C.c_void_p,C.c_void_p,C.c_uint32,C.c_void_p,C.c_void_p,C.c_void_p])
    if not r: return h,'no result'
    st=C.c_int(); call(r,3+OFF,C.byref(st),types=[C.c_void_p]); e=C.c_void_p(); call(r,5+OFF,C.byref(e),types=[C.c_void_p]); t=''
    if e:
        n=call(e,4+OFF,types=[],res=C.c_size_t); q=call(e,3+OFF,types=[],res=C.c_void_p); t=C.string_at(q,n).decode(errors='replace') if q and n else ''
    return st.value,t
BASE=['UNITY_VERSION=70000000','SHADER_TARGET=35','SHADER_API_VULKAN=1','UNITY_COMPILER_DXC=1','UNITY_UV_STARTS_AT_TOP=1','UNITY_REVERSED_Z=1','UNITY_NO_SCREENSPACE_SHADOWS=1']
def run(path,extra):
    t=open(path).read(); m=re.search(r'HLSLINCLUDE(.*?)ENDHLSL',t,re.S); head=m.group(1) if m else ''; ok=True
    for p in re.finditer(r'(?:Name\s+"(\w+)".*?)?HLSLPROGRAM(.*?)ENDHLSL',t,re.S):
        name,body=p.group(1),p.group(2); sets=[[]]
        if 'multi_compile_instancing' in body: sets=[['INSTANCING_ON=1']]
        if '_MAIN_LIGHT_SHADOWS' in body: sets=[s+['_MAIN_LIGHT_SHADOWS_CASCADE=1','_SHADOWS_SOFT=1','_SCREEN_SPACE_OCCLUSION=1'] for s in sets]+[[*s] for s in sets]
        if '_FADE' in body: sets=[s+['_FADE=1'] for s in sets]+sets
        pr=dict(re.findall(r'#pragma\s+(vertex|fragment)\s+(\w+)',body)); opts=['UNITY_ASSUME_UNIFORM_SCALING=1','UNITY_BUILTINS_WITH_WORLDTOOBJECTARRAYArray=unity_Builtins1Array'] if 'assumeuniformscaling' in body else []
        src=re.sub(r'#pragma\s+(vertex|fragment|target|multi_|shader_f|instancing).*','',head+body)
        seen=set()
        for s in sets:
            for stage,prof in(('vertex','vs_6_0'),('fragment','ps_6_0')):
                st,e=compile(src,prof,pr[stage],BASE+['SHADER_STAGE_'+stage.upper()+'=1']+opts+s+extra)
                if st!=0:
                    ok=False
                    if e not in seen: seen.add(e); print(f'--- {os.path.basename(path)} {name} {stage} {s}\n'+'\n'.join(e.split('\n')[:14]))
    print(os.path.basename(path),'OK' if ok else 'FAILED')
for a in sys.argv[1:]: run(a if '/' in a else SH+'/'+a,[])
