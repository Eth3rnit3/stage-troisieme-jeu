# -*- coding: utf-8 -*-
"""
Briques communes aux cinématiques de but (Blender 5.3, EEVEE, style 2,5D).

Stade de nuit aux néons (décor City Night), cage et filet avec clé de forme « Impact », ballon classique,
sprites plans face caméra, halos, texte 3D, voiles plein écran, ondes de choc, étincelles et sorties
(images clés, planche, vidéo).

Ce module reprend à l'identique les fonctions de art/Cinematiques/CR7_ButFinal/build_scene.py.
La cinématique CR7 ne l'importe pas encore : elle reste figée tant que le stagiaire n'a pas validé
qu'une migration ne change pas son rendu (images de contrôle à comparer avant / après).

Utilisation depuis un script lancé par « blender -b -P » :
    sys.path.insert(0, os.path.join(HERE, "..", "common"))
    import scene_commune as sc
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
GAME_ART = os.path.join(REPO, "game", "Assets", "Game", "Art")
ART_DIR = os.path.join(REPO, "art")

# Couleurs du jeu (cyan joueur, or, blanc) et néons City Night.
CYAN = (0.12, 0.85, 1.0)
GOLD = (1.0, 0.72, 0.12)
MAGENTA = (1.0, 0.12, 0.62)
WHITE = (1.0, 1.0, 1.0)

# Cage : même géométrie que la cinématique CR7 (ligne de but en y = 16).
GOAL_HW, GOAL_H, GOAL_DEPTH, GOAL_Y = 3.66, 2.44, 2.0, 16.0
BALL_R = 0.14


# --------------------------------------------------------------------------- arguments
def parse_args(argv_all):
    argv = argv_all[argv_all.index("--") + 1:] if "--" in argv_all else []

    def arg(name, default=None):
        if name in argv:
            i = argv.index(name)
            return argv[i + 1] if i + 1 < len(argv) and not argv[i + 1].startswith("--") else True
        return default
    return arg


# --------------------------------------------------------------------------- scène vierge
def reset_scene(frames, fps=30):
    for coll in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.lights,
                 bpy.data.cameras, bpy.data.curves, bpy.data.images):
        for item in list(coll):
            coll.remove(item)
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 1, frames
    scene.render.fps = fps
    bpy.context.preferences.edit.keyframe_new_interpolation_type = 'LINEAR'
    return scene


# --------------------------------------------------------------------------- utilitaires
def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def ease_out(t, p=3.0):
    t = max(0.0, min(1.0, t))
    return 1 - (1 - t) ** p


def ease_in(t, p=2.0):
    t = max(0.0, min(1.0, t))
    return t ** p


def lerp(a, b, t):
    return a + (b - a) * t


def vlerp(a, b, t):
    return Vector(a).lerp(Vector(b), t)


def span(f, a, b):
    """Progression 0..1 de f entre a et b."""
    return max(0.0, min(1.0, (f - a) / float(b - a)))


def link(obj):
    bpy.context.scene.collection.objects.link(obj)
    return obj


def mesh_object(name, bm, material=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = link(bpy.data.objects.new(name, me))
    if material is not None:
        obj.data.materials.append(material)
    return obj


def nodes_of(mat):
    mat.use_nodes = True
    nt = mat.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    return nt, out


def emission_material(name, color, strength=1.0, alpha=None):
    """Matériau émissif ; alpha non nul => mélange avec Transparent (animable via 'Fac')."""
    mat = bpy.data.materials.new(name)
    nt, out = nodes_of(mat)
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (*color, 1)
    em.inputs["Strength"].default_value = strength
    if alpha is None:
        nt.links.new(em.outputs[0], out.inputs["Surface"])
    else:
        tr = nt.nodes.new("ShaderNodeBsdfTransparent")
        mix = nt.nodes.new("ShaderNodeMixShader")
        mix.name = "AlphaMix"
        mix.inputs["Fac"].default_value = alpha
        nt.links.new(tr.outputs[0], mix.inputs[1])
        nt.links.new(em.outputs[0], mix.inputs[2])
        nt.links.new(mix.outputs[0], out.inputs["Surface"])
        mat.surface_render_method = 'BLENDED'
        mat.use_transparent_shadow = True
    return mat


def principled(name, color, rough=0.5, metal=0.0, emit=None, emit_strength=0.0):
    mat = bpy.data.materials.new(name)
    nt, out = nodes_of(mat)
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit is not None:
        b.inputs["Emission Color"].default_value = (*emit, 1)
        b.inputs["Emission Strength"].default_value = emit_strength
    nt.links.new(b.outputs[0], out.inputs["Surface"])
    return mat


def key(obj, path, frame, value=None):
    if value is not None:
        setattr(obj, path, value)
    obj.keyframe_insert(path, frame=frame)


def key_fac(mat, frame, value, node="AlphaMix"):
    sock = mat.node_tree.nodes[node].inputs["Fac"]
    sock.default_value = value
    sock.keyframe_insert("default_value", frame=frame)


def cylinder_between(name, p1, p2, radius, mat, segments=16):
    p1, p2 = Vector(p1), Vector(p2)
    d = p2 - p1
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segments, radius1=radius, radius2=radius, depth=d.length)
    rot = d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation((p1 + p2) / 2) @ rot, verts=bm.verts)
    return mesh_object(name, bm, mat)


def ring_object(name, inner, outer, mat, segments=96):
    """Anneau plat (onde de choc) dans le plan XY, rayon extérieur = 1 à l'échelle 1."""
    bm = bmesh.new()
    vi, vo = [], []
    for i in range(segments):
        a = 2 * math.pi * i / segments
        vi.append(bm.verts.new((inner * math.cos(a), inner * math.sin(a), 0)))
        vo.append(bm.verts.new((outer * math.cos(a), outer * math.sin(a), 0)))
    for i in range(segments):
        j = (i + 1) % segments
        bm.faces.new((vi[i], vo[i], vo[j], vi[j]))
    return mesh_object(name, bm, mat)


