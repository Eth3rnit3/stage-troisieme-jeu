# -*- coding: utf-8 -*-
"""
Cinématique « CR7 2017 — but final » v2 (≈ 8,3 s, 30 i/s, 1920×1080, EEVEE).

Storyboard : CR7 pousse un peu le ballon, court dessus (cycle Ronaldo_Run1..8), frappe de loin (Ronaldo_Buteur_Frappe) ;
le gardien est le personnage adverse (--keeper), il plonge trop tard ; lucarne, filet, « BUT ! », fondu au blanc.

Construit toute la scène à partir de rien (aucune dépendance au fichier de démarrage),
l'enregistre dans CR7_ButFinal.blend, puis rend éventuellement des images clés ou la vidéo.

Exemples (depuis la racine du dépôt) :
  blender -b --factory-startup -P art/Cinematiques/CR7_ButFinal/build_scene.py -- --keeper Messi --preset draft --stills 18,40,68,95,115
  blender -b --factory-startup -P art/Cinematiques/CR7_ButFinal/build_scene.py -- --keeper Neymar --preset final --video

Style 2,5D : les joueurs sont des plans texturés (sprites du jeu, alpha) orientés vers la caméra ;
ballon, cage, filet, terrain, projecteurs, néons, onde de choc, étincelles et texte sont en 3D.
Tout est animé image par image par des fonctions Python : le rendu est reproductible.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

# --------------------------------------------------------------------------- chemins et options
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
GAME_ART = os.path.join(REPO, "game", "Assets", "Game", "Art")
ART = os.path.join(GAME_ART, "RonaldoMessi")
RUN_DIR = os.path.join(REPO, "art", "RonaldoMessi", "Run")      # cycle de course (sources, hors du jeu)
BLEND_PATH = os.path.join(HERE, "CR7_ButFinal.blend")
STILLS_DIR = os.path.join(HERE, "apercus")
RENDERS_DIR = os.path.join(HERE, "renders")

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def arg(name, default=None):
    if name in argv:
        i = argv.index(name)
        return argv[i + 1] if i + 1 < len(argv) and not argv[i + 1].startswith("--") else True
    return default


PRESET = arg("--preset", "draft")
STILLS = [int(x) for x in str(arg("--stills", "")).split(",") if x.strip().isdigit()]
RENDER_VIDEO = bool(arg("--video", False))
KEEPER = str(arg("--keeper", "Messi"))

FPS = 30
FRAMES = 250
random.seed(2017)

# Couleurs du jeu (cyan joueur, or, blanc) et néons City Night.
CYAN = (0.12, 0.85, 1.0)
GOLD = (1.0, 0.72, 0.12)
MAGENTA = (1.0, 0.12, 0.62)
WHITE = (1.0, 1.0, 1.0)


# --------------------------------------------------------------------------- scène vierge
def reset_scene():
    for coll in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.lights,
                 bpy.data.cameras, bpy.data.curves, bpy.data.images):
        for item in list(coll):
            coll.remove(item)
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 1, FRAMES
    scene.render.fps = FPS
    return scene


scene = reset_scene()
bpy.context.preferences.edit.keyframe_new_interpolation_type = 'LINEAR'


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
    """Progression 0..1 de f entre les images a et b."""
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


# --------------------------------------------------------------------------- rendu et couleur
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x, scene.render.resolution_y = 1920, 1080
scene.render.resolution_percentage = 50 if PRESET == "draft" else 100
scene.eevee.taa_render_samples = 16 if PRESET == "draft" else 64
scene.eevee.use_shadows = True
scene.eevee.shadow_resolution_scale = 0.5 if PRESET == "draft" else 1.0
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


def setup_compositor():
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


setup_compositor()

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


def build_goal():
    post = principled("Poteaux", (0.95, 0.95, 0.95), 0.3, emit=(1, 1, 1), emit_strength=0.35)
    hw, h, depth, y = 3.66, 2.44, 2.0, 16.0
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
    # Le toit descend vers la barre arrière.
    for v in top.data.vertices:
        v.co.z = h - (v.co.y - y) / depth * h * 0.15

    # Clé de forme « Impact » : poche du filet autour du point d'arrivée du ballon.
    back.shape_key_add(name="Basis")
    bulge = back.shape_key_add(name="Impact")
    hit = Vector((HIT.x, HIT.z))
    for i, v in enumerate(back.data.vertices):
        d2 = (Vector((v.co.x, v.co.z)) - hit).length_squared
        bulge.data[i].co.y = v.co.y + 0.95 * math.exp(-d2 / 0.9)
    return back


def build_city():
    """Décor City Night du jeu en panorama lointain + palissade et néons cyan / magenta."""
    img = bpy.data.images.load(os.path.join(ART, "CityNight_Decor_1920x1080.png"))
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
        # Bande haute de l'image (ciel, immeubles, arbres) : v de 0,64 à 1.
        for loop, (u, v) in zip(f.loops, ((u1, 0.64), (u0, 0.64), (u0, 1.0), (u1, 1.0))):
            loop[uv].uv = (u, v)
    mesh_object("Ville", bm, mat)

    wall = principled("Palissade", (0.05, 0.06, 0.09), 0.7)
    cyan = emission_material("NeonCyan", CYAN, 9.0)
    magenta = emission_material("NeonMagenta", MAGENTA, 9.0)
    for name, p1, p2, neon in (("Fond", (-30, 22, 0), (30, 22, 0), cyan),
                               ("Gauche", (-24, -12, 0), (-24, 22, 0), magenta),
                               ("Droite", (24, -12, 0), (24, 22, 0), magenta)):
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
    # Néons obliques façon graffitis de la palissade du décor.
    for i, x in enumerate(range(-26, 27, 6)):
        c = (cyan, magenta, emission_material("NeonOr%d" % i, GOLD, 6.0))[i % 3]
        cylinder_between("Eclair%d" % i, (x, 21.8, 0.4), (x + 1.4, 21.8, 1.0), 0.035, c, 6)


def build_floodlights():
    pole = principled("Mat", (0.25, 0.27, 0.3), 0.5, 0.6)
    lamp = emission_material("Projecteur", (1.0, 0.95, 0.82), 25.0)
    beam = bpy.data.materials.new("Faisceau")
    nt, out = nodes_of(beam)
    # Cône de lumière factice : émission additive dont l'intensité baisse avec la distance.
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

    target = Vector((0, 9, 0))
    for i, (x, y) in enumerate(((-26, -6), (26, -6), (-26, 25), (26, 25))):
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
        # Faisceau visible
        length = (target - top).length * 0.9
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=False, segments=32, radius1=0.4, radius2=length * 0.42, depth=length)
        bmesh.ops.translate(bm, vec=(0, 0, -length / 2), verts=bm.verts)
        cone = mesh_object("Faisceau%d" % i, bm, beam)
        cone.location = top
        cone.rotation_euler = rot.to_euler()
    # Lumière d'ambiance froide + contre-jour cyan sur l'action.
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


# --------------------------------------------------------------------------- gardiens (personnage adverse)
# Poses « Gardien » fournies par le stagiaire (art/<Perso>/.../<Perso>_Gardien_*.png), toutes dessinées vers la droite :
# elles sont retournées pour que le gardien regarde CR7, à gauche de l'écran, et plonge de ce côté.
# Échelle : la pose d'attente (accroupi) mesure 0,78 × la taille réelle ; le plongeon garde la même échelle.
KEEPERS = {
    "Messi": dict(folder=os.path.join("RonaldoMessi", "MessiActions"), height=1.70),
    "Ronaldo": dict(folder=os.path.join("RonaldoMessi", "RonaldoActions"), height=1.87),
    "Neymar": dict(folder=os.path.join("Neymar", "Actions"), height=1.75),
    "Benzema": dict(folder=os.path.join("Benzema", "Actions"), height=1.85),
}
CROUCH = 0.78
if KEEPER not in KEEPERS:
    raise SystemExit("--keeper doit valoir : " + ", ".join(KEEPERS))
VIDEO_PATH = os.path.join(RENDERS_DIR, "CR7_2017_ButFinal_vs_%s%s.mp4" % (KEEPER, "" if PRESET == "final" else "_brouillon"))

# --------------------------------------------------------------------------- ballon classique
BALL_R = 0.14
KICK_BALL = Vector((0.0, -7.0, BALL_R))   # le ballon s'arrête là après la petite touche (≈ 24 m du but)
TOUCH_BALL = Vector((0.0, -12.6, BALL_R)) # position de départ, aux pieds de CR7
PC = Vector((-3.0, 5.4, 4.0))             # point de contrôle : trajectoire brossée et montante
HIT = Vector((-2.85, 17.85, 1.65))        # arrivée dans le filet, lucarne gauche (vue du tireur)


def path(s):
    s = max(0.0, min(1.0, s))
    return KICK_BALL * (1 - s) ** 2 + PC * 2 * s * (1 - s) + HIT * s * s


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


def build_trails():
    """Deux traînées (cyan, or) le long de la trajectoire ; l'or s'enroule autour du cyan."""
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
        n = 200
        sp.points.add(n - 1)
        for i in range(n):
            s = i / (n - 1)
            p = path(s)
            if twist:
                a = s * 14 * math.pi
                p = p + Vector((math.cos(a), 0, math.sin(a))) * twist * smooth(s / 0.25)   # pas de boucle au départ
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


def sprite(name, path_png, camera_obj, height=None, mpp=None, mirror=False):
    """Pivot (billboard vertical face caméra) + plan texturé enfant, pieds à l'origine.

    Le plan enfant peut tourner autour de son Y local (roulis dans le plan de l'image, pour le plongeon).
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
    nt.links.new(tex.outputs["Color"], em.inputs["Color"])
    # Alpha resserré : les poses découpées gardent un liseré peu opaque et un corps à ≈ 95 % ;
    # ce seuil supprime le liseré et rend le corps opaque (sans effet sur les poses déjà nettes).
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


# =========================================================================== construction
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

build_pitch()
net_back = build_goal()
build_city()
build_floodlights()
ball = build_ball()
trail_cyan, trail_gold = build_trails()

# CR7 : cycle de course (même échelle pour les 8 images) puis frappe (Ronaldo_Buteur_Frappe, jambe tendue).
RUN_FILES = [os.path.join(RUN_DIR, "Ronaldo_Run%d.png" % i) for i in range(1, 9)]
RUN_MPP = 1.80 / bbox_height_px(RUN_FILES[0])
ron_runs = [sprite("CR7_Course%d" % (i + 1), p, camera, mpp=RUN_MPP) for i, p in enumerate(RUN_FILES)]
KICK_FILE = os.path.join(REPO, "art", "RonaldoMessi", "RonaldoActions", "Ronaldo_Buteur_Frappe.png")
ron_kick, ron_kick_plane = sprite("CR7_Frappe", KICK_FILE, camera, height=1.80)   # pose conseillée par le stagiaire
halo_ron = halo("HaloCR7", CYAN)

# Gardien
K = KEEPERS[KEEPER]
K_DIR = os.path.join(REPO, "art", K["folder"])
K_FILE = lambda action: os.path.join(K_DIR, "%s_Gardien_%s.png" % (KEEPER, action))
K_MPP = K["height"] * CROUCH / bbox_height_px(K_FILE("Attente"))
keep_ready, keep_ready_plane = sprite("Gardien_Attente", K_FILE("Attente"), camera, mpp=K_MPP, mirror=True)
keep_dive, keep_dive_plane = sprite("Gardien_Plongeon", K_FILE("Plongeon"), camera, mpp=K_MPP, mirror=True)
halo_keep = halo("HaloGardien", MAGENTA)


# Voiles plein écran (noir d'ouverture, flashs, fondu au blanc), attachés à la caméra.
def screen_veil(name, color):
    mat = emission_material(name + "Mat", color, 1.0, alpha=0.0)
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1.0)
    obj = mesh_object(name, bm, mat)
    obj.parent = camera
    obj.location = (0, 0, -0.12)
    obj.visible_shadow = False
    return obj, mat


