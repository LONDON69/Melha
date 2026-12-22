# Melha - Blender models (Blender 5.3)
# Builds every custom model for the game, exports one FBX per model,
# saves Melha_Models.blend and renders a preview line-up.
import bpy, bmesh, math, os, sys, json
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else '/home/claude/out'
os.makedirs(OUT + '/Models', exist_ok=True)

# material key -> (rgb, metallic, roughness, alpha, emission)
MATS = {
    'Salt':      ((0.95, 0.97, 1.00), 0.0, 0.25, 1.0, 0.0),
    'Eye':       ((0.02, 0.02, 0.03), 0.0, 0.20, 1.0, 0.0),
    'EyeShine':  ((1.00, 1.00, 1.00), 0.0, 0.20, 1.0, 1.0),
    'Cheek':     ((1.00, 0.45, 0.55), 0.0, 0.60, 1.0, 0.0),
    'Mouth':     ((0.25, 0.05, 0.08), 0.0, 0.50, 1.0, 0.0),
    'Glass':     ((0.80, 0.93, 1.00), 0.0, 0.05, 0.25, 0.0),
    'Metal':     ((0.85, 0.86, 0.88), 1.0, 0.18, 1.0, 0.0),
    'Hole':      ((0.03, 0.03, 0.03), 0.0, 0.60, 1.0, 0.0),
    'SaltFill':  ((0.97, 0.97, 0.97), 0.0, 0.85, 1.0, 0.0),
    'Sugar':     ((1.00, 0.88, 0.55), 0.0, 0.20, 1.0, 0.6),
    'Water':     ((0.25, 0.60, 1.00), 0.0, 0.05, 0.60, 0.0),
    'Steel':     ((0.75, 0.77, 0.80), 1.0, 0.28, 1.0, 0.0),
    'Handle':    ((0.08, 0.06, 0.05), 0.0, 0.55, 1.0, 0.0),
    'PanBlack':  ((0.06, 0.06, 0.07), 0.3, 0.45, 1.0, 0.0),
    'BaseRed':   ((0.85, 0.12, 0.12), 0.0, 0.35, 1.0, 0.0),
    'Knob':      ((0.10, 0.10, 0.11), 0.2, 0.40, 1.0, 0.0),
    'Ceramic':   ((0.95, 0.95, 0.92), 0.0, 0.15, 1.0, 0.0),
    'CupTeal':   ((0.10, 0.62, 0.62), 0.0, 0.30, 1.0, 0.0),
}

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def material(key):
    m = bpy.data.materials.get(key)
    if m: return m
    rgb, met, rough, alpha, emis = MATS[key]
    m = bpy.data.materials.new(key)
    if m.node_tree is None:
        m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value = (*rgb, 1)
    p.inputs['Metallic'].default_value = met
    p.inputs['Roughness'].default_value = rough
    if alpha < 1:
        p.inputs['Alpha'].default_value = alpha
        try: p.inputs['Transmission Weight'].default_value = 0.6 if key == 'Glass' else 0.3
        except Exception: pass
    if emis > 0:
        p.inputs['Emission Color'].default_value = (*rgb, 1)
        p.inputs['Emission Strength'].default_value = emis
    m.diffuse_color = (*rgb, alpha)
    return m

def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o

def finish(o, name, mat, smooth=True, angle=40):
    """apply modifiers + transforms, assign material, name Part__Mat"""
    activate(o)
    for mod in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.name = o.data.name = f'{name}__{mat}'
    o.data.materials.clear()
    o.data.materials.append(material(mat))
    if smooth:
        try: bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
        except Exception: bpy.ops.object.shade_smooth()
    else:
        bpy.ops.object.shade_flat()
    return o

def bevel(o, w, segs=3):
    m = o.modifiers.new('bev', 'BEVEL'); m.width = w; m.segments = segs
    m.limit_method = 'ANGLE'
    return o

def solidify(o, t):
    m = o.modifiers.new('sol', 'SOLIDIFY'); m.thickness = t; m.offset = 0
    return o

def box(x0, x1, y0, y1, z0, z1):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.object
    o.scale = (x1 - x0, y1 - y0, z1 - z0)
    o.location = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o

def cyl(r, z0, z1, verts=32, loc=(0, 0), rot=None, r_top=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=z1 - z0,
                                        location=(loc[0], loc[1], (z0 + z1) / 2))
    o = bpy.context.object
    if r_top is not None:
        me = o.data
        for v in me.vertices:
            if v.co.z > 0:
                v.co.x *= r_top / r; v.co.y *= r_top / r
    if rot:
        o.rotation_euler = rot
    return o