def shake(f, f0, amp, dur=14):
    if f < f0 or f > f0 + dur:
        return Vector()
    k = amp * (1 - (f - f0) / dur) ** 2
    return Vector((math.sin(f * 2.9 + f0), math.sin(f * 3.7 + 1.3 * f0), math.sin(f * 4.3 + 2.1))) * k


def ring_state(f, f0, dur, max_r, fade_pow=1.5):
    if f < f0 or f > f0 + dur:
        return 0.001, 0.0
    u = span(f, f0, f0 + dur)
    return max(0.001, max_r * ease_out(u, 3)), (1 - u) ** fade_pow


# --------------------------------------------------------------------------- rendu et couleur
def setup_render(scene, preset):
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x, scene.render.resolution_y = 1920, 1080
    scene.render.resolution_percentage = 50 if preset == "draft" else 100
    scene.eevee.taa_render_samples = 16 if preset == "draft" else 64
    scene.eevee.use_shadows = True
    scene.eevee.shadow_resolution_scale = 0.5 if preset == "draft" else 1.0
    scene.render.use_motion_blur = True
    scene.render.motion_blur_shutter = 0.5
    scene.render.film_transparent = False
    try:
        scene.view_settings.view_transform = 'Standard'  # couleurs des sprites conservées
    except TypeError:
        pass

    world = bpy.data.worlds.new("Nuit")
    scene.world = world
    world.use_nodes = True
    wnt = world.node_tree
    for n in list(wnt.nodes):
        wnt.nodes.remove(n)
    wout = wnt.nodes.new("ShaderNodeOutputWorld")
    bg = wnt.nodes.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (0.008, 0.012, 0.035, 1)
    bg.inputs["Strength"].default_value = 1.0
    wnt.links.new(bg.outputs[0], wout.inputs["Surface"])
    setup_compositor(scene)


def setup_compositor(scene):
    """Bloom (Glare) pour les néons, le ballon lumineux et les flashs."""
    ng = bpy.data.node_groups.new("CompoCinematique", "CompositorNodeTree")
    ng.interface.new_socket("Image", in_out='OUTPUT', socket_type='NodeSocketColor')
    rl = ng.nodes.new("CompositorNodeRLayers")
    glare = ng.nodes.new("CompositorNodeGlare")
    out = ng.nodes.new("NodeGroupOutput")

    def set_input(node, name, value):
        try:
            node.inputs[name].default_value = value
        except (KeyError, TypeError, ValueError) as e:
            print("compositor: entrée ignorée", name, e)

    set_input(glare, "Type", "Bloom")
    set_input(glare, "Quality", "High")
    set_input(glare, "Threshold", 0.85)
    set_input(glare, "Strength", 0.6)
    set_input(glare, "Size", 0.75)
    ng.links.new(rl.outputs["Image"], glare.inputs["Image"])
    ng.links.new(glare.outputs[0], out.inputs[0])
    scene.compositing_node_group = ng


