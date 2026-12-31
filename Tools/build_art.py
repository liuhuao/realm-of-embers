"""Run with Blender in background. All meshes in local metres, Blender -Y forward."""
import sys
import math
import random
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector, Euler, Quaternion

ROOT = Path(__file__).resolve().parents[1]
MODELS = ROOT / "Assets/Ember/Models"
SOURCE = ROOT / "ArtSource"
PI = math.pi
rng = random.Random(620)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 30
scene.frame_start = 0
scene.frame_end = 189
scene.unit_settings.system = 'METRIC'
bpy.context.preferences.filepaths.save_version = 0

palette = {
    "Ink":"192130", "Iron":"38445b", "Slate":"637a8d", "Silver":"c2d7db",
    "Ivory":"fff1c3", "Gold":"e3993d", "Sun":"ffcd62", "Leather":"704039",
    "Azure":"15638a", "Sea":"1aadb1", "Jade":"6eead5", "Rune":"6afff1",
    "Wine":"68273c", "Red":"ba3940", "Vermilion":"fa673b", "Fire":"ff8633",
    "Hot":"ffdd78", "Pine":"175451", "Moss":"468459", "Leaf":"80af51",
    "Lime":"b3cc55", "Autumn":"d25d29", "Amber":"f69832", "Bark":"513634",
    "Wood":"94603e","Sand":"cf9961","Rock":"4c5964","Stone":"808780",
    "Ledge":"aba998", "Tile":"beaf8b", "Dirt":"a47551", "Clay":"8e604a",
    "Fern":"3e7759", "Grass":"6b9956", "Bloom":"ffd873", "Petal":"ffd4b9",
    "Lake":"306c7b", "Foam":"84ced0"
}
if not any(flag in sys.argv for flag in ("--phase2","--phase3","--phase4","--phase6","--phase12")):
    (MODELS / "Palette.csv").write_text("".join(f"{key},{value}\n" for key,value in palette.items()), encoding="utf-8")
materials = {}
for key, value in palette.items():
    mat = bpy.data.materials.new(key)
    mat.diffuse_color = [((int(value[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4)] + [1]
    materials[key] = mat

# All solids in a prop share one mesh. Rigid groups provide hard armour edges.
def start(name):
    global obj_name, vertices, faces, slots, ids, groups, bone
    obj_name = name
    vertices, faces, slots, ids, groups = [], [], [], [], {}
    bone = None

def solid(v, f, col, center=(0,0,0), rot=(0,0,0)):
    first = len(vertices)
    matrix = Euler(rot).to_matrix()
    vertices.extend([matrix @ Vector(pt) + Vector(center) for pt in v])
    faces.extend([tuple(first+i for i in face) for face in f])
    cols = [col]*len(f) if isinstance(col, str) else col
    for c in cols:
        if c not in slots:
            slots.append(c)
        ids.append(slots.index(c))
    if bone:
        groups.setdefault(bone, []).extend(range(first,len(vertices)))

def loft(c, rings, col, n=8, r=(0,0,0), twist=0, rough=0):
    v, f = [], []
    jitter = [1 + rng.uniform(-rough,rough) for _ in range(n)]
    for row, ring in enumerate(rings):
        z, x, y, *offset = ring
        dx,dy = offset or (0,0)
        for i in range(n):
            a = (i+.5)*2*PI/n + row*twist
            v.append((dx+x*math.cos(a)*jitter[i], dy+y*math.sin(a)*jitter[i],z))
            j = row*n+i
            k = row*n+(i+1)%n
            if row:
                f.append((j-n,k-n,k,j))
    f += [tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))]
    solid(v,f,col,c,r)

def box(c, size, col, r=(0,0,0), bevel=0):
    x,y,z = [d/2 for d in size]
    if bevel:
        a = bevel
        pts = [(-x+a,-y),(x-a,-y),(x,-y+a),(x,y-a),(x-a,y),(-x+a,y),(-x,y-a),(-x,-y+a)]
    else:
        pts = [(-x,-y),(x,-y),(x,y),(-x,y)]
    n=len(pts)
    v=[(u,w,h) for h in (-z,z) for u,w in pts]
    f=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    solid(v,f+[tuple(reversed(range(n))),tuple(range(n,2*n))],col,c,r)

def orb(c,scale,col,rough=.08,n=7):
    x,y,z=scale
    loft(c,[(-z,.24*x,.24*y),(-.38*z,x*.93,y*.93),(.26*z,x,y),(.79*z,x*.65,y*.65),(z,x*.18,y*.18)],col,n,twist=.19,rough=rough)

def rod(a,b,rad,col,n=7,end=None):
    delta = Vector(b)-Vector(a)
    top=rad if end is None else end
    loft(a,[(0,rad,rad),(delta.length,top,top)],col,n,delta.to_track_quat('Z','Y').to_euler())

def diamond(c,w,h,col):
    x,y,z=c
    solid([(-w,0,0),(0,0,h),(w,0,0),(0,0,-h),(0,-w*.44,0),(0,w*.44,0)],
          [(i,(i+1)%4,k) for i in range(4) for k in (4,5)],col,c)

def mesh():
    data=bpy.data.meshes.new(obj_name)
    data.from_pydata(vertices,[],faces)
    for col in slots:
        data.materials.append(materials[col])
    for poly,idx in zip(data.polygons,ids):
        poly.material_index=idx
    bm=bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    data.update()
    uv=data.uv_layers.new(name="UVMap")
    # Local planar projections per face for the untextured palette.
    for p in data.polygons:
        major = max(range(3),key=lambda i: abs(p.normal[i]))
        for li in p.loop_indices:
            v=data.vertices[data.loops[li].vertex_index].co
            uv.data[li].uv=(v[(major+1)%3],v[(major+2)%3])
    obj=bpy.data.objects.new(obj_name,data)
    scene.collection.objects.link(obj)
    for key,items in groups.items():
        obj.vertex_groups.new(name=key).add(items,1,'REPLACE')
    return obj

def export(rig=None):
    obj=mesh()
    if rig:
        obj.parent=rig
        mod=obj.modifiers.new('Skin','ARMATURE')
        mod.object=rig
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    if rig:
        rig.select_set(True)
    scene.frame_set(0)
    path=MODELS/(obj_name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,add_leaf_bones=False,
        apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',
        bake_anim=bool(rig),bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,
        bake_anim_simplify_factor=0.0, use_triangles=True)
    print('ART',obj_name,len(obj.data.polygons),'tris')
    return rig or obj

def save(name):
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(name+'.blend')),compress=True)

