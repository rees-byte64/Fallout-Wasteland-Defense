"""Deterministic low-detail 3D blockouts for the sprite-sheet pipeline."""
import bpy
import math

def part(name, location, scale, color, kind='cube', angle=0):
    if kind == 'sphere': bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=6, location=location)
    else: bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj=bpy.context.object
    obj.name='SM_'+name
    obj.scale=scale
    obj.rotation_euler[1]=angle
    obj.color=(*color,1)
    return obj

def build(asset, origin, row, frame):
    x,y,z=origin
    name=asset['id']; cat=asset['category']
    # Deliberately rough silhouettes: these are replaceable art blockouts.
    palette=((0.34,0.41,0.25),(0.58,0.38,0.21),(0.26,0.37,0.40),(0.48,0.46,0.33))
    tone=palette[sum(map(ord,name))%len(palette)]
    dark=(0.18,0.18,0.15); metal=(0.38,0.40,0.36)
    step=math.sin(frame*math.pi/3) if row==1 else 0
    if cat=='Towers':
        part('base',(x,y,z-.38),(.95,.58,.22),dark)
        part('turret',(x,y,z),(.64,.46,.55),tone)
        part('barrel',(x+.48,y,z+.05),(.8,.16,.16),metal)
        if 'energy' in name or 'plasma' in name: part('coil',(x,y,z+.38),(.33,.3,.22),(.25,.7,.75),'sphere')
    elif 'bloatfly' in name or name=='hero_ede':
        part('body',(x,y,z),(.43,.25,.3),tone,'sphere')
        part('eye',(x+.34,y-.08,z+.06),(.15,.15,.15),(.82,.2,.08),'sphere')
        part('wing',(x-.08,y,z+.35),(.5,.12,.12),metal,angle=.4+step*.3)
    elif any(n in name for n in ['molerat','yao_guai','deathclaw','radscorpion','mirelurk']):
        part('body',(x-.1,y,z),(.75,.45,.45),tone,'sphere')
        part('head',(x+.5,y,z+.12),(.32,.3,.3),tone,'sphere')
        for dx in [-.38,.32]: part('leg',(x+dx,y,z-.38),(.18,.25,.52),dark,angle=step*.2*dx)
    else:
        part('body',(x,y,z),(.52,.33,.72),tone)
        part('head',(x+.07,y,z+.59),(.32,.3,.32),tone,'sphere')
        for dx in [-.18,.18]: part('leg',(x+dx,y,z-.59),(.18,.24,.58),dark,angle=step*dx)
        part('arm',(x+.37,y,z+.08),(.18,.22,.65),tone,angle=-.7 if row==2 else -.2)
        part('weapon',(x+.53,y-.02,z+.09),(.6,.12,.13),metal)
