# Photographs PACKED models (game/Assets/Resources/Models/*.bytes, what the game really loads), many in one Blender start, on the graphics card:
#   blender -b --factory-startup -P tools/peekpack.py -- <out folder> name name ...        (tools/peek.sh does this when build/models has no source)
#   env: VIEWS="35,18 -145,38"  ZOOM  AT  RES  SPP  FLOOR as in peek.py;  LOD=_l1 for a lighter copy
import bpy,struct,sys,math,os,mathutils,numpy as np,traceback
a=sys.argv[sys.argv.index('--')+1:]; root=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); out=a[0]; os.makedirs(out,exist_ok=True); E=os.environ.get
M={}
for l in open(root+'/docs/mats.txt'):
    q=l.split('#')[0].split()
    if len(q)>=7: M[q[0]]=(int(q[2],16),float(q[3]),float(q[4]),float(q[5]),float(q[6]))
lin=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def load(name):
    b=open(f'{root}/game/Assets/Resources/Models/{name}.bytes','rb').read(); o=0
    def U():
        nonlocal o; v=struct.unpack_from('<I',b,o)[0]; o+=4; return v
    def T():
        nonlocal o; n=U(); s=b[o:o+n].decode(); o+=n; return s
    assert T()=='BTM1'; obs=[]; tris=0
    for k in range(U()):
        node,mat=T(),T(); n=U(); dyed=U(); lo=np.frombuffer(b,'<f4',3,o); sz=np.frombuffer(b,'<f4',3,o+12); o+=24
        P=np.frombuffer(b,'<u2',n*3,o).reshape(n,3)*(sz/65535.)+lo; o+=6*n; N=np.frombuffer(b,'i1',n*4,o).reshape(n,4); shut=N[:,3].view('u1')/255.; o+=4*n
        D=None
        if dyed: D=np.frombuffer(b,'u1',n*4,o).reshape(n,4)/255.; o+=4*n
        m=U(); I=np.frombuffer(b,'<u4' if n>65535 else '<u2',m,o).astype(np.int32); o+=m*(4 if n>65535 else 2)
        if m==0: continue
        tris+=m//3; V=np.stack([-P[:,0],-P[:,2],P[:,1]],1); NN=np.stack([-N[:,0],-N[:,2],N[:,1]],1)/127.   # the packer mirrored x; Blender has z up
        F=I.reshape(-1,3)[:,::-1]; me=bpy.data.meshes.new(node); me.vertices.add(n); me.vertices.foreach_set('co',V.astype('f4').ravel()); me.loops.add(m); me.loops.foreach_set('vertex_index',F.ravel()); me.polygons.add(m//3); me.polygons.foreach_set('loop_start',np.arange(0,m,3,dtype='i4')); me.update(calc_edges=True); me.normals_split_custom_set_from_vertices(NN.astype('f4').tolist())
        base=M.get(mat)
        if base is None: print('!! unknown material',mat,'on',name); base=(0xFF00FF,.5,0,0,0)
        c=lin(np.array([(base[0]>>16&255)/255,(base[0]>>8&255)/255,(base[0]&255)/255])); C=np.tile(c,(n,1))
        if D is not None: t=D[:,3:4]; C=C*(1-t)+lin(D[:,:3])*t
        C=C*(1-.6*shut[:,None]); ca=me.color_attributes.new('dye','FLOAT_COLOR','POINT'); ca.data.foreach_set('color',np.concatenate([C,np.ones((n,1))],1).astype('f4').ravel())
        ob=bpy.data.objects.new(node,me); bpy.context.collection.objects.link(ob); mt=bpy.data.materials.new(mat); mt.use_nodes=True; nt=mt.node_tree; bs=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); vc=nt.nodes.new('ShaderNodeAttribute'); vc.attribute_name='dye'; nz=nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=9; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; q=[i for i in mx.inputs if i.type=='RGBA']; mx.inputs[0].default_value=.35
        nt.links.new(vc.outputs['Color'],q[0]); nt.links.new(nz.outputs[0],q[1]); col=[x for x in mx.outputs if x.type=='RGBA'][0]; nt.links.new(col,bs.inputs['Base Color']); bs.inputs['Roughness'].default_value=1-base[1]*.9; bs.inputs['Metallic'].default_value=base[2]
        if base[3]>0: nt.links.new(vc.outputs['Color'],bs.inputs['Emission Color']); bs.inputs['Emission Strength'].default_value=base[3]*6
        if base[4]>0: bs.inputs['Subsurface Weight'].default_value=min(1,base[4]); bs.inputs['Subsurface Radius'].default_value=(.1,.05,.03)
        me.materials.append(mt); obs.append((ob,V))
    return obs,tris
def shoot(name):
    bpy.ops.wm.read_factory_settings(use_empty=True); obs,tris=load(name+E('LOD','')); lo=mathutils.Vector(np.min([v.min(0) for _,v in obs],0).tolist()); hi=mathutils.Vector(np.max([v.max(0) for _,v in obs],0).tolist()); mid=(lo+hi)/2; r=(hi-lo).length/2; sc=bpy.context.scene; sc.render.engine='CYCLES'
    try: p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='METAL' if sys.platform=='darwin' else 'NONE'; p.get_devices(); [setattr(d,'use',d.type!='CPU') for d in p.devices]; sc.cycles.device='GPU' if sys.platform=='darwin' else 'CPU'
    except Exception as e: print('cpu:',e); sc.cycles.device='CPU'
    sc.cycles.samples=int(E('SPP','24')); sc.cycles.use_denoising=True; sc.render.resolution_x=sc.render.resolution_y=int(E('RES','560')); sc.view_settings.view_transform='AgX'
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=next(x for x in w.node_tree.nodes if x.type=='BACKGROUND'); bg.inputs[0].default_value=(.62,.74,.95,1); bg.inputs[1].default_value=.75
    sun=bpy.data.lights.new('s','SUN'); sun.energy=4.2; sun.angle=.03; sun.color=(1,.86,.66); so=bpy.data.objects.new('s',sun); so.rotation_euler=(math.radians(52),0,math.radians(38)); bpy.context.collection.objects.link(so)
    if E('FLOOR','1')=='1': bpy.ops.mesh.primitive_plane_add(size=r*40,location=(mid.x,mid.y,lo.z)); g=bpy.data.materials.new('g'); g.use_nodes=True; next(x for x in g.node_tree.nodes if x.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.32,.30,.26,1); bpy.context.object.data.materials.append(g)
    cam=bpy.data.cameras.new('c'); cam.lens=70; co=bpy.data.objects.new('c',cam); bpy.context.collection.objects.link(co); sc.camera=co; cam.clip_end=r*50; cam.clip_start=r*.01; z=float(E('ZOOM','1')); at=mid+mathutils.Vector([float(x)*r for x in E('AT','0,0,0').split(',')])
    for i,(yaw,pitch) in enumerate([tuple(map(float,x.split(','))) for x in E('VIEWS','35,18 -145,38').split()]):
        y,p=math.radians(yaw-90),math.radians(pitch); d=mathutils.Vector((math.cos(y)*math.cos(p),math.sin(y)*math.cos(p),math.sin(p))); co.location=at+d*r*4.4/z; co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=f'{out}/{name}.{i}.png'; bpy.ops.render.render(write_still=True)
    s=hi-lo; print(f'PEEK {name} {tris} tris, {s.x:.2f} wide {s.z:.2f} high {s.y:.2f} deep, base {lo.z:.2f}',flush=True)
for n in a[1:]:
    try: shoot(n)
    except Exception as e: print('!!',n,e); traceback.print_exc()