def clear():
    for ob in list(scene.objects):
        bpy.data.objects.remove(ob,do_unlink=True)

def skeleton():
    data=bpy.data.armatures.new('EmberRig')
    rig=bpy.data.objects.new('Rig',data)
    scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    def joint(name,xyz,parent=None):
        b=data.edit_bones.new(name)
        b.head=xyz
        b.tail=Vector(xyz)+Vector((0,0,.085))
        if parent:
            b.parent=data.edit_bones[parent]
    joint('Base',(0,0,0))
    joint('Hips',(0,0,.68),'Base')
    joint('Spine',(0,0,.83),'Hips')
    joint('Head',(0,0,1.25),'Spine')
    joint('Cloak',(0,.19,1.20),'Spine')
    for sign,side in [(-1,'R'),(1,'L')]:
        x=sign*.34
        joint('Arm'+side,(x,0,1.12),'Spine')
        joint('Elbow'+side,(x,-.035,.91),'Arm'+side)
        joint('Palm'+side,(x,-.21,.77),'Elbow'+side)
        joint('Leg'+side,(sign*.148,0,.68),'Hips')
        joint('Shin'+side,(sign*.148,-.013,.36),'Leg'+side)
        joint('Foot'+side,(sign*.148,0,.13),'Shin'+side)
    joint('SwordAim',(-.34,-.61,.83),'PalmR')
    joint('SwordUp',(-.34,-.21,1.02),'PalmR')
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig

