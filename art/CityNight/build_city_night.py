import bpy
import math
import random
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "game/Assets/Game/Art/CityNight"
ART.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 12
scene.cycles.use_denoising = True
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.film_transparent = True
scene.world.color = (.18, .18, .18)
scene.view_settings.view_transform = "AgX"
rng = random.Random(12)
groups = {}
group = None

def material(name, color, glow=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = .73
    shader.inputs["Emission Color"].default_value = (*color, 1)
    shader.inputs["Emission Strength"].default_value = glow
    return mat

def start(name):
    global group
    group = bpy.data.collections.new(name)
    scene.collection.children.link(group)
    groups[name] = group

def finish(name, mat):
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(mat)
    if group:
        for old in list(obj.users_collection):
            old.objects.unlink(obj)
        group.objects.link(obj)
    return obj

def box(name, p, size, mat, bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p)
    obj = finish(name, mat)
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        mod = obj.modifiers.new("Bords", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        obj.modifiers.new("Normales", "WEIGHTED_NORMAL")
    return obj

def oval(name, p, size, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, location=p)
    obj = finish(name, mat)
    obj.scale = size
    return obj

def rod(name, a, b, radius, mat, vertices=12, end_radius=None):
    axis = Vector(b) - Vector(a)
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius,
        radius2=radius if end_radius is None else end_radius,
        depth=axis.length, location=(Vector(a)+Vector(b))*.5)
    obj = finish(name, mat)
    obj.rotation_euler = axis.to_track_quat("Z", "Y").to_euler()
    return obj

def flat(name, points, depth, mat):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(x,depth,z) for x,z in reversed(points)], [], [tuple(range(len(points)))])
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    group.objects.link(obj)
    mesh.materials.append(mat)

ink = material("Bleu nuit", (.012,.026,.057))
steel = material("Acier", (.13,.21,.25), .12)
white = material("Blanc froid", (.66,.79,.86), .24)
cyan = material("Turquoise", (.015,.46,.59))
orange = material("Orange", (.72,.13,.042))
sky = material("Ciel", (.008,.025,.071), .38)
window = material("Fenêtres ambre", (.82,.32,.073), 1.7)
lamp = material("Projecteurs", (.69,.86,1), 4.5)
dark_turf = material("Gazon sombre", (.023,.115,.115))
light_turf = material("Gazon clair", (.031,.154,.147))

start("Terrain")
box("Ciel", (0,5,3.4), (34,.2,16), sky)
for i in range(-9,10):
    x = i * 1.36
    height = rng.uniform(2.0,5.1)
    base = 1.42
    shade = rng.uniform(.033,.081)
    facade = material("Façade", (shade*.65,shade,shade*1.52))
    box("Immeuble", (x,4,base+height/2), (1.29,.35,height), facade)
    for row in range(int(height/.43)):
        for col in range(3):
            box("Fenêtre",(x+(col-1)*.34,3.80,base+.24+row*.43),
                (.15,.03,.18), window if rng.random()<.24 else ink)
box("Muret", (0,1.9,1.32), (31,.24,.71), steel)
for i in range(-16,17):
    x = i*.86
    color = cyan if i%4 in (0,1) else orange
    flat("Peinture", [(x-.52,1.05),(x-.31,1.05),(x+.18,1.58),(x-.10,1.54)], 1.75, color)
for i in range(-54,55):
    x = i*.23
    for direction in (-1,1):
        rod("Maille",(x,2.1,1.67),(x+1.50*direction,2.1,3.17),.009,steel,4)
for i in range(-6,7):
    rod("Montant",(i*2.15,2.03,1.66),(i*2.15,2.03,3.23),.038,steel)
for z in (1.67,3.17):
    rod("Traverse",(-15,2.03,z),(15,2.03,z),.026,steel)
for x in (-7.35,7.35):
    rod("Poteau",(x,1.65,1.7),(x,1.65,6.45),.06,steel)
    box("Rampe",(x,1.62,6.37),(1.34,.20,.63),ink,.05)
    for col in (-1,0,1):
        for row in (-1,1):
            box("Phare",(x+col*.39,1.48,6.37+row*.137),(.32,.08,.23),lamp,.024)