veil_black, veil_black_mat = screen_veil("VoileNoir", (0, 0, 0))
veil_white, veil_white_mat = screen_veil("VoileBlanc", WHITE)

ring_kick_mat = emission_material("OndeFrappeMat", CYAN, 6.0, alpha=0.0)
ring_kick = ring_object("OndeFrappe", 0.86, 1.0, ring_kick_mat)
ring_net_mat = emission_material("OndeButMat", WHITE, 5.0, alpha=0.0)
ring_net = ring_object("OndeBut", 0.8, 1.0, ring_net_mat)

gold_text = principled("TexteOr", GOLD, 0.3, 0.6, emit=(1.0, 0.6, 0.05), emit_strength=0.45)
cyan_text = emission_material("TexteCyan", CYAN, 3.0)
txt_but = text_object("Texte_BUT", "BUT !", 1.0, gold_text, 0.18)
txt_but_shadow = text_object("Texte_BUT_Ombre", "BUT !", 1.0, cyan_text, 0.06)

spark_mats = [emission_material("Etincelle%d" % i, c, 6.0)
              for i, c in enumerate(((1.0, 0.78, 0.2), (1.0, 0.92, 0.55), (1.0, 1.0, 1.0)))]
bm = bmesh.new()
bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
spark_mesh = bpy.data.meshes.new("Etincelle")
bm.to_mesh(spark_mesh)
bm.free()
spark_mesh.materials.append(spark_mats[0])