# --------------------------------------------------------------------------- terrain de nuit
def build_pitch():
    mat = bpy.data.materials.new("Pelouse")
    nt, out = nodes_of(mat)
    coord = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    div = nt.nodes.new("ShaderNodeMath"); div.operation = 'DIVIDE'; div.inputs[1].default_value = 4.0
    flo = nt.nodes.new("ShaderNodeMath"); flo.operation = 'FLOOR'
    mod = nt.nodes.new("ShaderNodeMath"); mod.operation = 'FLOORED_MODULO'; mod.inputs[1].default_value = 2.0
    noise = nt.nodes.new("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value = 3.0
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'
    mix.inputs[6].default_value = (0.012, 0.055, 0.035, 1)
    mix.inputs[7].default_value = (0.02, 0.085, 0.05, 1)
    bright = nt.nodes.new("ShaderNodeMath"); bright.operation = 'MULTIPLY_ADD'
    bright.inputs[1].default_value = 0.25; bright.inputs[2].default_value = 0.85
    col = nt.nodes.new("ShaderNodeVectorMath"); col.operation = 'SCALE'
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    b.inputs["Roughness"].default_value = 0.85
    nt.links.new(coord.outputs["Object"], sep.inputs[0])
    nt.links.new(sep.outputs["Y"], div.inputs[0])
    nt.links.new(div.outputs[0], flo.inputs[0])
    nt.links.new(flo.outputs[0], mod.inputs[0])
    nt.links.new(mod.outputs[0], mix.inputs["Factor"])
    nt.links.new(coord.outputs["Object"], noise.inputs["Vector"])
    nt.links.new(noise.outputs["Fac"], bright.inputs[0])
    nt.links.new(mix.outputs[2], col.inputs[0])
    nt.links.new(bright.outputs[0], col.inputs["Scale"])
    nt.links.new(col.outputs[0], b.inputs["Base Color"])
    nt.links.new(b.outputs[0], out.inputs["Surface"])
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1)
    bmesh.ops.scale(bm, vec=(45, 45, 1), verts=bm.verts)
    bmesh.ops.translate(bm, vec=(0, 8, 0), verts=bm.verts)
    mesh_object("Pelouse", bm, mat)

    line = emission_material("Lignes", (0.85, 0.9, 0.9), 0.55)
    w = 0.12

    def strip(name, x0, y0, x1, y1):
        bm = bmesh.new()
        x0, x1 = min(x0, x1) - w / 2, max(x0, x1) + w / 2
        y0, y1 = min(y0, y1) - w / 2, max(y0, y1) + w / 2
        vs = [bm.verts.new((x0, y0, 0.006)), bm.verts.new((x1, y0, 0.006)),
              bm.verts.new((x1, y1, 0.006)), bm.verts.new((x0, y1, 0.006))]
        bm.faces.new(vs)
        mesh_object(name, bm, line)

    strip("LigneBut", -34, 16, 34, 16)
    strip("Surface_Avant", -20.15, -0.5, 20.15, -0.5)
    strip("Surface_G", -20.15, -0.5, -20.15, 16)
    strip("Surface_D", 20.15, -0.5, 20.15, 16)
    strip("SixMetres_Avant", -9.16, 10.5, 9.16, 10.5)
    strip("SixMetres_G", -9.16, 10.5, -9.16, 16)
    strip("SixMetres_D", 9.16, 10.5, 9.16, 16)
    spot = bmesh.new()
    bmesh.ops.create_circle(spot, cap_ends=True, segments=24, radius=0.14)
    bmesh.ops.translate(spot, vec=(0, 5, 0.006), verts=spot.verts)
    mesh_object("PointPenalty", spot, line)