def animate(rig):
    # degrees. Bone axes are expressed in the character's local rest frame.
    def pose(t, lift=0, lean=0, yaw=0, swing=0, fold=0, reach=0, step=0, roll=0, fall=0):
        angles={'Hips':(fall,0,0),'Spine':(lean,roll,yaw),'Head':(-lean*.4,-roll*.3,-yaw*.42),
                'Cloak':(16+abs(step)*.38+max(0,lean)*.62,-roll*.42,-yaw*.37-step*.16),
                'ArmR':(swing-6-step*.65,12+reach,0),'ElbowR':(fold,0,0),
                'PalmR':(min(46,-swing*.41-fold*.38+4+step*.24),-reach*.32,yaw*.28),
                'ArmL':(step*.72-5+abs(yaw)*.52,-12,0),'ElbowL':(-12-abs(step)*.34,0,0),
                'LegR':(step-abs(yaw)*.36,5,0),'LegL':(-step-abs(yaw)*.36,-5,0),
                'ShinL':(max(0,step)*.84+abs(yaw)*.29,0,0),'ShinR':(max(0,-step)*.84+abs(yaw)*.29,0,0)}
        # Bend at the knees when lowering the hips and keep the planted sole level.
        bend=math.degrees(math.acos(max(.58,1+min(0,lift)/.55))) if not fall else 0
        for side,phase in [('L',step),('R',-step)]:
            thigh=angles['Leg'+side][0]-bend
            knee=angles['Shin'+side][0]+2*bend
            angles['Leg'+side]=(thigh,angles['Leg'+side][1],0)
            angles['Shin'+side]=(knee,0,0)
            angles['Foot'+side]=(-thigh-knee+max(0,phase)*.32,-angles['Leg'+side][1],0)
        for name,xyz in angles.items():
            b=rig.pose.bones[name]
            q=b.bone.matrix_local.to_quaternion()
            b.rotation_quaternion=q.inverted() @ Euler(tuple(math.radians(i) for i in xyz)).to_quaternion() @ q
            b.keyframe_insert(data_path='rotation_quaternion',frame=t)
        hip=rig.pose.bones['Hips']
        hip.location=hip.bone.matrix_local.to_quaternion().inverted() @ Vector((0,0,lift))
        hip.keyframe_insert(data_path='location',frame=t)
    pose(0);pose(15,.026,-2,3,-3);pose(30)
    for i,v in enumerate([0,38,0,-38,0]):
        pose(31+i*4,.045 if v else -.035,13,v*.19,step=v)
    for start_t,sgn in [(48,1),(67,-1)]:
        pose(start_t)
        pose(start_t+5,-.055,5,-58*sgn,-46,-15,29)
        pose(start_t+8,-.075,17,6*sgn,-78,-6,-5)
        pose(start_t+11,-.052,12,63*sgn,-56,-8,-17)
        pose(start_t+18)
    pose(86);pose(93,-.015,-16,-22,-146,-12,4)
    pose(98,-.145,29,32,-43,-7,-7);pose(103,-.13,23,28,-28);pose(110)
    pose(111);pose(115,-.21,36,16,30,step=36,roll=14)
    pose(119,-.16,38,14,40,step=-34,roll=8);pose(122)
    pose(123);pose(126,-.04,-24,-17,24);pose(134)
    pose(135);pose(149,.02,-17,-23,-149,-10,4)
    pose(157,-.015,-22,-27,-151,-10,4);pose(161,-.12,32,25,-45,-5,-16)
    pose(166,-.13,27,23,-40);pose(171)
    pose(172);pose(180,-.20,-14,9,27,fall=-36);pose(189,-.48,0,0,24,fall=-90)
    rig.animation_data.action.name='Ember_Motions'
    for frame,label in [(0,'Idle'),(31,'Run'),(48,'Slash'),(67,'Return'),(86,'Cleave'),
                        (111,'Evade'),(123,'Stagger'),(135,'Smash'),(172,'Fall')]:
        scene.timeline_markers.new(label,frame=frame)