# =========================================================================== storyboard (images, 30 i/s)
F_FADE_IN_END = 12
F_TOUCH = 16           # 0,5 s : petite touche, le ballon roule ≈ 5,6 m
F_TOUCH_REST = 56      # le ballon s'arrête
F_RUN = 18             # début de la course
F_KICK_POSE = 68       # pose de frappe, jambe tendue, juste avant l'impact
F_KICK = 70            # 2,3 s : impact
F_CUT = 82             # coupe vers le plan du gardien
F_DIVE = 88            # le gardien part (trop tard)
F_NET = 100            # 3,3 s : lucarne, filet
F_BUT = 104
F_WHITE = 205          # 6,8 s : fondu au blanc
RUN_FPS = 14.0         # cadence du cycle de course
KEEPER_POS = Vector((0.15, 15.75, 0.0))
DIVE_DX = -2.3         # plongeon vers la gauche de l'écran (côté du ballon)
CR7_START = TOUCH_BALL.y - 0.5
CR7_KICK = KICK_BALL.y - 0.85   # le pied tendu de la pose de frappe arrive sur le ballon
CR7_X = -0.22


def ball_s(f):
    u = span(f, F_KICK, F_NET)
    return 0.55 * u + 0.45 * ease_out(u, 2.0)


def ball_loc(f):
    if f < F_TOUCH:
        return TOUCH_BALL.copy()
    if f < F_KICK:
        return vlerp(TOUCH_BALL, KICK_BALL, ease_out(span(f, F_TOUCH, F_TOUCH_REST), 2.2))
    if f <= F_NET:
        return path(ball_s(f))
    # Dans le filet : poussée, puis chute et petit rebond au fond de la cage.
    push = HIT + Vector((-0.05, 0.45, -0.1))
    if f < F_NET + 6:
        return vlerp(HIT, push, ease_out(span(f, F_NET, F_NET + 6)))
    t = (f - F_NET - 6) / FPS
    z = push.z - 0.5 * 9.81 * t * t
    p = Vector((push.x + 0.1 * t, push.y - 0.5 * min(t, 0.6), z))
    if z < BALL_R:
        tb = t - math.sqrt(2 * (push.z - BALL_R) / 9.81)
        p.z = BALL_R + max(0.0, 1.6 * tb - 0.5 * 9.81 * tb * tb)
    return p