for i in range(-11,12):
    flat("Bande",[(i*1.45,-2.6),((i+1)*1.45,-2.6),((i+1)*1.17,1.0),(i*1.17,1.0)],
        2.8, dark_turf if i%2 else light_turf)
for i in range(220):
    x,z = rng.uniform(-12,12),rng.uniform(-2.2,.95)
    flat("Grain",[(x,z),(x+.026,z),(x+.013,z+.013)],2.76,
        steel if rng.random()<.14 else dark_turf)
rod("Ligne arrière",(-15,2.73,.98),(15,2.73,.98),.025,white)
rod("Ligne centrale",(0,2.73,-2.5),(0,2.73,1),.023,white)
for i in range(64):
    a,b = [2*math.pi*j/64 for j in (i,i+1)]
    rod("Rond central",(1.62*math.cos(a),2.71,.33*math.sin(a)),
        (1.62*math.cos(b),2.71,.33*math.sin(b)),.020,white,6)

def actor(name, jersey, skin, braids):
    start(name)
    trim = material(name+" ombre", tuple(c*.46 for c in jersey.diffuse_color[:3]))
    lace = material(name+" accent", tuple(min(c*1.38+.10,1) for c in jersey.diffuse_color[:3]))
    for side, hip, knee, ankle in (
        ("Arrière",(-.11,.12,.97),(-.32,.13,.56),(-.48,.13,.13)),
        ("Avant",(.15,-.09,.98),(.35,-.10,.60),(.22,-.13,.14)),
    ):
        rod("Short "+side,hip,Vector(hip).lerp(Vector(knee),.60),.145,trim,10,.12)
        rod("Jambe "+side,Vector(hip).lerp(Vector(knee),.53),knee,.103,skin,10,.079)
        rod("Mollet "+side,knee,ankle,.079,skin,10,.052)
        rod("Chaussette "+side,ankle,Vector(ankle).lerp(Vector(knee),.47),.069,white,10,.082)
        oval("Chaussure "+side,(ankle[0]+.08,ankle[1]-.02,.088),(.20,.109,.081),ink)
        box("Semelle "+side,(ankle[0]+.085,ankle[1]-.02,.025),(.32,.17,.036),lace,.014)
    torso = box("Maillot",(.015,0,1.29),(.54,.363,.66),jersey,.112)
    torso.rotation_euler.y = .16
    oval("Col",(.052,0,1.568),(.167,.185,.092),white)
    rod("Cou",(.08,0,1.56),(.13,0,1.78),.106,skin)
    oval("Visage",(.146,-.015,1.885),(.204,.167,.243),skin)
    oval("Nez",(.343,-.046,1.892),(.058,.071,.047),skin)
    oval("Bouche",(.313,-.117,1.802),(.065,.032,.021),ink)
    oval("Oeil",(.273,-.139,1.93),(.047,.031,.023),white)
    oval("Iris",(.300,-.161,1.930),(.022,.015,.022),ink)
    rod("Sourcil",(.233,-.155,1.980),(.306,-.149,1.966),.017,ink)
    oval("Oreille",(.003,-.152,1.865),(.049,.039,.065),skin)
    for j in range(12):
        a = j*math.tau/12
        oval("Cheveux",(.073+.145*math.cos(a),.12*math.sin(a),2.045+.038*math.cos(a)),
            (.087,.075,.078),ink)
    if braids:
        for i in range(3):
            a=(-.037,-.13+i*.08,2.06)
            b=(-.32,-.17+i*.09,2.0-i*.04)
            c=(-.48,-.17+i*.10,1.94-i*.055)
            rod("Tresse",a,b,.033,ink)
            rod("Tresse",b,c,.028,ink)
    for shoulder, elbow, hand in (
        ((.205,.09,1.48),(.47,.065,1.38),(.51,-.14,1.75)),
        ((-.19,-.13,1.48),(-.37,-.23,1.25),(.054,-.24,1.18)),
    ):
        rod("Manche",shoulder,Vector(shoulder).lerp(Vector(elbow),.57),.121,jersey)
        rod("Bras",Vector(shoulder).lerp(Vector(elbow),.50),elbow,.069,skin)
        rod("Avant-bras",elbow,hand,.067,skin,12,.052)
        oval("Main",hand,(.076,.071,.075),skin)

