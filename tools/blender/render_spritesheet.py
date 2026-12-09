"""Render a whole 6x4 atlas in one deterministic orthographic Blender scene."""
import bpy, math, json
from pathlib import Path
from mathutils import Vector, Matrix
from generate_proxy_rig import build

def render(asset, root):
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    scene=bpy.context.scene
    scene.render.engine='BLENDER_WORKBENCH'
    scene.display.shading.light='STUDIO'; scene.display.shading.color_type='OBJECT'
    scene.display.shading.show_shadows=True; scene.render.film_transparent=True
    size=asset['frameSize']; scene.render.resolution_x=6*size; scene.render.resolution_y=4*size; scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'; scene.render.image_settings.color_mode='RGBA'
    # Camera-facing layout ensures frame boundaries align with atlas cells.
    up=Vector((0,math.sin(math.radians(25)),math.cos(math.radians(25))))
    for row in range(4):
        for col in range(6):
            # The unused idle cells remain transparent.
            if row==0 and col>=4: continue
            p=Vector(((col-2.5)*2.2,0,0))+up*((1.5-row)*2.2)
            before=set(bpy.context.scene.objects)
            build(asset,p,row,col)
            bpy.context.view_layer.update()
            parts=[obj for obj in bpy.context.scene.objects if obj not in before]
            # Animate the proxy silhouette within its cell. The same deterministic
            # poses are used for every render and can later be replaced with rigs.
            if row == 3 and asset['category'] != 'Towers':
                angle=-math.radians(78)*col/5
                transform=Matrix.Translation(p) @ Matrix.Rotation(angle, 4, 'Y') @ Matrix.Translation(-p)
                for obj in parts: obj.matrix_world=transform @ obj.matrix_world
            elif row == 1 and asset['category'] == 'Towers':
                for obj in parts:
                    if obj.name.startswith('SM_barrel'): obj.rotation_euler.y += .12*math.sin(col*math.pi/3)
            elif row == 3 and asset['category'] == 'Towers':
                for obj in parts: obj.location.z += .08*col/5
            elif row == 2:
                for obj in parts:
                    if obj.name.startswith('SM_arm') or obj.name.startswith('SM_barrel'):
                        obj.rotation_euler.y -= math.sin(col*math.pi/5)*.6
            elif row == 0:
                for obj in parts: obj.location.z += .025*math.sin(col*math.pi/2)
    bpy.ops.object.camera_add(location=(0,-30*math.cos(math.radians(25)),30*math.sin(math.radians(25))))
    cam=bpy.context.object; cam.name='Camera_Atlas'; cam.rotation_euler=(Vector((0,0,0))-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.type='ORTHO'; cam.data.ortho_scale=6*2.2
    scene.camera=cam
    target=root/'Assets'/'Art'/'Sprites'/asset['category']; target.mkdir(parents=True,exist_ok=True)
    scene.render.filepath=str(target/(asset['id']+'_sheet.png'))
    bpy.ops.render.render(write_still=True)
    descriptor={'id':asset['id'],'frameWidth':size,'frameHeight':size,'fps':12,'pivot':{'x':.5,'y':.15},'clips':{name:{'row':row,'frames':count,'loop':loop} for row,(name,count,loop) in enumerate(([('idle',4,True),('active',6,True),('attack',6,False),('upgrade',6,False)] if asset['category']=='Towers' else [('idle',4,True),('walk',6,True),('attack',6,False),('death',6,False)]))}}
    (target/(asset['id']+'_sheet.json')).write_text(json.dumps(descriptor,indent=2)+'\n',encoding='utf8')