def cr7_y(f):
    if f < F_RUN:
        return CR7_START
    u = span(f, F_RUN, F_KICK)
    return lerp(CR7_START, CR7_KICK, 0.25 * u + 0.75 * smooth(u))


def run_frame(f):
    """Image du cycle (0..7) ; arrêté = Run1 avant la course."""
    if f < F_RUN:
        return 0
    return int((f - F_RUN) * RUN_FPS / FPS + 1) % 8


def shake(f, f0, amp, dur=14):
    if f < f0 or f > f0 + dur:
        return Vector()
    k = amp * (1 - (f - f0) / dur) ** 2
    return Vector((math.sin(f * 2.9 + f0), math.sin(f * 3.7 + 1.3 * f0), math.sin(f * 4.3 + 2.1))) * k


def shot_of(f):
    return "gardien" if f >= F_CUT else "tireur"


CAM_GOAL_A = Vector((5.6, 7.0, 1.5))
CAM_GOAL_B = Vector((4.9, 8.6, 1.5))
GOAL_LOOK = Vector((-1.4, 15.8, 1.3))


def camera_at(f, shot=None):
    """Position caméra, cible et focale pour l'image f (f peut être fractionnaire)."""
    shot = shot or shot_of(f)
    if shot == "tireur":
        y = cr7_y(f)
        # Plan large de trois quarts arrière (on voit la cage au loin), puis travelling latéral.
        wide_pos = Vector((8.2, CR7_START - 8.5, 2.9))
        wide_tgt = Vector((-0.5, CR7_START + 9.0, 1.4))
        side_pos = Vector((7.2, y - 2.6, 1.35))
        side_tgt = Vector((0.0, y + 2.0, 0.95))
        w = smooth(span(f, 10, F_RUN + 30))
        pos = wide_pos.lerp(side_pos, w)
        tgt = wide_tgt.lerp(side_tgt, w)
        lens = lerp(24, 30, w)
        # Après l'impact, la caméra s'arrête et regarde le ballon partir.
        if f > F_KICK:
            tgt = tgt.lerp(path(ball_s(f)) * 0.35 + tgt * 0.65, smooth(span(f, F_KICK, F_CUT)))
        pos += shake(f, F_KICK, 0.05, 8)
        return pos, tgt, lens
    u = smooth(span(f, F_CUT, F_WHITE))
    pos = CAM_GOAL_A.lerp(CAM_GOAL_B, u) + shake(f, F_NET, 0.1, 16)
    tgt = GOAL_LOOK + Vector((0, 0, 0.25 * u))
    return pos, tgt, 30