def character(kind):
    global bone
    start(kind)
    hero=kind=='Warden'
    king=kind=='CinderKing'
    chief=kind=='Sentinel' or king
    trim='Sun' if hero else ('Gold' if chief else 'Slate')
    plate='Silver' if hero else ('Iron' if chief else 'Slate')
    fabric='Azure' if hero else 'Wine'
    accent='Sea' if hero else 'Red'
    glint='Rune' if hero else 'Fire'
    if king:
        trim,plate,fabric,accent,glint='Gold','Ink','Iron','Vermilion','Hot'
    rig=skeleton()
    for s,side in [(-1,'R'),(1,'L')]:
        x=s*.148
        bone='Leg'+side
        rod((x,0,.69),(x,-.015,.34),.119,'Ink',8,.096)
        bone='Shin'+side
        bone='Foot'+side
        box((x,-.066,.104),(.231,.36,.208),'Leather' if hero else 'Ink',bevel=.054)
        box((x,-.165,.127),(.245,.167,.155),plate,bevel=.04)
        bone='Shin'+side
        loft((x,0,0),[(.13,.116,.119),(.34,.125,.122),(.366,.105,.105)],'Iron')
        loft((x,0,0),[(.265,.13,.13),(.306,.133,.135)],trim)
        x=s*.34
        bone='Arm'+side
        rod((x,0,1.14),(x,-.035,.90),.094,fabric)
        rad=.209 if chief else .15
        loft((x,0,1.1),[(-.081,rad,rad*1.12),(.034,rad*1.1,rad*1.19),(.14,rad*.46,rad*.55)],plate,7)
        rod((x,0,1.003),(x,0,1.052),rad*1.14,trim,7)
        loft((x,0,1.1),[(.045,rad*1.06,rad*1.16),(.076,rad*.91,rad*1.01)],trim,7)
        if chief:
            rod((x,0,1.2),(x+s*.17,0,1.49),.083,trim,5,.005)
        if king:
            for i in range(3):
                rod((x+s*.13,0,1.08+.052*i),(x+s*(.44-i*.09),0,1.15+i*.18),.095,'Vermilion',5,.009)
            diamond((x,-.24,1.1),.095,.14,'Fire')
        bone='Elbow'+side
        rod((x,-.155,.803),(x,-.204,.773),.094,plate,8,.083)
        rod((x,-.03,.924),(x,-.18,.789),.115,'Iron',7,.09)
        rod((x,-.109,.857),(x,-.16,.807),.116,trim)
        bone='Palm'+side
        box((x,-.21,.773),(.174,.196,.187),'Leather',bevel=.033)
    bone='Hips'
    loft((0,0,0),[(.524,.322,.242),(.79,.235,.176)],fabric,10)
    loft((0,0,0),[(.52,.33,.246),(.555,.32,.241)],trim,10)
    loft((0,0,0),[(.704,.29,.222),(.79,.28,.226)],'Leather',10)
    box((0,-.217,.746),(.126,.04,.092),trim)
    bone='Spine'
    loft((0,0,0),[(.753,.235,.162),(1.065,.329,.239),(1.197,.274,.188)],plate,10)
    diamond((0,-.229,1.02),.109,.132,trim)
    diamond((0,-.265,1.02),.07,.086,glint)
    bone='Cloak'
    loft((0,.17,.44),[(0,.36,.045,0,.09),(.66,.276,.06),(.793,.2,.045)],fabric,8)
    loft((0,.17,.44),[(0,.373,.049,0,.09),(.06,.37,.055,0,.084)],accent,8)
    diamond((0,.307,.774),.141,.23,trim)
    diamond((0,.335,.78),.079,.155,glint)
    bone='Spine'
    loft((0,0,0),[(1.146,.279,.218),(1.242,.346,.277),(1.31,.287,.24)],accent,10)
    bone='Head'
    orb((0,-.027,1.48),(.276,.269,.25),'Ink',0,10)
    for s in [-1,1]:
        box((s*.092,-.287,1.485),(.093,.026,.044),glint,(0,-.23*s,0),.009)
        box((s*.249,-.086,1.445),(.084,.306,.22),plate,(0,.11*s,0),.037)
    loft((0,0,1.47),[(.034,.311,.318),(.158,.279,.278),(.256,.143,.131),(.28,.04,.04)],plate,10)
    loft((0,0,1.47),[(.036,.322,.327),(.083,.313,.325)],trim,10)
    diamond((0,-.313,1.57),.061,.102,trim)
    diamond((0,-.342,1.57),.031,.067,glint)
    if hero:
        orb((0,.101,1.754),(.07,.136,.104),'Sea')
        loft((0,.055,1.755),[(0,.089,.112),(.147,.097,.17,0,.135),(.091,.025,.065,0,.438)],'Jade',6)
        for s in [-1,1]:
            rod((.26*s,0,1.51),(.36*s,.13,1.74),.075,'Gold',5,.006)
    elif king:
        loft((0,0,1.48),[(.1,.35,.35),(.19,.4,.4)],'Gold',10)
        for i in range(9):
            a=i*2*PI/9
            x,y=math.sin(a),-math.cos(a)
            rod((.32*x,.32*y,1.6),(.52*x,.52*y,2.13 if i%2==0 else 1.93),.113,'Gold',5,.006)
        diamond((0,-.39,1.71),.105,.21,'Fire')
        diamond((0,-.43,1.71),.057,.113,'Hot')
    else:
        for s in [-1,1]:
            rod((s*.234,0,1.59),(s*.382,0,1.68),.095,trim,6,.063)
            rod((s*.382,0,1.68),(s*.41,-.025,1.95 if chief else 1.802),.063,trim,6,.003)
        if chief:
            rod((0,0,1.68),(0,0,2.02),.087,'Vermilion',5,.01)
    animate(rig)
    export(rig)
    save(kind)
    clear()

