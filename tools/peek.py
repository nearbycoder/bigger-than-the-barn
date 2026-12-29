# Photographs packed-to-be models with Blender so a maker can look at them:  blender -b -P tools/peek.py -- out.png name [yaw]
import bpy,struct,sys,math,os,mathutils
a=sys.argv[sys.argv.index('--')+1:]; root=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
def mats():
    d={}
    for l in open(root+'/docs/mats.txt'):
        q=l.split('#')[0].split()
        if len(q)>=7: d[q[0]]=(int(q[2],16),float(q[3]),float(q[4]),float(q[5]),float(q[6]))
    return d
M=mats(); S=lambda c:tuple((x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4) for x in ((c>>16&255)/255,(c>>8&255)/255,(c&255)/255))
def load(name):
    b=open(f'{root}/build/models/{name}.bsm','rb').read(); o=0
    def U():
        nonlocal o; v=struct.unpack_from('<I',b,o)[0]; o+=4; return v
    def T():
        nonlocal o; n=U(); s=b[o:o+n].decode(); o+=n; return s
    T(); obs=[]
    for k in range(U()):
        node,mat=T(),T(); n=U(); V=[];N=[];D=[]
        for i in range(n):
            q=struct.unpack_from('<6fI',b,o); o+=28; V.append((q[0],-q[2],q[1])); N.append((q[3],-q[5],q[4])); D.append(q[6])
        m=U(); I=struct.unpack_from(f'<{m}I',b,o); o+=4*m
        me=bpy.data.meshes.new(node); me.from_pydata(V,[],[I[i:i+3] for i in range(0,m,3)]); me.update()
        base=M.get(mat); 
        if base is None: print('!! unknown material',mat,'on',name); base=(0xFF00FF,.5,0,0,0)
        ca=me.color_attributes.new('dye','FLOAT_COLOR','POINT'); bc=S(base[0]); 
        for i in range(n):
            t=(D[i]>>24)/255; c=S(D[i]&0xFFFFFF); ca.data[i].color=tuple(bc[j]*(1-t)+c[j]*t for j in range(3))+(1,)
        if len(me.polygons)*3==m:
            me.normals_split_custom_set_from_vertices(N); 
        ob=bpy.data.objects.new(node,me); bpy.context.collection.objects.link(ob); mt=bpy.data.materials.new(mat); mt.use_nodes=True; nt=mt.node_tree; bs=nt.nodes['Principled BSDF']; vc=nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name='dye'
        nz=nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=9; nz.inputs['Detail'].default_value=6; mx=nt.nodes.new('ShaderNodeMixRGB'); mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=.35; nt.links.new(vc.outputs[0],mx.inputs[1]); nt.links.new(nz.outputs[0],mx.inputs[2]); nt.links.new(mx.outputs[0],bs.inputs['Base Color'])
        bs.inputs['Roughness'].default_value=1-base[1]*.9; bs.inputs['Metallic'].default_value=base[2]
        if base[3]>0: nt.links.new(vc.outputs[0],bs.inputs['Emission Color']); bs.inputs['Emission Strength'].default_value=base[3]*6
        if base[4]>0: bs.inputs['Subsurface Weight'].default_value=min(1,base[4]); bs.inputs['Subsurface Radius'].default_value=(.1,.05,.03)
        me.materials.append(mt); obs.append(ob)
    return obs
bpy.ops.wm.read_factory_settings(use_empty=True); obs=load(a[1]); P=[mathutils.Vector(c) for o in obs for c in o.bound_box]; lo=mathutils.Vector([min(p[i] for p in P) for i in range(3)]); hi=mathutils.Vector([max(p[i] for p in P) for i in range(3)]); mid=(lo+hi)/2; r=(hi-lo).length/2
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=int(os.environ.get('SPP','20')); sc.cycles.use_denoising=True; sc.render.threads_mode='FIXED'; sc.render.threads=8; sc.render.resolution_x=sc.render.resolution_y=int(os.environ.get('RES','560')); sc.view_settings.view_transform='AgX'
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.62,.74,.95,1); w.node_tree.nodes['Background'].inputs[1].default_value=.75
sun=bpy.data.lights.new('s','SUN'); sun.energy=4.2; sun.angle=.03; sun.color=(1,.86,.66); so=bpy.data.objects.new('s',sun); so.rotation_euler=(math.radians(52),0,math.radians(38)); bpy.context.collection.objects.link(so)
if os.environ.get('FLOOR','1')=='1':
    bpy.ops.mesh.primitive_plane_add(size=r*40,location=(mid.x,mid.y,lo.z)); g=bpy.data.materials.new('g'); g.use_nodes=True; g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.32,.30,.26,1); bpy.context.object.data.materials.append(g)
cam=bpy.data.cameras.new('c'); cam.lens=70; co=bpy.data.objects.new('c',cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.clip_end=r*50; cam.clip_start=r*.01
z=float(os.environ.get('ZOOM','1')); at=mid+mathutils.Vector([float(x)*r for x in os.environ.get('AT','0,0,0').split(',')])
views=[tuple(map(float,x.split(','))) for x in os.environ.get('VIEWS','35,18 -145,38').split()]; files=[]
for i,(yaw,pitch) in enumerate(views):
    y,p=math.radians(yaw-90),math.radians(pitch); d=mathutils.Vector((math.cos(y)*math.cos(p),math.sin(y)*math.cos(p),math.sin(p))); co.location=at+d*r*4.4/z; co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); f=f'{a[0]}.{i}.png'; sc.render.filepath=f; bpy.ops.render.render(write_still=True); files.append(f)