actor("Joueur",cyan,material("Peau cuivre",(.36,.156,.085)),True)
actor("Ordi",orange,material("Peau miel",(.58,.278,.139)),False)
start("Micro")
rod("Manche",(.107,0,-.071),(-.112,0,.082),.029,ink)
rod("Bague",(-.066,0,.051),(-.091,0,.068),.035,steel)
oval("Grille",(-.127,0,.090),(.055,.058,.055),steel)
start("Ballon")
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=.18)
ball = finish("Cuir",white)
ball.data.materials.append(ink)
for index,face in enumerate(ball.data.polygons):
    if index % 20 in (0,1,2,3,11):
        face.material_index = 1
start("But")
for a,b in (
    ((0,-.59,0),(0,-.59,1.88)), ((0,.59,0),(0,.59,1.88)),
    ((0,-.59,1.88),(0,.59,1.88)), ((0,-.59,1.88),(-.97,-.59,1.40)),
    ((0,.59,1.88),(-.97,.59,1.40)), ((-.97,-.59,0),(-.97,-.59,1.40)),
    ((-.97,-.59,1.4),(-.97,.59,1.4)),
):
    rod("Cadre",a,b,.047,white)
for i in range(11):
    x=-i*.097
    rod("Filet",(x,-.55,.02),(x,-.55,1.88+x*.48),.007,steel,6)
for i in range(11):
    z=.025+i*.13
    rod("Filet",(-.96,-.55,z),(0,-.55,z),.007,steel,6)

group = None
def aim(obj, point):
    obj.rotation_euler = (Vector(point)-obj.location).to_track_quat("-Z","Y").to_euler()

for pos, energy, color in (
    ((-3,-7,7),1200,(.72,.88,1)), ((5,-4,4),620,(1,.70,.48)),
    ((0,3,7),900,(.39,.68,1)),
):
    bpy.ops.object.light_add(type="AREA",location=pos)
    light=bpy.context.object
    light.data.energy=energy
    light.data.color=color
    light.data.shape="DISK"
    light.data.size=6
    aim(light,(0,0,1))
bpy.ops.object.camera_add(location=(0,-18,0))
cam=bpy.context.object
cam.data.type="ORTHO"
scene.camera=cam

# Width / height and center in Unity units. The central line at z=0 is the standing plane.
frames = {
    "Terrain": (24,12,0,3.8,1920,960),
    "Joueur": (1.40,2.30,0,1.10,280,460),
    "Ordi": (1.40,2.30,0,1.10,280,460),
    "Micro": (.36,.30,0,0,144,120),
    "Ballon": (.40,.40,0,0,160,160),
    "But": (1.20,2.10,-.49,1.0,240,420),
}

def setup_camera(cx, cz, width):
    cam.location=(cx,-18,cz)
    aim(cam,(cx,0,cz))
    cam.data.ortho_scale=width

for name,(width,height,cx,cz,pixels_x,pixels_y) in frames.items():
    for key,collection in groups.items():
        collection.hide_render = key != name
    setup_camera(cx,cz,max(width,height))
    scene.render.resolution_x=pixels_x
    scene.render.resolution_y=pixels_y
    scene.render.resolution_percentage=100
    scene.render.filepath=str(ART/(name+".png"))
    bpy.ops.render.render(write_still=True)

for collection in groups.values():
    collection.hide_render=False
setup_camera(0,2.6,24)
scene.render.resolution_x=1920
scene.render.resolution_y=768
scene.render.filepath="//"
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name("CityNight.blend")))