if '--phase12' in sys.argv:
    start('BridgeGully')
    box((0,0,.01),(2.56,3.90,.065),'Lake',bevel=.08)
    for i in range(11):
        x=rng.uniform(-.94,.94)
        y=-1.67+i*.335
        box((x,y,.048),(rng.uniform(.32,.6),.044,.01),'Sea' if i%3 else 'Foam',(0,0,.13),.013)
    for side in [-1,1]:
        for i in range(5):
            rock=(side*(1.12+rng.uniform(-.05,.08)),(i-2)*.76,.16)
            orb(rock,(.37,.51,.31),'Rock' if i%2 else 'Slate',.12)
        box((0,side*1.90,.042),(2.63,.36,.12),'Stone',bevel=.10)
        x=side*1.22
        y=side*2.18
        box((x,y,.13),(.45,.42,.29),'Rock',bevel=.09)
        box((x,y,.9),(.14,.14,1.37),'Bark',bevel=.03)
        box((x,y,1.51),(.19,.19,.13),'Gold',bevel=.02)
        box((x-side*.27,y,1.31),(.59,.075,.28),'Sea',bevel=.03)
    export()

    start('BridgeWreckage')
    for side in [-1,1]:
        for i in range(3):
            box((side*.12,side*(1.66-i*.30),.11-i*.031),(1.98-i*.20,.27,.14),'Bark' if i%2 else 'Wood',
                (side*.11*i,0,side*.035*i),.045)
        for x in [-.91,.91]:
            box((x,side*1.51,.51),(.18,.18,1.04),'Bark',(side*.16,0,0),.03)
        box((0,side*1.52,.72),(2.10,.14,.18),'Wood',(0,side*.12,0),.03)
        for x in [-.63,.63]:
            box((x,side*1.52,.72),(.11,.17,.22),'Iron',(0,side*.12,0),.018)
    export().location.x=4

    start('BridgeDeck')
    for i in range(13):
        box((0,(i-6)*.32,.071),(2.25,.313,.122),'Wood' if i%3 else 'Sand',bevel=.025)
    for side in [-1,1]:
        box((side*1.06,0,.18),(.17,4.15,.19),'Bark',bevel=.028)
        for y in [-1.62,0,1.62]:
            box((side*1.05,y,.52),(.16,.17,1.03),'Bark',bevel=.027)
            box((side*1.05,y,.91),(.199,.209,.099),'Gold',bevel=.018)
        box((side*1.05,0,.77),(.135,3.36,.139),'Wood',bevel=.026)
    export().location.x=8
    save('BrokenBridge')
    sys.exit(0)

if '--phase6' in sys.argv:
    MODELS=MODELS/'Resources'
    start('TrainingPost')
    loft((0,0,0),[(0,.51,.51),(.16,.51,.51),(.22,.41,.41)],'Rock',8)
    box((0,0,.98),(.21,.21,1.65),'Bark',bevel=.025)
    for side in [-1,1]:
        rod((side*.34,0,.16),(0,0,.68),.078,'Wood',6)
        box((side*.51,0,1.26),(.46,.15,.15),'Wood',bevel=.018)
        box((side*.66,0,1.26),(.095,.18,.18),'Gold')
    for z in [.31,.65,1.8]:
        box((0,0,z),(.245,.245,.09),'Gold')
    for y,r,col in [(0,.565,'Bark'),(-.12,.53,'Gold'),(-.17,.475,'Red'),
                    (-.205,.35,'Ivory'),(-.24,.24,'Red'),(-.275,.125,'Wine')]:
        rod((0,y,1.24),(0,y-.125 if y==0 else y-.054,1.24),r,col,16)
    diamond((0,-.335,1.24),.093,.135,'Sun')
    export()
    save('TrainingPost')
    sys.exit(0)