def apply_camera(f, shot=None):
    pos, tgt, lens = camera_at(f, shot)
    camera.location = pos
    camera.keyframe_insert("location", frame=f)
    cam_target.location = tgt
    cam_target.keyframe_insert("location", frame=f)
    cam_data.lens = lens
    cam_data.keyframe_insert("lens", frame=f)


def veil_alpha_white(f):
    a = 0.0
    a = max(a, 0.6 * (1 - span(f, F_KICK, F_KICK + 4)) if f >= F_KICK else 0.0)     # flash bref à l'impact
    a = max(a, 0.85 * (1 - span(f, F_NET, F_NET + 6)) if f >= F_NET else 0.0)       # éclair au but
    a = max(a, smooth(span(f, F_WHITE, FRAMES - 6)))
    return min(1.0, a)


def veil_alpha_black(f):
    return 1.0 - smooth(span(f, 1, F_FADE_IN_END))


def ring_state(f, f0, dur, max_r, fade_pow=1.5):
    if f < f0 or f > f0 + dur:
        return 0.001, 0.0
    u = span(f, f0, f0 + dur)
    return max(0.001, max_r * ease_out(u, 3)), (1 - u) ** fade_pow


def keeper_state(f):
    """(position, roulis en degrés, plongeon ?) du gardien."""
    if f < F_DIVE:
        sway = 0.12 * math.sin(f * 0.18)                       # se balance sur ses appuis
        return KEEPER_POS + Vector((sway, 0, 0)), 0.0, False
    u = span(f, F_DIVE, F_DIVE + 20)
    x = DIVE_DX * ease_out(u, 1.6)
    z = 0.9 * math.sin(math.pi * min(1.0, u)) if u < 1 else 0.0  # envol vers la lucarne, puis retombe
    # La pose est déjà allongée (mains en haut à gauche une fois retournée) : bras levés à l'envol,
    # puis le corps se met à plat au sol (roulis négatif = côté gauche de l'écran qui descend).
    roll = 10.0 * math.sin(math.pi * min(1.0, u * 1.6)) - 16.0 * smooth(span(f, F_DIVE + 14, F_DIVE + 22))
    z += 0.12 * smooth(span(f, F_DIVE + 14, F_DIVE + 22))         # le roulis ne doit pas enfoncer les pieds
    return KEEPER_POS + Vector((x, 0, z)), roll, True