def build_goal(hit, bulge_depth=0.95):
    """Cage, filet maillé ; clé de forme « Impact » (poche) centrée sur hit (x, _, z) du filet du fond."""
    post = principled("Poteaux", (0.95, 0.95, 0.95), 0.3, emit=(1, 1, 1), emit_strength=0.35)
    hw, h, depth, y = GOAL_HW, GOAL_H, GOAL_DEPTH, GOAL_Y
    r = 0.065
    cylinder_between("Poteau_G", (-hw, y, 0), (-hw, y, h), r, post)
    cylinder_between("Poteau_D", (hw, y, 0), (hw, y, h), r, post)
    cylinder_between("Barre", (-hw - r, y, h), (hw + r, y, h), r, post)
    for sx in (-hw, hw):
        cylinder_between("Montant", (sx, y + depth, 0), (sx, y + depth, h * 0.85), 0.03, post)
        cylinder_between("Tirant", (sx, y, h), (sx, y + depth, h * 0.85), 0.03, post)
        cylinder_between("Sol", (sx, y, 0.03), (sx, y + depth, 0.03), 0.03, post)
    cylinder_between("BarreArriere", (-hw, y + depth, h * 0.85), (hw, y + depth, h * 0.85), 0.03, post)

    net_mat = principled("Filet", (0.7, 0.75, 0.8), 0.6, emit=(0.75, 0.9, 1.0), emit_strength=0.12)
    cell = 0.14

    def panel(name, origin, ax, ay, len_x, len_y):
        nx, ny = max(1, round(len_x / cell)), max(1, round(len_y / cell))
        bm = bmesh.new()
        grid = [[bm.verts.new(Vector(origin) + Vector(ax) * (len_x * i / nx) + Vector(ay) * (len_y * j / ny))
                 for j in range(ny + 1)] for i in range(nx + 1)]
        for i in range(nx):
            for j in range(ny):
                bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
        obj = mesh_object(name, bm, net_mat)
        wf = obj.modifiers.new("Mailles", 'WIREFRAME')
        wf.thickness = 0.014
        wf.use_replace = True
        return obj

    back = panel("Filet_Fond", (-hw, y + depth, 0), (1, 0, 0), (0, 0, 1), 2 * hw, h * 0.85)
    panel("Filet_G", (-hw, y, 0), (0, 1, 0), (0, 0, 1), depth, h * 0.85)
    panel("Filet_D", (hw, y, 0), (0, 1, 0), (0, 0, 1), depth, h * 0.85)
    top = panel("Filet_Haut", (-hw, y, h), (1, 0, 0), (0, 1, 0), 2 * hw, depth)
    for v in top.data.vertices:
        v.co.z = h - (v.co.y - y) / depth * h * 0.15

    back.shape_key_add(name="Basis")
    bulge = back.shape_key_add(name="Impact")
    hit2 = Vector((hit[0], hit[2]))
    for i, v in enumerate(back.data.vertices):
        d2 = (Vector((v.co.x, v.co.z)) - hit2).length_squared
        bulge.data[i].co.y = v.co.y + bulge_depth * math.exp(-d2 / 0.9)
    return back


def net_impact_value(f, f_net, fps=30):
    """Valeur de la clé « Impact » : poche qui oscille puis se détend (comme la cinématique CR7)."""
    if f < f_net:
        return 0.0
    t = (f - f_net) / fps
    kv = ease_out(span(f, f_net, f_net + 5)) * math.exp(-2.2 * t) * (0.65 + 0.35 * math.cos(t * 14))
    return max(kv, 0.25 * math.exp(-0.8 * t))


def build_city(wall_y0=-12.0):
    """Décor City Night du jeu en panorama lointain + palissade et néons cyan / magenta.

    wall_y0 : début des palissades latérales (CR7 : -12 ; plus loin pour une action qui part de plus loin).
    """
    img = bpy.data.images.load(os.path.join(GAME_ART, "RonaldoMessi", "CityNight_Decor_1920x1080.png"))
    mat = bpy.data.materials.new("Ville")
    nt, out = nodes_of(mat)
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.extension = 'REPEAT'
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Strength"].default_value = 0.55
    nt.links.new(tex.outputs["Color"], em.inputs["Color"])
    nt.links.new(em.outputs[0], out.inputs["Surface"])

    radius, height, seg, repeats = 55.0, 30.0, 96, 5
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new()
    ring_lo, ring_hi = [], []
    for i in range(seg + 1):
        a = 2 * math.pi * i / seg
        p = (radius * math.cos(a), 8 + radius * math.sin(a))
        ring_lo.append(bm.verts.new((p[0], p[1], -1.0)))
        ring_hi.append(bm.verts.new((p[0], p[1], height)))
    for i in range(seg):
        f = bm.faces.new((ring_lo[i + 1], ring_lo[i], ring_hi[i], ring_hi[i + 1]))
        u0, u1 = repeats * i / seg, repeats * (i + 1) / seg
        for loop, (u, v) in zip(f.loops, ((u1, 0.64), (u0, 0.64), (u0, 1.0), (u1, 1.0))):
            loop[uv].uv = (u, v)
    mesh_object("Ville", bm, mat)

    wall = principled("Palissade", (0.05, 0.06, 0.09), 0.7)
    cyan = emission_material("NeonCyan", CYAN, 9.0)
    magenta = emission_material("NeonMagenta", MAGENTA, 9.0)
    for name, p1, p2, neon in (("Fond", (-30, 22, 0), (30, 22, 0), cyan),
                               ("Gauche", (-24, wall_y0, 0), (-24, 22, 0), magenta),
                               ("Droite", (24, wall_y0, 0), (24, 22, 0), magenta)):
        p1, p2 = Vector(p1), Vector(p2)
        d = (p2 - p1).normalized()
        n = Vector((-d.y, d.x, 0)) * 0.15
        bm = bmesh.new()
        vs = [bm.verts.new(p1 - n), bm.verts.new(p2 - n), bm.verts.new(p2 - n + Vector((0, 0, 1.2))),
              bm.verts.new(p1 - n + Vector((0, 0, 1.2)))]
        bm.faces.new(vs)
        mesh_object("Palissade_" + name, bm, wall)
        cylinder_between("Neon_" + name, p1 + Vector((0, 0, 1.25)), p2 + Vector((0, 0, 1.25)), 0.06, neon, 8)
        cylinder_between("NeonBas_" + name, p1 + Vector((0, 0, 0.35)), p2 + Vector((0, 0, 0.35)), 0.04,
                         magenta if neon is cyan else cyan, 8)
    for i, x in enumerate(range(-26, 27, 6)):
        c = (cyan, magenta, emission_material("NeonOr%d" % i, GOLD, 6.0))[i % 3]
        cylinder_between("Eclair%d" % i, (x, 21.8, 0.4), (x + 1.4, 21.8, 1.0), 0.035, c, 6)