if '--phase4' in sys.argv:
    # Repair kit shares the ColdForge ground pivot. Keep its original stonework intact.
    MODELS=MODELS/'Resources'
    start('Forgework')
    for z,r,h in [(1.76,1.26,.095),(2.48,.715,.12),(3.37,.694,.112),(3.52,.59,.09)]:
        loft((0,0,z),[(0,r,r),(h,r,r)],'Gold',10)
    loft((0,0,3.605),[(0,.49,.49),(.02,.49,.49)],'Fire',10)
    for i in range(8):
        a=i*PI/4
        box((.598*math.sin(a),-.598*math.cos(a),3.6),(.245,.19,.32),'Iron',(0,0,a),.04)
    for s in [-1,1]:
        rod((s*.49,-.47,2.54),(s*.83,-.9,1.85),.086,'Gold')
        box((s*.84,-1.27,.65),(.12,.19,.72),'Gold',bevel=.033)
        diamond((s*.84,-1.38,.72),.096,.163,'Sun')
    diamond((0,-.91,2.13),.247,.358,'Gold')
    diamond((0,-1.04,2.13),.16,.25,'Hot')
    box((0,-1.32,.774),(1.15,.08,.92),'Vermilion',bevel=.03)
    for i,h in enumerate([.54,.81,1.04,.65,.78]):
        x=(i-2)*.223
        loft((x,-1.43,.39),[(0,.2,.14),(.36*h,.18,.13),(.68*h,.1,.085,.05,0),
                            (h,.012,.012,-.04,0)],'Fire',6)
        diamond((x,-1.57,.56),.123,h*.45,'Hot')
    box((0,-1.602,.28),(1.78,.12,.14),'Gold',bevel=.03)
    # Tongs, a glowing billet and a smith's hammer on the anvil.
    box((-1.28,-1.07,.995),(.47,.19,.09),'Fire',(0,0,.22),.04)
    for s in [-1,1]:
        rod((-1.38,-1.07+s*.09,1.04),(-1.91,-1.05-s*.17,1.025),.029,'Iron')
    rod((-.94,-1.25,1.065),(-1.14,-.84,1.065),.047,'Wood')
    box((-.94,-1.25,1.08),(.32,.14,.195),'Silver',(0,0,.39),.027)
    export()
    save('Forgework')
    sys.exit(0)

if '--phase3' in sys.argv:
    character('CinderKing')
    sys.path.insert(0,str(ROOT/'Tools'))
    from journey_art import build
    build(start,box,loft,orb,rod,diamond,export)
    save('ColdEmber')
    sys.exit(0)

for name in ('Warden','Hollow','Sentinel'):
    character(name)

def equipment():
    global MODELS
    original=MODELS
    MODELS=original/'Resources'
    MODELS.mkdir(exist_ok=True)
    start('Longbow')
    for sign in [-1,1]:
        rod((0,0,0),(0,0,.19*sign),.04,'Leather')
        rod((0,0,.17*sign),(0,.08,.49*sign),.055,'Gold',7,.039)
        rod((0,.08,.49*sign),(0,.31,.76*sign),.04,'Azure',7,.021)
        rod((0,.31,.76*sign),(0,.255,.87*sign),.037,'Sun',6,.003)
        rod((0,.31,.76*sign),(0,.31,0),.008,'Rune')
    export().location.x=-2
    start('Staff')
    rod((0,0,-.61),(0,0,.78),.038,'Leather',8,.055)
    for z in [-.6,.22,.68,.76]:
        rod((0,0,z),(0,0,z+.05),.065,'Gold')
    for sign in [-1,1]:
        rod((0,0,.76),(.17*sign,0,.94),.054,'Sun')
        rod((.17*sign,0,.94),(.12*sign,0,1.12),.046,'Gold',6,.004)
    diamond((0,0,1),.115,.205,'Rune')
    export().location.x=-1
    for i,color in enumerate(['Fire','Jade']):
        start(['Crown','Visor'][i])
        loft((0,0,0),[(.26,.335,.35),(.33,.326,.34)],'Gold' if not i else 'Iron',10)
        for sign in [-1,1]:
            rod((.27*sign,0,.28),(.47*sign,.07,.55-i*.18),.085,color,6,.005)
        export().location.x=i
        start(['Mantle','Cuirass'][i])
        loft((0,0,0),[(-.06,.268,.203),(.23,.36,.269),(.32,.317,.251)],'Wine' if not i else 'Iron',10)
        diamond((0,-.282,.195),.124,.14,color)
        export().location=(i,1,0)
        start(['Ember','Dew'][i])
        diamond((0,.155,-.436),.14,.206,color)
        diamond((0,.19,-.436),.07,.124,'Sun')
        export().location=(i,2,0)
    start('Greave')
    loft((0,0,0),[(-.181,.135,.135),(-.065,.15,.15),(.017,.14,.145)],'Jade')
    export().location.x=2
    start('Loot')
    diamond((0,0,.48),.18,.31,'Sun')
    diamond((0,-.05,.48),.108,.205,'Rune')
    rod((0,0,.015),(0,0,.22),.023,'Gold')
    export().location=(2,1,0)
    save('Equipment')
    clear()
    MODELS=original