# --------------------------------------------------------------------------- objets fixes
ring_kick.location = KICK_BALL
ring_net.location = (HIT.x, 16.8, 0.02)
halo_ron.scale = (1.0, 1.0, 1)
halo_keep.scale = (1.1, 1.1, 1)
txt_but.location = (-0.6, 15.2, 3.35)
_to_cam = CAM_GOAL_A.lerp(CAM_GOAL_B, 0.5) - txt_but.location
txt_but.rotation_euler = (math.radians(90), 0, math.atan2(_to_cam.x, -_to_cam.y))   # face à la caméra du but
txt_but_shadow.parent = txt_but
txt_but_shadow.location = (0.06, -0.05, -0.16)

# --------------------------------------------------------------------------- animation image par image
for f in range(1, FRAMES + 1):
    apply_camera(f)

    # Ballon (roule après la touche, puis trajectoire)
    ball.location = ball_loc(f)
    rolled = (ball.location.y - TOUCH_BALL.y) if f < F_KICK else (KICK_BALL.y - TOUCH_BALL.y)
    spin = 0.0 if f < F_KICK else 1.2 * (min(f, F_NET + 20) - F_KICK)
    ball.rotation_euler = (rolled / BALL_R + spin, 0.3 * spin, 0)
    key(ball, "location", f)
    key(ball, "rotation_euler", f)

    # Traînées : segment derrière le ballon, puis s'efface après le but.
    s = ball_s(f) if f <= F_NET else 1.0
    end = s if f >= F_KICK else 0.0
    start = max(0.0, s - 0.3) if f >= F_KICK else 0.0
    if f > F_NET:
        start = lerp(start, end, smooth(span(f, F_NET, F_NET + 14)))
    for tr in (trail_cyan, trail_gold):
        tr.data.bevel_factor_start = start
        tr.data.bevel_factor_end = max(end, start)
        tr.data.keyframe_insert("bevel_factor_start", frame=f)
        tr.data.keyframe_insert("bevel_factor_end", frame=f)
        key(tr, "hide_render", f, not (F_KICK + 1 <= f <= F_NET + 14))

    # CR7 : arrêté (Run1), course (Run1..8), frappe (Ronaldo_Buteur_Frappe)
    loc = Vector((CR7_X, cr7_y(f), 0))
    rf = run_frame(f)
    for i, (rs, rs_plane) in enumerate(ron_runs):
        rs.location = loc
        key(rs, "location", f)
        key(rs_plane, "hide_render", f, not (f < F_KICK_POSE and i == rf))   # masquer le plan, pas le pivot
    ron_kick.location = Vector((CR7_X, cr7_y(min(f, F_KICK)), 0.0))
    key(ron_kick, "location", f)
    key(ron_kick_plane, "hide_render", f, not (F_KICK_POSE <= f < F_CUT))
    halo_ron.location = ron_kick.location if f >= F_KICK_POSE else loc
    key(halo_ron, "location", f)
    key(halo_ron, "hide_render", f, f >= F_CUT)

    # Gardien
    kp, roll, diving = keeper_state(f)
    keep_ready.location = kp
    keep_dive.location = kp
    keep_dive_plane.rotation_euler = (0, math.radians(roll), 0)
    key(keep_ready, "location", f)
    key(keep_dive, "location", f)
    key(keep_dive_plane, "rotation_euler", f)
    key(keep_ready_plane, "hide_render", f, diving)
    key(keep_dive_plane, "hide_render", f, not diving)
    halo_keep.location = Vector((kp.x, kp.y, 0))
    hk = max(0.4, 1 - kp.z / 1.2)
    halo_keep.scale = (1.1 * hk, 1.1 * hk, 1)
    key(halo_keep, "location", f)
    key(halo_keep, "scale", f)

    # Voiles
    key_fac(veil_black_mat, f, veil_alpha_black(f))
    key_fac(veil_white_mat, f, veil_alpha_white(f))
    key(veil_black, "hide_render", f, veil_alpha_black(f) <= 0.0)
    key(veil_white, "hide_render", f, veil_alpha_white(f) <= 0.0)

    # Ondes de choc
    r, a = ring_state(f, F_KICK, 12, 1.4)
    ring_kick.scale = (r, r, r)
    key(ring_kick, "scale", f)
    key_fac(ring_kick_mat, f, a)
    r, a = ring_state(f, F_NET, 18, 2.0)
    ring_net.scale = (r, r, r)
    key(ring_net, "scale", f)
    key_fac(ring_net_mat, f, a)

    # Filet
    kb = net_back.data.shape_keys.key_blocks["Impact"]
    if f < F_NET:
        kv = 0.0
    else:
        t = (f - F_NET) / FPS
        kv = ease_out(span(f, F_NET, F_NET + 5)) * math.exp(-2.2 * t) * (0.65 + 0.35 * math.cos(t * 14))
        kv = max(kv, 0.25 * math.exp(-0.8 * t))
    kb.value = kv
    kb.keyframe_insert("value", frame=f)

    # « BUT ! » en doré, avec rebond d'échelle
    if f < F_BUT:
        sb = 0.0
    else:
        u = (f - F_BUT) / FPS
        sb = max(0.0, 1 + math.exp(-6 * u) * (-math.cos(u * 22))) * 1.35
    txt_but.scale = (sb, sb, sb)
    key(txt_but, "scale", f)
    key(txt_but, "hide_render", f, f < F_BUT)
    key(txt_but_shadow, "hide_render", f, f < F_BUT)