def build_floodlights(target=(0, 9, 0), posts=((-26, -6), (26, -6), (-26, 25), (26, 25))):
    pole = principled("Mat", (0.25, 0.27, 0.3), 0.5, 0.6)
    lamp = emission_material("Projecteur", (1.0, 0.95, 0.82), 25.0)
    beam = bpy.data.materials.new("Faisceau")
    nt, out = nodes_of(beam)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp = nt.nodes.new("ShaderNodeMapRange")
    ramp.inputs["From Min"].default_value = -1.0
    ramp.inputs["From Max"].default_value = 1.0
    ramp.inputs["To Min"].default_value = 0.0
    ramp.inputs["To Max"].default_value = 0.018
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (1.0, 0.93, 0.8, 1)
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    add = nt.nodes.new("ShaderNodeAddShader")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs["Z"], ramp.inputs["Value"])
    nt.links.new(ramp.outputs[0], em.inputs["Strength"])
    nt.links.new(em.outputs[0], add.inputs[0])
    nt.links.new(tr.outputs[0], add.inputs[1])
    nt.links.new(add.outputs[0], out.inputs["Surface"])
    beam.surface_render_method = 'BLENDED'
    beam.use_backface_culling = False

    target = Vector(target)
    for i, (x, y) in enumerate(posts):
        top = Vector((x, y, 20))
        cylinder_between("Mat%d" % i, (x, y, 0), top, 0.3, pole)
        d = (target - top).normalized()
        rot = d.to_track_quat('-Z', 'Y')
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=(4.0, 2.4, 0.25), verts=bm.verts)
        panel = mesh_object("Lampes%d" % i, bm, lamp)
        panel.location = top
        panel.rotation_euler = rot.to_euler()
        spot = bpy.data.lights.new("Spot%d" % i, 'SPOT')
        spot.energy = 55000
        spot.spot_size = math.radians(55)
        spot.spot_blend = 0.6
        spot.color = (1.0, 0.94, 0.84)
        spot.shadow_soft_size = 1.5
        so = link(bpy.data.objects.new("Spot%d" % i, spot))
        so.location = top + d * 0.5
        so.rotation_euler = rot.to_euler()
        length = (target - top).length * 0.9
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=False, segments=32, radius1=0.4, radius2=length * 0.42, depth=length)
        bmesh.ops.translate(bm, vec=(0, 0, -length / 2), verts=bm.verts)
        cone = mesh_object("Faisceau%d" % i, bm, beam)
        cone.location = top
        cone.rotation_euler = rot.to_euler()
    sun = bpy.data.lights.new("Lune", 'SUN')
    sun.energy = 0.25
    sun.color = (0.5, 0.65, 1.0)
    so = link(bpy.data.objects.new("Lune", sun))
    so.rotation_euler = (math.radians(55), 0, math.radians(30))
    for name, loc, col, e in (("RimCyan", (-6, 20, 6), CYAN, 3000), ("RimMagenta", (7, -6, 5), MAGENTA, 1500)):
        l = bpy.data.lights.new(name, 'POINT')
        l.energy = e
        l.color = col
        l.shadow_soft_size = 2
        link(bpy.data.objects.new(name, l)).location = loc


# --------------------------------------------------------------------------- ballon classique
def build_ball():
    white = principled("BallonBlanc", (0.92, 0.92, 0.92), 0.35, emit=(1, 1, 1), emit_strength=0.08)
    black = principled("BallonNoir", (0.015, 0.015, 0.02), 0.35)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=96, v_segments=48, radius=BALL_R)
    ico = bmesh.new()
    bmesh.ops.create_icosphere(ico, subdivisions=1, radius=1.0)
    centers = [v.co.normalized() for v in ico.verts]
    ico.free()
    limit = math.cos(0.36)
    for f in bm.faces:
        c = f.calc_center_median().normalized()
        f.material_index = 1 if max(c.dot(k) for k in centers) > limit else 0
        f.smooth = True
    obj = mesh_object("Ballon", bm)
    obj.data.materials.append(white)
    obj.data.materials.append(black)
    return obj