equipment()
if '--phase2' in sys.argv:
    sys.exit(0)

def weapon(name):
    start(name)
    heavy=name=='Maul'
    rod((0,0,-.22),(0,0,.83 if heavy else .29),.046,'Leather')
    orb((0,0,-.218),(.071,.071,.079),'Gold')
    if heavy:
        box((0,0,.91),(.37,.55,.338),'Iron',bevel=.056)
        for s in [-1,1]:
            box((0,s*.257,.91),(.395,.108,.376),'Gold',bevel=.043)
            box((s*.185,0,.91),(.023,.161,.161),'Fire',(.785,0,0))
        rod((0,0,1.07),(0,0,1.22),.089,'Vermilion',5,.006)
    else:
        box((0,0,.174),(.55,.105,.075),'Gold',bevel=.044)
        for s in [-1,1]:
            rod((s*.186,0,.167),(s*.302,0,.287),.073,'Sun',5,.017)
        diamond((0,-.043,.207),.089,.128,'Gold')
        diamond((0,-.072,.207),.056,.077,'Rune')
        loft((0,0,0),[(.21,.119,.039),(.38,.153,.051),(1.058,.089,.033),(1.294,.001,.001)],'Silver',4)
        for s in [-1,1]:
            diamond((0,s*.033,.651),.037,.35,'Rune')
    return export()

weapon('Starblade').location.x=-.54
weapon('Maul').location.x=.54
save('Armory')
clear()

