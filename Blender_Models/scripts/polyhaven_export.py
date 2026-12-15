import bpy, os
SRC = '/home/claude/src'
OUT = '/home/claude/out'
os.makedirs(f'{OUT}/Models', exist_ok=True); os.makedirs(f'{OUT}/Textures', exist_ok=True)
JOBS = {
    'food_apple_01_4k': {'food_apple_01': 'PH_Apple'},
    'food_avocado_01_4k': {'food_avocado_01': 'PH_Avocado'},
    'long_life_food_4k': {'long_life_food_beans': 'PH_Beans', 'long_life_food_milk': 'PH_Milk',
                          'long_life_food_sardines': 'PH_Sardines', 'long_life_food_tomatoes': 'PH_Tomatoes'},
    'russian_food_cans_01_4k': {'russian_food_cans_01_can_cond': 'PH_CanMilk',
                                'russian_food_cans_01_can_fish': 'PH_CanFish',
                                'russian_food_cans_01_salt_box': 'PH_SaltBox'},
    'wooden_cutting_board_4k': {'wooden_cutting_board': 'PH_CuttingBoard'},
}
for blend, objs in JOBS.items():
    bpy.ops.wm.open_mainfile(filepath=f'{SRC}/{blend}.blend/{blend}.blend')
    for src, dst in objs.items():
        o = bpy.data.objects[src]
        bpy.ops.object.select_all(action='DESELECT')
        o.select_set(True); bpy.context.view_layer.objects.active = o
        o.parent = None
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        o.location = (0, 0, 0)
        # put origin at bottom centre
        zs = [v.co.z for v in o.data.vertices]; xs = [v.co.x for v in o.data.vertices]; ys = [v.co.y for v in o.data.vertices]
        off = ((max(xs) + min(xs)) / 2, (max(ys) + min(ys)) / 2, min(zs))
        for v in o.data.vertices:
            v.co.x -= off[0]; v.co.y -= off[1]; v.co.z -= off[2]
        o.name = dst + '__Tex'
        bpy.ops.export_scene.fbx(filepath=f'{OUT}/Models/{dst}.fbx', use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                                 bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False,
                                 bake_anim=False, path_mode='STRIP')
        print('OK', dst)

# normal maps EXR -> PNG 1024
import glob
for f in glob.glob(f'{SRC}/*/textures/*_nor_gl_4k.exr'):
    base = os.path.basename(f).replace('_nor_gl_4k.exr', '')
    if 'brick' in base: continue
    img = bpy.data.images.load(f)
    img.colorspace_settings.name = 'Non-Color'
    img.scale(1024, 1024)
    img.filepath_raw = f'{OUT}/Textures/{base}_normal.png'
    img.file_format = 'PNG'
    img.save()
    print('NRM', base)