# Raccord net à la coupe : demi-images pour que le flou de mouvement ne « traîne » pas la coupe.
apply_camera(F_CUT - 0.6, shot_of(F_CUT - 1))
apply_camera(F_CUT - 0.4, shot_of(F_CUT))


# --------------------------------------------------------------------------- étincelles
def spawn_sparks(prefix, count, f0, origin, spread, up, life, size, mats):
    for i in range(count):
        o = link(bpy.data.objects.new("%s%03d" % (prefix, i), spark_mesh))
        o.visible_shadow = False
        o.material_slots[0].link = 'OBJECT'
        o.material_slots[0].material = mats[i % len(mats)]
        born = f0 + random.randint(0, 3)
        lifetime = random.randint(life - 10, life + 10)
        a = random.uniform(0, 2 * math.pi)
        v = Vector((math.cos(a) * random.uniform(0.3, 1.0) * spread,
                    math.sin(a) * random.uniform(0.3, 1.0) * spread * 0.6,
                    random.uniform(0.6, 1.0) * up))
        sz = random.uniform(0.6, 1.4) * size
        p0 = Vector(origin) + Vector((random.uniform(-0.3, 0.3), random.uniform(-0.2, 0.2), random.uniform(0, 0.4)))
        for f in (born - 1, born + lifetime + 1):
            o.scale = (0, 0, 0)
            o.keyframe_insert("scale", frame=f)
        for k in range(lifetime + 1):
            t = k / FPS
            drag = (1 - math.exp(-1.6 * t)) / 1.6
            p = p0 + v * drag + Vector((0, 0, -0.5 * 5.5 * t * t))
            p.z = max(p.z, 0.02)
            o.location = p
            o.keyframe_insert("location", frame=born + k)
            s = sz * (1 - (k / lifetime) ** 2)
            o.scale = (s, s, s)
            o.keyframe_insert("scale", frame=born + k)