# A modular kit, laid out as an editable model sheet in the source file.
kit=[]
def prop():
    item=export()
    ix=len(kit)
    item.location=((ix%4)*5,(ix//4)*5,0)
    kit.append(item)

for gold in [False,True]:
    start('Rowan' if gold else 'Oak')
    rod((0,0,-.12),(.12,0,2.48),.327,'Bark',8,.159)
    for i in range(5):
        ang=i*PI*.4
        x,y=math.cos(ang),math.sin(ang)
        rod((0,0,.54),(x*.65,y*.65,.018),.188,'Bark',6,.045)
        rod((0,0,1.24),(x*.79,y*.79,2.62),.154,'Bark',6,.056)
        orb((x*.874,y*.874,2.63+.22*(i%2)),(1.02,.99,1.041),('Autumn' if i%2 else 'Amber') if gold else ('Pine' if i%2 else 'Moss'),.217)
    orb((0,0,3.56),(1.39,1.297,1.249),'Amber' if gold else 'Leaf',.175)
    prop()

start('Outcrop')
for x,y,k in [(0,0,1),(.532,.089,.51),(-.45,.157,.66)]:
    loft((x,y,0),[(-.175,.71*k,.627*k),(.361*k,.68*k,.599*k),(.825*k,.407*k,.348*k)],'Stone' if k==1 else 'Rock',7,(.1,.18,0),.114,.196)
prop()

start('Tuft')
for i in range(7):
    a=i*.898
    c,s=math.cos(a),math.sin(a)
    h=rng.uniform(.26,.63)
    loft((.051*c,.051*s,-.034),[(0,.079,.036),(h*.57,.059,.029,.11,0),(h,.004,.004,.314,0)],['Lime','Leaf','Moss'][i%3],4,(0,0,a))
prop()

start('Wildflower')
for i in range(5):
    x,y,h=rng.uniform(-.27,.27),rng.uniform(-.26,.26),rng.uniform(.178,.36)
    rod((0,0,0),(x,y,h),.015,'Moss',4)
    orb((x,y,h),(.071,.071,.05),'Bloom' if i%2 else 'Petal',.1,5)
prop()

start('Causeway')
loft((0,0,0),[(-.07,.68,.49),(.037,.65,.48),(.062,.591,.416)],'Tile',7,rough=.148)
prop()
start('Pillar')
for h,w,d,col in [(.154,1.02,.305,'Rock'),(.411,.883,.21,'Ledge'),(1.146,.67,1.26,'Stone'),(1.76,.79,.165,'Gold'),(1.96,.983,.241,'Ledge'),(2.14,.81,.145,'Stone')]:
    box((0,0,h),(w,w,d),col,bevel=.095)
for y in (-.342,.342):
    box((0,y,1.124),(.226,.036,.877),'Rock',bevel=.016)
    diamond((0,y*1.067,1.124),.118,.26,'Rune')
orb((.16,.11,2.19),(.418,.39,.138),'Moss')
prop()

start('Barricade')
for i in range(3):
    for j in range(2):
        box(((j-.5)*1.241+(i%2)*.041,0,i*.382+.168),(1.21,.769,.367),'Stone' if i!=2 else 'Ledge',(0,0,rng.uniform(-.041,.041)),.069)
orb((-.5,.054,1.122),(.642,.427,.161),'Moss')
prop()

start('Supplies')
box((0,0,.43),(.886,.879,.848),'Wood',bevel=.039)
for s in [-1,1]:
    for z in [.088,.818]:
        box((0,s*.447,z),(.989,.088,.126),'Sand')
        box((s*.443,0,z),(.101,.898,.126),'Sand')
    for j in [-1,1]:
        box((s*.424,j*.423,.443),(.104,.119,.843),'Leather')
    box((0,s*.453,.416),(.111,.091,1.044),'Sand',(0,.945,0))
box((0,0,.89),(.108,1.12,.067),'Sand',(0,0,-.81))
prop()

start('Hearth')
loft((0,0,0),[(0,1.09,1.09),(.125,1.042,1.042),(.192,.814,.814)],'Rock',12)
for i in range(10):
    a=i*PI*.2
    box((.676*math.cos(a),.676*math.sin(a),.215),(.265,.381,.221),'Ledge',(0,0,a),.055)
    rod((.418*math.cos(a),.418*math.sin(a),.217),(0,0,.721),.073,'Wood',6)
for i in range(4):
    a=i*PI*.5
    loft((.133*math.cos(a),.133*math.sin(a),.35),[(0,.261,.22),(.296,.201,.178),(.833 if i==0 else .567,.001,.001,.094,0)],'Fire' if i%2 else 'Hot',6,(0,.16,a))
prop()

start('Waymark')
rod((0,0,-.08),(0,0,2.783),.074,'Wood',8)
rod((-.18,0,2.53),(1.046,0,2.53),.054,'Gold',8)
box((.504,0,1.904),(.741,.047,1.183),'Red')
diamond((.503,0,1.33),.372,.341,'Red')
for s in [-1,1]:
    diamond((.505,s*.032,1.939),.23,.363,'Sun')
    diamond((.504,s*.093,1.94),.12,.221,'Wine')
prop()

start('StoneRing')
for j in range(28):
    a,b=j*PI/14,(j+.936)*PI/14
    solid([(math.cos(t)*r,math.sin(t)*r,z) for z in [-.021,.014] for t,r in [(a,.925),(a,1),(b,1),(b,.925)]],
          [(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'Sun')
prop()

start('Island')
# Tile surface with irregular sunlit and shaded grass facets, plus a deep rock skirt.
for x in range(-12,12,2):
    for y in range(-18,18,2):
        def point(x,y):
            randomizer=random.Random((x+45)*417+y)
            return x+randomizer.uniform(-.43,.43),y+randomizer.uniform(-.43,.43),0
        p=[point(x+i,y+j) for i,j in [(0,0),(2,0),(2,2),(0,2)]]
        col=rng.choices(['Grass','Fern','Moss'],[7,1,3])[0]
        solid(p,[(0,1,2),(2,3,0)], [col,col if rng.random()<.77 else 'Grass'])
box((0,0,-2.01),(23.91,35.89,3.99),'Rock',bevel=.48)
prop()

start('Path')
loft((0,0,0),[(-.024,1,1),(.009,.979,.979)],'Dirt',10,rough=.136)
prop()
save('Outpost')