def build_trails(path, n=200):
    """Deux traînées (cyan, or) le long de path(s), s dans 0..1 ; l'or s'enroule autour du cyan."""
    trails = []
    for name, col, radius, twist, strength in (("TraineeCyan", CYAN, 0.075, 0.0, 7.0),
                                               ("TraineeOr", GOLD, 0.04, 0.11, 6.0)):
        cu = bpy.data.curves.new(name, 'CURVE')
        cu.dimensions = '3D'
        cu.bevel_depth = radius
        cu.bevel_resolution = 4
        cu.use_fill_caps = True
        cu.bevel_factor_mapping_start = 'SEGMENTS'
        cu.bevel_factor_mapping_end = 'SEGMENTS'
        sp = cu.splines.new('POLY')
        sp.points.add(n - 1)
        for i in range(n):
            s = i / (n - 1)
            p = path(s)
            if twist:
                a = s * 14 * math.pi
                p = p + Vector((math.cos(a), 0, math.sin(a))) * twist * smooth(s / 0.25)
            sp.points[i].co = (*p, 1)
            sp.points[i].radius = 0.25 + 0.75 * s
        obj = link(bpy.data.objects.new(name, cu))
        obj.data.materials.append(emission_material(name + "Mat", col, strength))
        trails.append(obj)
    return trails


# --------------------------------------------------------------------------- sprites
def alpha_bbox(img):
    w, h = img.size
    px = img.pixels[:]
    xs, ys = [], []
    for y in range(0, h, 2):
        row = y * w * 4
        for x in range(0, w, 2):
            if px[row + x * 4 + 3] > 0.5:
                xs.append(x)
                ys.append(y)
    return min(xs), min(ys), max(xs), max(ys)


def bbox_height_px(path_png):
    img = bpy.data.images.load(path_png, check_existing=True)
    x0, y0, x1, y1 = alpha_bbox(img)
    return y1 - y0


def sprite(name, path_png, camera_obj, height=None, mpp=None, mirror=False, tint=None):
    """Pivot (billboard vertical face caméra) + plan texturé enfant, pieds à l'origine.

    Le plan enfant peut tourner autour de son Y local (roulis dans le plan de l'image : +X local = droite écran,
    un angle positif penche le haut du sprite vers la droite de l'écran).
    tint : (r, g, b) => silhouette teintée (couleur de la texture multipliée, détails gardés en très sombre).
    """
    img = bpy.data.images.load(path_png, check_existing=True)
    img.alpha_mode = 'STRAIGHT'
    w, h = img.size
    x0, y0, x1, y1 = alpha_bbox(img)
    scale = mpp if mpp else height / float(y1 - y0)          # mètres par pixel
    cx = (x0 + x1) / 2.0
    left, right = -cx * scale, (w - cx) * scale
    bottom, top = -y0 * scale, (h - y0) * scale
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new()
    vs = [bm.verts.new((left, 0, bottom)), bm.verts.new((right, 0, bottom)),
          bm.verts.new((right, 0, top)), bm.verts.new((left, 0, top))]
    f = bm.faces.new(vs)
    for loop, co in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
        loop[uv].uv = co

    mat = bpy.data.materials.new(name + "Mat")
    nt, out = nodes_of(mat)
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.interpolation = 'Cubic'
    tex.extension = 'CLIP'
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Strength"].default_value = 1.0
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    mix = nt.nodes.new("ShaderNodeMixShader")
    if tint is None:
        nt.links.new(tex.outputs["Color"], em.inputs["Color"])
    else:
        mul = nt.nodes.new("ShaderNodeMix")
        mul.data_type = 'RGBA'
        mul.blend_type = 'MULTIPLY'
        mul.inputs["Factor"].default_value = 1.0
        mul.inputs[7].default_value = (*tint, 1)
        nt.links.new(tex.outputs["Color"], mul.inputs[6])
        nt.links.new(mul.outputs[2], em.inputs["Color"])
    # Alpha resserré : supprime le liseré peu opaque des découpes et rend le corps opaque.
    clip = nt.nodes.new("ShaderNodeMapRange")
    clip.inputs["From Min"].default_value = 0.35
    clip.inputs["From Max"].default_value = 0.8
    clip.clamp = True
    nt.links.new(tex.outputs["Alpha"], clip.inputs["Value"])
    nt.links.new(clip.outputs[0], mix.inputs["Fac"])
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    mat.surface_render_method = 'DITHERED'
    mat.use_transparent_shadow = True
    mat.use_backface_culling = False
    obj = mesh_object(name + "_Plan", bm, mat)
    pivot = link(bpy.data.objects.new(name, None))
    c = pivot.constraints.new('LOCKED_TRACK')
    c.target = camera_obj
    c.track_axis = 'TRACK_NEGATIVE_Y'
    c.lock_axis = 'LOCK_Z'
    obj.parent = pivot
    if mirror:
        obj.scale.x = -1.0
    return pivot, obj