spawn_sparks("EtincelleBut", 70, F_NET, (HIT.x, HIT.y - 0.4, HIT.z), 4.0, 3.0, 30, 0.03, spark_mats[2:] + spark_mats[:1])
spawn_sparks("EtincelleTexte", 80, F_BUT, txt_but.location, 5.0, 4.5, 40, 0.035, spark_mats)

d0 = (path(0.03) - path(0)).normalized()
ring_kick.rotation_euler = d0.to_track_quat('Z', 'Y').to_euler()

# =========================================================================== sortie
scene.frame_end = FRAMES
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH, relative_remap=True, compress=True)
print("CINEMATIQUE: scène enregistrée ->", BLEND_PATH, "gardien :", KEEPER)

if STILLS:
    os.makedirs(STILLS_DIR, exist_ok=True)
    scene.render.image_settings.media_type = 'IMAGE'
    scene.render.image_settings.file_format = 'PNG'
    done = []
    for f in STILLS:
        scene.frame_set(f)
        scene.render.filepath = os.path.join(STILLS_DIR, "%s_vs_%s_%03d.png" % (PRESET, KEEPER, f))
        bpy.ops.render.render(write_still=True)
        done.append(scene.render.filepath)
        print("CINEMATIQUE: image", f, "->", scene.render.filepath)
    # Planche des images clés (une ligne), pour la validation.
    try:
        import numpy as np
        import OpenImageIO as oiio
        tiles = [oiio.ImageBuf(p).get_pixels(oiio.FLOAT)[..., :3] for p in done]
        h = min(t.shape[0] for t in tiles)
        gap = np.ones((h, 8, 3), np.float32) * 0.05
        row = []
        for t in tiles:
            row += [t[:h], gap]
        sheet = np.concatenate(row[:-1], axis=1)
        out = os.path.join(STILLS_DIR, "planche_%s_vs_%s.png" % (PRESET, KEEPER))
        oiio.ImageBuf(np.ascontiguousarray(sheet)).write(out)
        print("CINEMATIQUE: planche ->", out)
    except Exception as e:   # la planche est un confort : les images restent écrites
        print("CINEMATIQUE: planche impossible", e)

if RENDER_VIDEO:
    os.makedirs(RENDERS_DIR, exist_ok=True)
    s = scene.render
    s.image_settings.media_type = 'VIDEO'
    s.image_settings.file_format = 'FFMPEG'
    s.ffmpeg.format = 'MPEG4'
    s.ffmpeg.codec = 'H264'
    s.ffmpeg.constant_rate_factor = 'NONE'
    s.ffmpeg.video_bitrate = 9000 if PRESET == "final" else 3500   # kb/s -> ≈ 9,4 Mo pour 8,3 s en final
    s.ffmpeg.maxrate = 11000
    s.ffmpeg.minrate = 0
    s.ffmpeg.buffersize = 9000
    s.ffmpeg.gopsize = 15
    s.ffmpeg.ffmpeg_preset = 'BEST'
    s.ffmpeg.audio_codec = 'NONE'
    s.image_settings.color_mode = 'RGB'
    s.filepath = VIDEO_PATH
    s.use_file_extension = False
    bpy.ops.render.render(animation=True)
    print("CINEMATIQUE: vidéo ->", VIDEO_PATH)