def sphere(r, loc, scale=(1, 1, 1), segs=24, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=r, location=loc)
    o = bpy.context.object; o.scale = scale
    return o

def lathe(prof, segs=48, name='lathe'):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    vs = [bm.verts.new((r, 0, z)) for r, z in prof]
    es = [bm.edges.new((vs[i], vs[i + 1])) for i in range(len(vs) - 1)]
    bmesh.ops.spin(bm, geom=vs + es, cent=(0, 0, 0), axis=(0, 0, 1),
                   angle=2 * math.pi, steps=segs)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    return o

def delete_verts(o, pred):
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if pred(v.co)], context='VERTS')
    bm.to_mesh(o.data); bm.free()

def polygon_prism(pts_xz, thick):
    me = bpy.data.meshes.new('prism'); bm = bmesh.new()
    vs = [bm.verts.new((x, -thick / 2, z)) for x, z in pts_xz]
    f = bm.faces.new(vs)
    r = bmesh.ops.extrude_face_region(bm, geom=[f])
    nv = [g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=nv, vec=(0, thick, 0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('prism', me); bpy.context.collection.objects.link(o)
    return o

def join(objs, name, mat, smooth=True, angle=40):
    objs = [finish(o, f'tmp{i}', mat, smooth, angle) for i, o in enumerate(objs)]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.object
    o.name = o.data.name = f'{name}__{mat}'
    return o

# ---------------------------------------------------------------- models
def m_SaltGrain():
    body = box(-.5, .5, -.5, .5, 0, 1); bevel(body, .13, 4)
    finish(body, 'Body', 'Salt', angle=50)
    eyes = [sphere(.115, (x, -.47, .62), (1, .55, 1.15)) for x in (-.2, .2)]
    join(eyes, 'Eyes', 'Eye')
    shine = [sphere(.04, (x + .035, -.53, .67), (1, .6, 1)) for x in (-.2, .2)]
    join(shine, 'Shine', 'EyeShine')
    cheeks = [sphere(.08, (x, -.495, .45), (1, .3, .7)) for x in (-.34, .34)]
    join(cheeks, 'Cheeks', 'Cheek')
    bpy.ops.mesh.primitive_torus_add(major_radius=.09, minor_radius=.024,
                                     major_segments=32, minor_segments=8)
    mouth = bpy.context.object
    delete_verts(mouth, lambda c: c.y > 0.01)
    mouth.rotation_euler = (math.radians(90), 0, 0)
    mouth.location = (0, -.505, .46)
    finish(mouth, 'Mouth', 'Mouth')

def m_SaltShaker():
    body = cyl(3, 0, 8, verts=12, r_top=2.75); bevel(body, .12, 2)
    finish(body, 'Body', 'Glass', smooth=False)
    fill = cyl(2.6, .25, 5.2, verts=24, r_top=2.45)
    finish(fill, 'Fill', 'SaltFill')
    cap = cyl(2.85, 8, 9.3, verts=40)
    dome = sphere(2.85, (0, 0, 9.3), (1, 1, .38), segs=40, rings=20)
    delete_verts(dome, lambda c: c.z < -0.01)
    rim = cyl(2.95, 8, 8.35, verts=40)
    join([cap, dome, rim], 'Cap', 'Metal', angle=50)
    holes = []
    pts = [(0, 0)] + [(1.35 * math.cos(a), 1.35 * math.sin(a)) for a in [i * math.pi / 3 for i in range(6)]]
    for x, y in pts:
        r = math.hypot(x, y)
        z = 9.3 + .38 * math.sqrt(max(0, 2.85 ** 2 - r ** 2))
        h = cyl(.24, z - .12, z + .06, verts=12, loc=(x, y))
        holes.append(h)
    join(holes, 'Holes', 'Hole')

def m_Sugar():
    o = box(-.5, .5, -.5, .5, 0, 1); bevel(o, .09, 3)
    finish(o, 'Crystal', 'Sugar', smooth=False)

def m_WaterDrop():
    o = sphere(1, (0, 0, 0), segs=32, rings=20)
    for v in o.data.vertices:
        c = v.co
        if c.z > 0:
            f = 1 - c.z * 0.92
            c.x *= f; c.y *= f; c.z *= 1.9
    o.location = (0, 0, 1)
    finish(o, 'Drop', 'Water', angle=80)

def m_Tap():
    base = cyl(2.6, 0, 1.6, verts=40); plate = cyl(3.6, 0, .5, verts=40)
    bevel(plate, .15, 2)
    # pipe as curve
    cu = bpy.data.curves.new('pipe', 'CURVE'); cu.dimensions = '3D'
    cu.bevel_depth = 1.05; cu.bevel_resolution = 6; cu.use_fill_caps = True
    sp = cu.splines.new('POLY')
    pts = [(0, 0, 1.0), (0, 0, 20)]
    for i in range(1, 25):
        a = math.pi * i / 24
        pts.append((0, -6 + 6 * math.cos(a), 20 + 6 * math.sin(a)))
    pts.append((0, -12, 17.5))
    sp.points.add(len(pts) - 1)
    for p, c in zip(sp.points, pts): p.co = (*c, 1)
    pipe = bpy.data.objects.new('pipe', cu); bpy.context.collection.objects.link(pipe)
    activate(pipe); bpy.ops.object.convert(target='MESH'); pipe = bpy.context.object
    lever = cyl(.55, 0, 6.5, verts=16, rot=(0, math.radians(80), 0))
    lever.location = (3.4, 0, 16.5)
    knob = sphere(.95, (6.6, 0, 17.6))
    collar = cyl(1.45, 15.5, 17.5, verts=32)
    join([base, plate, pipe, lever, knob, collar], 'Faucet', 'Metal', angle=50)
    tip = cyl(1.3, 16.6, 17.8, verts=32, loc=(0, -12))
    finish(tip, 'SpoutTip', 'Metal')

def m_Knife():
    edge = [(x, 3.7 * (x / 21) ** 3.2) for x in [0, 3, 6, 9, 12, 14, 16, 17.5, 19, 20.2, 21]]
    spine = [(19.5, 3.95), (17, 4.15), (0, 4.2)]
    blade = polygon_prism(edge + spine, .22); bevel(blade, .05, 1)
    finish(blade, 'Blade', 'Steel', smooth=False)
    bolster = box(-1.2, 0, -.45, .45, .6, 4.2); bevel(bolster, .2, 2)
    rivets = [cyl(.28, -.7, .7, verts=12, loc=(0, 0), rot=(math.radians(90), 0, 0)) for _ in range(3)]
    for r, x in zip(rivets, (-3.5, -6, -8.5)): r.location = (x, 0, 2.5)
    join([bolster] + rivets, 'Steel', 'Steel', angle=50)
    handle = box(-10, -1.2, -.6, .6, 1.2, 3.8); bevel(handle, .45, 3)
    finish(handle, 'Handle', 'Handle', angle=50)
    # pivot at the middle of the knife
    for o in bpy.data.objects:
        if o.type == 'MESH':
            o.data.transform(Matrix.Translation((-5.5, 0, 0)))

def m_FryingPan():
    prof = [(0, 0), (9.0, 0), (10.0, .25), (11.0, 1.3), (11.8, 2.8), (12.1, 3.3)]
    pan = lathe(prof, 64); solidify(pan, .4)
    finish(pan, 'Pan', 'PanBlack', angle=50)
    h = cyl(.75, 0, 15, verts=16, rot=(0, math.radians(80), 0))
    h.location = (19, 0, 3.6)
    cap = sphere(.9, (26.4, 0, 4.9))
    join([h, cap], 'Handle', 'Handle')
    bracket = box(11.4, 13, -1, 1, 2.2, 3.4); bevel(bracket, .25, 2)
    finish(bracket, 'Bracket', 'Steel')

def m_Mixer():
    base = box(-5, 5, -5, 5, 0, 7); bevel(base, 1.2, 4)
    finish(base, 'Base', 'BaseRed', angle=50)
    knob = cyl(1.3, -.6, 0, verts=24, rot=(math.radians(90), 0, 0)); knob.location = (0, -5.2, 3.5)
    collar = cyl(4.4, 7, 8.6, verts=40)
    lid = cyl(5.25, 21, 22, verts=40); top = cyl(1.4, 22, 23, verts=24)
    grip = box(5, 6.6, -.8, .8, 10, 19); bevel(grip, .5, 2)
    join([knob, collar, lid, top, grip], 'Parts', 'Knob', angle=50)
    jar = cyl(4.1, 8.6, 21, verts=40, r_top=5.1)
    me = jar.data
    finish(jar, 'Jar', 'Glass')
    blades = []
    for i in range(4):
        b = box(0, 3.2, -.35, .35, -.04, .04)
        b.rotation_euler = (math.radians(15 if i % 2 else -15), 0, math.radians(90 * i))
        b.location = (0, 0, 9.4)
        blades.append(b)
    hub = cyl(.6, 8.6, 9.8, verts=16)
    join(blades + [hub], 'Blades', 'Steel', smooth=False)

def m_Plate():
    prof = [(0, 0), (7.5, 0), (8.5, .2), (11.0, 1.0), (11.8, 1.3)]
    p = lathe(prof, 64); solidify(p, .35)
    finish(p, 'Plate', 'Ceramic', angle=50)

def m_Spoon():
    bowl = sphere(1, (0, 0, 0), (3.2, 2.2, 1.0), segs=32, rings=16)
    delete_verts(bowl, lambda c: c.z > 0.05)
    bowl.location = (0, 0, 1.0); solidify(bowl, .25)
    handle = box(0, 15, -.55, .55, -.18, .18); bevel(handle, .15, 2)
    handle.rotation_euler = (0, math.radians(-6), 0); handle.location = (2.9, 0, 1.0)
    join([bowl, handle], 'Spoon', 'Steel', angle=50)

def m_Fork():
    handle = box(0, 14, -.55, .55, 0, .36); bevel(handle, .15, 2)
    head = box(-2.4, .2, -1.15, 1.15, 0, .3); bevel(head, .2, 2)
    tines = [box(-6.2, -2.2, y - .14, y + .14, 0, .3) for y in (-.95, -.32, .32, .95)]
    join([handle, head] + tines, 'Fork', 'Steel', angle=50)

def m_Mug():
    prof = [(0, 0), (4.0, 0), (4.3, .3), (4.4, 9), (3.95, 9.15), (3.8, .7), (0, .7)]
    mug = lathe(prof, 48)
    bpy.ops.mesh.primitive_torus_add(major_radius=2.6, minor_radius=.6,
                                     major_segments=32, minor_segments=12)
    h = bpy.context.object; h.rotation_euler = (math.radians(90), 0, 0); h.location = (4.6, 0, 4.8)
    join([mug, h], 'Mug', 'CupTeal', angle=50)


# ------------------------------------------------ Melha 2.0 models
MATS.update({
    'AntRed':   ((0.80, 0.16, 0.10), 0.0, 0.25, 1.0, 0.0),
    'AntDark':  ((0.22, 0.05, 0.05), 0.0, 0.35, 1.0, 0.0),
    'Sponge':   ((1.00, 0.80, 0.20), 0.0, 0.95, 1.0, 0.0),
    'Scrub':    ((0.18, 0.62, 0.32), 0.0, 0.95, 1.0, 0.0),
    'Cookie':   ((0.80, 0.52, 0.24), 0.0, 0.85, 1.0, 0.0),
    'Choco':    ((0.20, 0.09, 0.04), 0.0, 0.35, 1.0, 0.0),
    'WoodLight':((0.86, 0.62, 0.36), 0.0, 0.55, 1.0, 0.0),
    'FlagRed':  ((0.95, 0.22, 0.25), 0.0, 0.60, 1.0, 0.0),
    'Tray':     ((0.40, 0.42, 0.46), 0.9, 0.35, 1.0, 0.0),
})
def limb(p0, p1, r):
    a, b = Vector(p0), Vector(p1); d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=r, depth=d.length, location=(a + b) / 2)
    o = bpy.context.object; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = d.to_track_quat('Z', 'Y'); return o
def m_Ant():   # faces -Y like the hero
    join([sphere(.62,(0,.85,.72),(1,1.25,.95)), sphere(.36,(0,.12,.62)), sphere(.52,(0,-.62,.80),(1.05,.95,1))], 'Body', 'AntRed', angle=80)
    legs=[]
    for s in (-1,1):
        for y0,y1 in ((-.08,-.5),(.12,.15),(.32,.8)):
            legs += [limb((s*.2,y0,.6),(s*.75,(y0+y1)/2,.85),.055), limb((s*.75,(y0+y1)/2,.85),(s*1.02,y1,.02),.05)]
        legs += [limb((s*.18,-.85,1.2),(s*.36,-1.05,1.62),.04), sphere(.09,(s*.36,-1.05,1.64))]
    join(legs, 'Legs', 'AntDark', angle=60)
    join([sphere(.17,(s*.22,-1.0,.92),(1,.6,1.2)) for s in (-1,1)], 'White', 'EyeShine')
    join([sphere(.09,(s*.20,-1.10,.91),(1,.6,1.2)) for s in (-1,1)], 'Eyes', 'Eye')
    brows=[limb((s*.42,-1.02,1.22),(s*.08,-1.10,1.06),.045) for s in (-1,1)]
    join(brows, 'Brows', 'AntDark')
def m_Sponge():
    b=box(-2,2,-1.4,1.4,0,1.0); bevel(b,.18,3); finish(b,'Foam','Sponge',angle=50)
    t=box(-2,2,-1.4,1.4,1.0,1.35); bevel(t,.12,2); finish(t,'Top','Scrub',angle=50)
    import random; r=random.Random(3); hs=[]
    for _ in range(26):
        sd=r.choice((-1,1))
        if r.random()<.55: hs.append(sphere(r.uniform(.07,.15),(r.uniform(-1.7,1.7),sd*1.39,r.uniform(.2,.85)),(1,.35,1),12,6))
        else: hs.append(sphere(r.uniform(.07,.15),(sd*1.99,r.uniform(-1.1,1.1),r.uniform(.2,.85)),(.35,1,1),12,6))
    join(hs,'Pores','Cookie')
def m_Cookie():
    o=lathe([(0,0),(1.75,0),(1.98,.14),(2.0,.32),(1.8,.5),(1.0,.58),(0,.6)],40); finish(o,'Cookie','Cookie',angle=60)
    import random; r=random.Random(5); cs=[]
    for i in range(13):
        a=i*2.4; q=.45+1.15*math.sqrt(i/13); cs.append(sphere(r.uniform(.14,.23),(q*math.cos(a),q*math.sin(a),.52),(1,1,.7),12,8))
    join(cs,'Chips','Choco')
def m_RollingPin():   # along X, centred on the pivot
    b=cyl(.62,-4.2,4.2,verts=32); bevel(b,.12,3); b.rotation_euler=(0,math.radians(90),0); finish(b,'Pin','WoodLight',angle=50)
    hs=[]
    for s in (-1,1):
        h=cyl(.26,-.75,.75,verts=20); h.rotation_euler=(0,math.radians(90),0); h.location=(s*4.9,0,0); hs+=[h,sphere(.34,(s*5.65,0,0))]
    join(hs,'Handles','BaseRed',angle=50)
def m_Flag():
    p=cyl(.09,0,3.6,verts=14); base=cyl(.75,0,.22,verts=28); bevel(base,.08,2); k=sphere(.17,(0,0,3.66)); join([p,base,k],'Pole','WoodLight',angle=50)
    f=polygon_prism([(.08,3.5),(1.75,2.95),(.08,2.35)],.08); finish(f,'Cloth','FlagRed',smooth=False)
def m_Tray():
    b=box(-3,3,-3,3,0,.35); bevel(b,.16,3); finish(b,'Base','Tray',angle=50)
    r=[box(-3,3,s*2.85-.15,s*2.85+.15,.3,.62) for s in (-1,1)]+[box(s*2.85-.15,s*2.85+.15,-3,3,.3,.62) for s in (-1,1)]
    for o in r: bevel(o,.1,2)
    join(r,'Rim','Steel',angle=50)
MODELS = ['Ant','Sponge','Cookie','RollingPin','Flag','Tray']

def export_fbx(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'},
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE',
                             add_leaf_bones=False, bake_anim=False, path_mode='STRIP')

info = {}
for name in MODELS:
    reset()
    globals()['m_' + name]()
    objs = [o for o in bpy.data.objects if o.type == 'MESH']
    mn = Vector((1e9,) * 3); mx = Vector((-1e9,) * 3)
    for o in objs:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    info[name] = {'parts': sorted(o.name for o in objs),
                  'size': [round(a, 3) for a in (mx - mn)], 'min': [round(a, 3) for a in mn]}
    export_fbx(f'{OUT}/Models/{name}.fbx')
    bpy.ops.wm.save_as_mainfile(filepath=f'/home/claude/out/parts_{name}.blend')
    print('OK', name, info[name])

json.dump(info, open(f'{OUT}/models2_info.json', 'w'), indent=1)
json.dump(MATS, open(f'{OUT}/materials2.json', 'w'), indent=1)