def halo(name, color):
    mat = bpy.data.materials.new(name)
    nt, out = nodes_of(mat)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    grad = nt.nodes.new("ShaderNodeTexGradient"); grad.gradient_type = 'SPHERICAL'
    em = nt.nodes.new("ShaderNodeEmission"); em.inputs["Color"].default_value = (*color, 1)
    em.inputs["Strength"].default_value = 2.5
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    mix = nt.nodes.new("ShaderNodeMixShader")
    pw = nt.nodes.new("ShaderNodeMath"); pw.operation = 'POWER'; pw.inputs[1].default_value = 2.0
    nt.links.new(tc.outputs["Object"], grad.inputs["Vector"])
    nt.links.new(grad.outputs["Fac"], pw.inputs[0])
    nt.links.new(pw.outputs[0], mix.inputs["Fac"])
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])
    mat.surface_render_method = 'BLENDED'
    bm = bmesh.new()
    bmesh.ops.create_circle(bm, cap_ends=True, segments=48, radius=1.0)
    bmesh.ops.translate(bm, vec=(0, 0, 0.012), verts=bm.verts)
    return mesh_object(name, bm, mat)


# --------------------------------------------------------------------------- texte 3D
def text_object(name, body, size, mat, extrude=0.12):
    cu = bpy.data.curves.new(name, 'FONT')
    cu.body = body
    cu.size = size
    cu.extrude = extrude
    cu.bevel_depth = 0.02
    cu.align_x = 'CENTER'
    cu.align_y = 'CENTER'
    for path_font in (r"C:\Windows\Fonts\impact.ttf", r"C:\Windows\Fonts\ariblk.ttf"):
        if os.path.exists(path_font):
            cu.font = bpy.data.fonts.load(path_font, check_existing=True)
            break
    obj = link(bpy.data.objects.new(name, cu))
    obj.data.materials.append(mat)
    return obj


def but_text():
    """« BUT ! » doré avec ombre cyan (parentée) ; retourne (texte, ombre)."""
    gold_text = principled("TexteOr", GOLD, 0.3, 0.6, emit=(1.0, 0.6, 0.05), emit_strength=0.45)
    cyan_text = emission_material("TexteCyan", CYAN, 3.0)
    txt = text_object("Texte_BUT", "BUT !", 1.0, gold_text, 0.18)
    shadow = text_object("Texte_BUT_Ombre", "BUT !", 1.0, cyan_text, 0.06)
    shadow.parent = txt
    shadow.location = (0.06, -0.05, -0.16)
    return txt, shadow


def but_scale(f, f_but, fps=30):
    """Échelle du « BUT ! » avec rebond (0 avant f_but)."""
    if f < f_but:
        return 0.0
    u = (f - f_but) / fps
    return max(0.0, 1 + math.exp(-6 * u) * (-math.cos(u * 22))) * 1.35


# --------------------------------------------------------------------------- caméra et voiles
def build_camera(scene):
    cam_data = bpy.data.cameras.new("Camera")
    cam_data.clip_start = 0.05
    cam_data.clip_end = 300
    camera = link(bpy.data.objects.new("Camera", cam_data))
    scene.camera = camera
    cam_target = link(bpy.data.objects.new("CibleCamera", None))
    tt = camera.constraints.new('TRACK_TO')
    tt.target = cam_target
    tt.track_axis = 'TRACK_NEGATIVE_Z'
    tt.up_axis = 'UP_Y'
    return camera, cam_data, cam_target


def screen_veil(name, color, camera):
    """Voile plein écran attaché à la caméra (noir d'ouverture, flashs, fondu au blanc)."""
    mat = emission_material(name + "Mat", color, 1.0, alpha=0.0)
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1.0)
    obj = mesh_object(name, bm, mat)
    obj.parent = camera
    obj.location = (0, 0, -0.12)
    obj.visible_shadow = False
    return obj, mat


# --------------------------------------------------------------------------- étincelles
def spark_setup():
    mats = [emission_material("Etincelle%d" % i, c, 6.0)
            for i, c in enumerate(((1.0, 0.78, 0.2), (1.0, 0.92, 0.55), (1.0, 1.0, 1.0)))]
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
    mesh = bpy.data.meshes.new("Etincelle")
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(mats[0])
    return mesh, mats


def spawn_sparks(mesh, prefix, count, f0, origin, spread, up, life, size, mats, fps=30, rng=random):
    for i in range(count):
        o = link(bpy.data.objects.new("%s%03d" % (prefix, i), mesh))
        o.visible_shadow = False
        o.material_slots[0].link = 'OBJECT'
        o.material_slots[0].material = mats[i % len(mats)]
        born = f0 + rng.randint(0, 3)
        lifetime = rng.randint(life - 10, life + 10)
        a = rng.uniform(0, 2 * math.pi)
        v = Vector((math.cos(a) * rng.uniform(0.3, 1.0) * spread,
                    math.sin(a) * rng.uniform(0.3, 1.0) * spread * 0.6,
                    rng.uniform(0.6, 1.0) * up))
        sz = rng.uniform(0.6, 1.4) * size
        p0 = Vector(origin) + Vector((rng.uniform(-0.3, 0.3), rng.uniform(-0.2, 0.2), rng.uniform(0, 0.4)))
        for f in (born - 1, born + lifetime + 1):
            o.scale = (0, 0, 0)
            o.keyframe_insert("scale", frame=f)
        for k in range(lifetime + 1):
            t = k / fps
            drag = (1 - math.exp(-1.6 * t)) / 1.6
            p = p0 + v * drag + Vector((0, 0, -0.5 * 5.5 * t * t))
            p.z = max(p.z, 0.02)
            o.location = p
            o.keyframe_insert("location", frame=born + k)
            s = sz * (1 - (k / lifetime) ** 2)
            o.scale = (s, s, s)
            o.keyframe_insert("scale", frame=born + k)


# --------------------------------------------------------------------------- sorties
def render_stills(scene, frames, out_dir, prefix, sheet_name=None, cols=None):
    """Rend les images clés PNG et, si sheet_name, une planche (grille de cols colonnes)."""
    os.makedirs(out_dir, exist_ok=True)
    scene.render.image_settings.media_type = 'IMAGE'
    scene.render.image_settings.file_format = 'PNG'
    done = []
    for f in frames:
        scene.frame_set(f)
        scene.render.filepath = os.path.join(out_dir, "%s_%03d.png" % (prefix, f))
        bpy.ops.render.render(write_still=True)
        done.append(scene.render.filepath)
        print("CINEMATIQUE: image", f, "->", scene.render.filepath)
    if sheet_name:
        make_sheet(done, os.path.join(out_dir, sheet_name), cols or len(done))
    return done


def make_sheet(paths, out, cols):
    try:
        import numpy as np
        import OpenImageIO as oiio
        tiles = [oiio.ImageBuf(p).get_pixels(oiio.FLOAT)[..., :3] for p in paths]
        h = min(t.shape[0] for t in tiles)
        w = min(t.shape[1] for t in tiles)
        gap = 8
        rows = (len(tiles) + cols - 1) // cols
        sheet = np.ones((rows * h + (rows - 1) * gap, cols * w + (cols - 1) * gap, 3), np.float32) * 0.05
        for i, t in enumerate(tiles):
            r, c = divmod(i, cols)
            sheet[r * (h + gap):r * (h + gap) + h, c * (w + gap):c * (w + gap) + w] = t[:h, :w]
        oiio.ImageBuf(np.ascontiguousarray(sheet)).write(out)
        print("CINEMATIQUE: planche ->", out)
    except Exception as e:   # la planche est un confort : les images restent écrites
        print("CINEMATIQUE: planche impossible", e)


def render_video(scene, path, preset, bitrate=None):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    s = scene.render
    s.image_settings.media_type = 'VIDEO'
    s.image_settings.file_format = 'FFMPEG'
    s.ffmpeg.format = 'MPEG4'
    s.ffmpeg.codec = 'H264'
    s.ffmpeg.constant_rate_factor = 'NONE'
    s.ffmpeg.video_bitrate = bitrate or (9000 if preset == "final" else 3500)   # kb/s
    s.ffmpeg.maxrate = 11000
    s.ffmpeg.minrate = 0
    s.ffmpeg.buffersize = 9000
    s.ffmpeg.gopsize = 15
    s.ffmpeg.ffmpeg_preset = 'BEST'
    s.ffmpeg.audio_codec = 'NONE'
    s.image_settings.color_mode = 'RGB'
    s.filepath = path
    s.use_file_extension = False
    bpy.ops.render.render(animation=True)
    print("CINEMATIQUE: vidéo ->", path)
