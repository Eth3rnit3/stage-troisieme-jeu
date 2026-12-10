# -*- coding: utf-8 -*-
"""
Cinématique « Messi — but final » (BROUILLON, ≈ 10,5 s, 30 i/s, EEVEE, style 2,5D).

Inspirée de l'action célèbre de Messi en 2015 face à un défenseur : conduite de balle, feinte de corps,
crochet soudain (ralenti 0,4×) qui fait tomber le défenseur en arrière, accélération, ballon piqué
au-dessus du gardien qui sort, filet, « BUT ! », fondu au blanc.

Le défenseur ET le gardien sont le personnage adverse (--opponent), comme dans la cinématique CR7.
Par défaut, le gardien est une silhouette sombre teintée (choix du stagiaire) ; --gardien adversaire met le personnage adverse.

Exemples (depuis la racine du dépôt) :
  blender -b --factory-startup -P art/Cinematiques/Messi_ButFinal/build_scene.py -- --opponent Ronaldo --preset draft --planche
  blender -b --factory-startup -P art/Cinematiques/Messi_ButFinal/build_scene.py -- --opponent Ronaldo --preset draft --video
  blender -b --factory-startup -P art/Cinematiques/Messi_ButFinal/build_scene.py -- --opponent Ronaldo --compare-gardien
  ... --stills 30,100,140   (images isolées, numéros d'images de la vidéo)

Le temps est écrit en « temps du récit » S (secondes) ; une courbe de vitesse (ralenti 0,4× au crochet)
donne S pour chaque image de la vidéo. Tout est animé image par image : deux exécutions donnent la même vidéo.
"""
import bisect
import math
import os
import random
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "common"))
sys.dont_write_bytecode = True
import scene_commune as sc  # noqa: E402
from scene_commune import CYAN, MAGENTA, WHITE, BALL_R, smooth, ease_out, ease_in, lerp, span, key, key_fac  # noqa: E402

REPO = sc.REPO
ART = sc.ART_DIR
BLEND_PATH = os.path.join(HERE, "Messi_ButFinal.blend")
STILLS_DIR = os.path.join(HERE, "apercus")
RENDERS_DIR = os.path.join(HERE, "renders")

arg = sc.parse_args(sys.argv)
PRESET = str(arg("--preset", "draft"))
STILLS = [int(x) for x in str(arg("--stills", "")).split(",") if x.strip().isdigit()]
RENDER_VIDEO = bool(arg("--video", False))
PLANCHE = bool(arg("--planche", False))
COMPARE_KEEPER = bool(arg("--compare-gardien", False))
OPPONENT = str(arg("--opponent", "Ronaldo"))
KEEPER_STYLE = str(arg("--gardien", "silhouette"))   # silhouette (choix du stagiaire) | adversaire
FPS = 30
random.seed(2015)

# =========================================================================== sprites
# Tous les sprites regardent à droite. La caméra reste du côté +X : la droite de l'écran ≈ +Y = vers le but.
# Messi (protagoniste) n'est donc jamais retourné ; le défenseur et le gardien (adversaire) le sont, pour regarder Messi.
MESSI_DIR = os.path.join(ART, "RonaldoMessi", "MessiActions")
MESSI_POSES = {                     # nom de phase : (fichier SANS micro, hauteur en m de la silhouette affichée)
    "course_a": ("Messi_Buteur_Sprint.png", 1.52),        # foulée allongée (touche de balle)
    "course_b": ("Messi_Buteur_Dribble.png", 1.45),       # appuis rassemblés, conduite
    "feinte": ("Messi_Defenseur_Blocage.png", 1.42),      # appuis écartés, épaules qui plongent
    "crochet": ("Messi_Defenseur_TacleDebout.png", 1.45), # jambe tendue qui crochète (aussi : approche du piqué)
    "pique": ("Messi_Buteur_Frappe.png", 1.45),           # jambe qui remonte après le ballon piqué
    "celebration": ("Messi_Celebration_Maillot.png", 1.72), # de face, montre son maillot n°10 (plan final)
}
# Repères de pied mesurés sur les PNG (fraction de la hauteur, depuis le centre de la silhouette) :
# pointe du pied avant + rayon du ballon -> distance ballon / centre du joueur, en mètres.
BALL_LEAD = {"course_a": 0.55, "feinte": 0.62, "crochet": 0.74, "pique": 0.66}


def _opp(folder, name, h, run=None, run_fps=8.0):
    """Mapping de poses d'un adversaire. h = taille du joueur ; les hauteurs sont relatives à Ronaldo (1,87 m)."""
    k = h / 1.87
    d = os.path.join(ART, folder)
    p = lambda action: os.path.join(d, "%s_%s.png" % (name, action))
    return dict(
        name=name, height=h,
        # approche en courant (cycle Run de Ronaldo ; sinon alternance Sprint / Dribble)
        course=run or [(p("Buteur_Sprint"), 1.62 * k), (p("Buteur_Dribble"), 1.52 * k)],
        course_fps=14.0 if run else run_fps,
        garde=(p("Defenseur_Blocage"), 1.55 * k),       # jockey, appuis écartés
        mord=(p("Defenseur_TacleDebout"), 1.60 * k),    # se jette sur la feinte, jambe tendue
        sol=(p("Defenseur_TacleGlisse"), 1.05 * k),     # assis au sol, appui main en arrière : fin de chute
        gardien_attente=p("Gardien_Attente"),
        gardien_plongeon=p("Gardien_Plongeon"),
    )


RON_RUN = [(os.path.join(ART, "RonaldoMessi", "Run", "Ronaldo_Run%d.png" % i), 1.80) for i in range(1, 9)]
OPPONENTS = {
    "Ronaldo": _opp(os.path.join("RonaldoMessi", "RonaldoActions"), "Ronaldo", 1.87, run=RON_RUN),
    "Messi": _opp(os.path.join("RonaldoMessi", "MessiActions"), "Messi", 1.70),
    "Neymar": _opp(os.path.join("Neymar", "Actions"), "Neymar", 1.75),
    "Benzema": _opp(os.path.join("Benzema", "Actions"), "Benzema", 1.85),
}
if OPPONENT not in OPPONENTS:
    raise SystemExit("--opponent doit valoir : " + ", ".join(OPPONENTS))
if KEEPER_STYLE not in ("adversaire", "silhouette"):
    raise SystemExit("--gardien doit valoir : adversaire ou silhouette")
OPP = OPPONENTS[OPPONENT]
CROUCH = 0.78                       # comme la cinématique CR7 : pose d'attente = 0,78 × la taille
SILHOUETTE_TINT = (0.10, 0.11, 0.20)
SUFFIX = "" if PRESET == "final" else "_brouillon"
VIDEO_PATH = os.path.join(RENDERS_DIR, "Messi_2016_ButFinal_vs_%s%s.mp4" % (OPPONENT, SUFFIX))

# =========================================================================== récit (temps S en secondes)
S_FEINTE = 2.95        # Messi ralentit, feinte de corps
S_MORD = 3.22          # le défenseur se jette du côté de la feinte
S_CROCHET = 3.40       # contact du crochet
S_REPRISE = 3.66       # Messi repart en courant
S_CHUTE = 3.45         # le défenseur perd l'équilibre
S_SOL = 3.72           # ... touche le sol (assis), glisse
SLOW = (3.28, 3.44, 3.76, 3.92)   # ralenti : rampe 1 -> 0,4, palier 0,4×, rampe 0,4 -> 1 (temps du récit)
SLOW_SPEED = 0.4
S_SORTIE = 4.65        # le gardien sort
S_CUT_PIQUE = 5.55     # coupe : plan du piqué
S_PIQUE = 5.88         # contact du ballon piqué
FLIGHT = 1.10          # durée du lob
S_NET = S_PIQUE + FLIGHT
S_BUT = S_NET + 0.08         # « BUT ! » doré au-dessus du but, dans le plan du piqué
S_NOIR = S_NET + 0.95        # fondu au noir (0,4 s)
S_CUT_CELEB = S_NOIR + 0.45  # coupe dans le noir : plan de célébration
S_CELEB = S_CUT_CELEB        # Messi montre son maillot n°10
S_WHITE = S_CUT_CELEB + 2.1
S_END = S_WHITE + 0.6


def story_speed(S):
    a, b, c, d = SLOW
    if S < a or S > d:
        return 1.0
    if S < b:
        return lerp(1.0, SLOW_SPEED, smooth(span(S, a, b)))
    if S < c:
        return SLOW_SPEED
    return lerp(SLOW_SPEED, 1.0, smooth(span(S, c, d)))


# Table image -> temps du récit (image 1 = S 0).
S_OF = [0.0, 0.0]
while S_OF[-1] < S_END:
    s0 = S_OF[-1]
    mid = s0 + 0.5 * story_speed(s0) / FPS
    S_OF.append(s0 + story_speed(mid) / FPS)
FRAMES = len(S_OF) - 1


def S_at(f):
    """Temps du récit pour une image (fractionnaire possible)."""
    f = max(1.0, min(float(FRAMES), f))
    i = int(math.floor(f))
    if i >= FRAMES:
        return S_OF[FRAMES]
    return lerp(S_OF[i], S_OF[i + 1], f - i)


def frame_of(S):
    return max(1, min(FRAMES, bisect.bisect_left(S_OF, S, 1)))


# --------------------------------------------------------------------------- Messi : vitesse, position
def messi_speed(S):
    if S < 2.55:
        return 5.6
    if S < 3.30:
        return lerp(5.6, 2.0, smooth(span(S, 2.55, 3.30)))
    if S < 3.45:
        return lerp(2.0, 1.4, span(S, 3.30, 3.45))
    if S < 3.95:
        return lerp(1.4, 3.5, smooth(span(S, 3.45, 3.95)))
    if S < 5.60:
        return lerp(3.5, 8.0, smooth(span(S, 3.95, 5.60)))
    if S < S_PIQUE:
        return lerp(8.0, 6.5, span(S, 5.60, S_PIQUE))
    return lerp(6.5, 0.0, ease_out(span(S, S_PIQUE, S_PIQUE + 0.75), 1.6))


DT = 0.001
_ys, _phis = [0.0], [0.0]
for i in range(int(S_END / DT) + 2):
    v = messi_speed(i * DT)
    _ys.append(_ys[-1] + v * DT)
    _phis.append(_phis[-1] + (3.4 + 0.22 * v) * DT)     # foulées par seconde selon la vitesse
CHIP_Y = 6.0                                           # le ballon piqué part de là (≈ 10 m du but)
_Y0 = CHIP_Y - BALL_LEAD["pique"] - _ys[int(S_PIQUE / DT)]


def _table(tab, S):
    x = max(0.0, S) / DT
    i = min(int(x), len(tab) - 2)
    return lerp(tab[i], tab[i + 1], x - i)


def messi_y(S):
    return _Y0 + _table(_ys, S)


def stride(S):
    return _table(_phis, S)


def messi_x(S):
    x = -0.38 * math.sin(math.pi * span(S, S_FEINTE, S_CROCHET))            # feinte : épaules vers la gauche
    x += 1.30 * ease_out(span(S, S_CROCHET, 3.95), 2.2)                      # crochet : coupe vers la caméra
    x -= 0.85 * smooth(span(S, 4.1, 5.5))                                    # revient dans l'axe du but
    x += 0.65 * smooth(span(S, S_PIQUE + 0.1, S_PIQUE + 0.9))                # s'écarte du gardien après le piqué
    return x


def messi_pose(S):
    if S < S_FEINTE or S_REPRISE <= S < S_PIQUE - 0.12 or S_PIQUE + 0.45 <= S < S_CELEB:  # après le piqué, il court encore jusqu'au noir
        return "course_a" if int(math.floor(stride(S))) % 2 == 0 else "course_b"
    if S < S_CROCHET - 0.04:
        return "feinte"
    if S < S_REPRISE:
        return "crochet"
    if S < S_PIQUE + 0.03:
        return "crochet"          # jambe qui glisse sous le ballon
    if S < S_PIQUE + 0.45:
        return "pique"
    return "celebration"


def messi_pos(S):
    return Vector((messi_x(S), messi_y(S), 0.0))


S_CROCHET_Y = messi_y(S_CROCHET)

# --------------------------------------------------------------------------- ballon
DEPTH = 0.12      # le ballon passe juste devant le plan du sprite (côté caméra) pour ne pas être coupé par les pieds


def foot_ball(S, pose):
    p = messi_pos(S)
    return Vector((p.x + DEPTH, p.y + BALL_LEAD[pose], BALL_R))


# Touches : à chaque début de foulée « course_a » paire (une touche toutes les deux foulées), puis feinte, crochet, piqué.
EVENTS = [(0.0, foot_ball(0.0, "course_a") + Vector((0, 0.25, 0)), 2.0)]
_prev = 0
for i in range(1, int(S_PIQUE / 0.005)):
    S = i * 0.005
    n = int(math.floor(stride(S)))
    if n != _prev and n % 2 == 0 and (0.3 < S < S_FEINTE - 0.2 or S_REPRISE + 0.12 < S < S_PIQUE - 0.3):
        EVENTS.append((S, foot_ball(S, "course_a"), 1.4))
    _prev = n
EVENTS.append((S_FEINTE + 0.04, foot_ball(S_FEINTE + 0.04, "feinte"), 1.8))
EVENTS.append((S_CROCHET, foot_ball(S_CROCHET, "crochet"), 1.8))
EVENTS.sort(key=lambda e: e[0])
# Le segment qui suit le crochet part vite sur le côté (puissance plus forte = démarrage sec).
EVENTS = [(t, p, 3.2 if abs(t - S_CROCHET) < 1e-6 else k) for t, p, k in EVENTS]
CHIP0 = foot_ball(S_PIQUE, "pique")
EVENTS.append((S_PIQUE, CHIP0, 1.8))
HIT = Vector((0.35, 17.85, 1.20))   # filet du fond, au centre, mi-hauteur
LOB_H = 2.2                          # passe ≈ 2,8 m au-dessus du gardien, ≈ 2,2 m sur la ligne (barre à 2,44 m)


def lob(s):
    s = max(0.0, min(1.0, s))
    p = CHIP0.lerp(HIT, s)
    p.z = BALL_R + (HIT.z - BALL_R) * s + 4 * LOB_H * s * (1 - s)
    return p


def ball_at(S):
    if S < S_PIQUE:
        for (t0, p0, k), (t1, p1, _) in zip(EVENTS, EVENTS[1:]):
            if t0 <= S < t1:
                return p0.lerp(p1, ease_out(span(S, t0, t1), k))
        return EVENTS[0][1].copy()
    if S <= S_NET:
        return lob(span(S, S_PIQUE, S_NET))
    push = HIT + Vector((-0.05, 0.45, -0.1))
    if S < S_NET + 0.2:
        return HIT.lerp(push, ease_out(span(S, S_NET, S_NET + 0.2)))
    t = S - S_NET - 0.2
    z = push.z - 0.5 * 9.81 * t * t
    p = Vector((push.x + 0.1 * t, push.y - 0.5 * min(t, 0.6), z))
    if z < BALL_R:
        tb = t - math.sqrt(2 * (push.z - BALL_R) / 9.81)
        p.z = BALL_R + max(0.0, 1.6 * tb - 0.5 * 9.81 * tb * tb)
    return p


# --------------------------------------------------------------------------- défenseur (adversaire)
def defender_state(S):
    """(phase, position des pieds, roulis en degrés). Il regarde Messi (vers la gauche de l'écran)."""
    yc = S_CROCHET_Y
    if S < 1.5:
        return "course", Vector((0.0, lerp(yc + 9.0, yc + 3.4, ease_out(S / 1.5, 1.6)), 0)), 0.0
    if S < S_MORD:
        y = lerp(yc + 3.4, yc + 1.75, smooth(span(S, 1.5, 2.6)))
        return "garde", Vector((0.08 * math.sin(S * 7.0), y, 0)), 0.0
    if S < S_CHUTE:
        u = ease_out(span(S, S_MORD, S_CHUTE), 2)
        return "mord", Vector((lerp(0.08 * math.sin(S_MORD * 7.0), -0.45, u), yc + 1.75 - 0.3 * u, 0)), -6.0 * u
    base = Vector((-0.45, yc + 1.45, 0))
    if S < S_SOL:
        u = span(S, S_CHUTE, S_SOL)
        # bascule en arrière autour des pieds (haut du sprite vers la droite de l'écran), petite glissade
        return "mord", base + Vector((0, 0.35 * ease_in(u, 1.5), 0)), lerp(-6.0, 62.0, ease_in(u, 2.0))
    u = span(S, S_SOL, S_SOL + 0.3)
    p = base + Vector((0, 0.35 + 0.55 + 0.35 * ease_out(u, 2), 0.05 * math.sin(math.pi * min(1.0, u * 1.6))))
    return "sol", p, 12.0 * (1 - ease_out(u, 2))


# --------------------------------------------------------------------------- gardien (adversaire ou silhouette)
KEEPER_POS = Vector((0.15, 15.75, 0.0))
KEEPER_OUT = Vector((0.10, 11.4, 0.0))


def keeper_state(S):
    """(position, roulis en degrés, plongeon ?)."""
    if S < S_SORTIE:
        return KEEPER_POS + Vector((0.12 * math.sin(S * 5.4), 0, 0)), 0.0, False
    if S < S_PIQUE + 0.12:
        u = smooth(span(S, S_SORTIE, S_PIQUE))
        bob = 0.05 * abs(math.sin(S * 14))
        return KEEPER_POS.lerp(KEEPER_OUT, u) + Vector((0, 0, bob * (1 - u))), 0.0, False
    u = span(S, S_PIQUE + 0.12, S_PIQUE + 0.72)
    z = 0.85 * math.sin(math.pi * u) if u < 1 else 0.0
    # Bras tendus vers le ballon qui passe au-dessus (côté gauche de l'écran qui monte), puis à plat au sol.
    roll = 34.0 * math.sin(math.pi * min(1.0, u * 1.4)) - 16.0 * smooth(span(S, S_PIQUE + 0.55, S_PIQUE + 0.8))
    p = KEEPER_OUT + Vector((0, -0.5 * ease_out(u, 2), z + 0.12 * smooth(span(S, S_PIQUE + 0.5, S_PIQUE + 0.8))))
    return p, roll, True


# =========================================================================== construction de la scène
scene = sc.reset_scene(FRAMES, FPS)
sc.setup_render(scene, PRESET)
camera, cam_data, cam_target = sc.build_camera(scene)
sc.build_pitch()
net_back = sc.build_goal(HIT)
sc.build_city(wall_y0=-34.0)
sc.build_floodlights(target=(0, 2, 0))
ball = sc.build_ball()
trail_cyan, trail_gold = sc.build_trails(lob)

messi = {k: sc.sprite("Messi_" + k, os.path.join(MESSI_DIR, f), camera, height=h) for k, (f, h) in MESSI_POSES.items()}
halo_messi = sc.halo("HaloMessi", CYAN)

# Défenseur : la course garde une seule échelle (celle de la première image), comme le cycle de CR7.
run_mpp = OPP["course"][0][1] / sc.bbox_height_px(OPP["course"][0][0])
def_run = [sc.sprite("Def_Course%d" % i, f, camera, mpp=run_mpp, mirror=True) for i, (f, h) in enumerate(OPP["course"])]
def_poses = {k: sc.sprite("Def_" + k, OPP[k][0], camera, height=OPP[k][1], mirror=True) for k in ("garde", "mord", "sol")}
halo_def = sc.halo("HaloDefenseur", MAGENTA)

k_mpp = OPP["height"] * CROUCH / sc.bbox_height_px(OPP["gardien_attente"])
tint = SILHOUETTE_TINT
keep_ready, keep_ready_plane = sc.sprite("Gardien_Attente", OPP["gardien_attente"], camera, mpp=k_mpp, mirror=True, tint=tint)
keep_dive, keep_dive_plane = sc.sprite("Gardien_Plongeon", OPP["gardien_plongeon"], camera, mpp=k_mpp, mirror=True, tint=tint)
halo_keep = sc.halo("HaloGardien", MAGENTA)


def set_keeper_style(style):
    for plane in (keep_ready_plane, keep_dive_plane):
        n = next(n for n in plane.active_material.node_tree.nodes if n.type == "MIX" and n.data_type == 'RGBA')
        n.inputs["Factor"].default_value = 1.0 if style == "silhouette" else 0.0


set_keeper_style(KEEPER_STYLE)

veil_black, veil_black_mat = sc.screen_veil("VoileNoir", (0, 0, 0), camera)
veil_white, veil_white_mat = sc.screen_veil("VoileBlanc", WHITE, camera)
ring_cut_mat = sc.emission_material("OndeCrochetMat", CYAN, 6.0, alpha=0.0)
ring_cut = sc.ring_object("OndeCrochet", 0.86, 1.0, ring_cut_mat)
ring_net_mat = sc.emission_material("OndeButMat", WHITE, 5.0, alpha=0.0)
ring_net = sc.ring_object("OndeBut", 0.8, 1.0, ring_net_mat)
txt_but, txt_but_shadow = sc.but_text()
spark_mesh, spark_mats = sc.spark_setup()

# --------------------------------------------------------------------------- caméra (fonction du temps du récit)
F_CROCHET = frame_of(S_CROCHET)
F_PIQUE = frame_of(S_PIQUE)
F_NET = frame_of(S_NET)
F_BUT = frame_of(S_BUT)
ORBIT_C = Vector((0.3, S_CROCHET_Y + 1.05, 0.85))
CELEB_M = messi_pos(S_CELEB)                                  # Messi arrêté, de face, le but derrière lui
CAM_CELEB_A, CAM_CELEB_B = CELEB_M + Vector((0.5, -3.7, 0.8)), CELEB_M + Vector((0.4, -3.0, 0.85))
CELEB_LOOK_A, CELEB_LOOK_B = CELEB_M + Vector((0, 0, 0.95)), CELEB_M + Vector((0, 0, 0.9))


def shot_of(S):
    if S < S_CUT_PIQUE:
        return "travelling"
    if S < S_CUT_CELEB:
        return "pique"
    return "celebration"


def camera_at(S, f, shot=None):
    shot = shot or shot_of(S)
    if shot == "travelling":
        m = messi_y(S)
        # ouverture large -> travelling latéral -> plan serré (Messi + défenseur)
        pos, tgt, lens = Vector((9.5, m - 6.5, 2.8)), Vector((0.0, m + 5.0, 1.2)), 24.0
        w = smooth(span(S, 0.2, 1.4))
        pos, tgt, lens = pos.lerp(Vector((7.0, m - 2.2, 1.45)), w), tgt.lerp(Vector((0.2, m + 2.2, 0.9)), w), lerp(lens, 30, w)
        w = smooth(span(S, 2.3, 3.22))
        pos, tgt, lens = pos.lerp(Vector((5.8, m - 1.1, 1.3)), w), tgt.lerp(Vector((0.2, m + 1.5, 0.85)), w), lerp(lens, 34, w)
        # crochet : la caméra pivote autour de l'action (≈ 40°) et zoome
        th = math.radians(lerp(-14.0, 30.0, smooth(span(S, 3.20, 3.92))))
        orb = ORBIT_C + Vector((6.2 * math.cos(th), 6.2 * math.sin(th), 0.45))
        w = smooth(span(S, 2.95, 3.36))
        pos, tgt = pos.lerp(orb, w), tgt.lerp(ORBIT_C, w)
        lens = lerp(lens, lerp(34, 40, smooth(span(S, 3.30, 3.62))), w)
        # relance : retour au travelling, plus large et plus haut pour voir le gardien sortir
        w = smooth(span(S, 3.92, 5.0))
        pos, tgt = pos.lerp(Vector((7.6, m - 3.4, 1.8)), w), tgt.lerp(Vector((0.0, m + 3.8, 1.0)), w)
        lens = lerp(lens, 27, w)
        pos += sc.shake(f, F_CROCHET, 0.035, 10)
        return pos, tgt, lens
    if shot == "pique":
        u = smooth(span(S, S_CUT_PIQUE, S_NET))
        pos = Vector((9.0, 7.6, 1.25)).lerp(Vector((8.2, 8.6, 1.35)), u) + sc.shake(f, F_NET, 0.1, 16)
        tgt = Vector((0.0, 8.2, 1.2)).lerp(Vector((0.0, 11.6, 1.55)), smooth(span(S, S_CUT_PIQUE, S_NET)))
        return pos, tgt, 26
    u = smooth(span(S, S_CUT_CELEB, S_END))          # travelling avant lent
    return CAM_CELEB_A.lerp(CAM_CELEB_B, u), CELEB_LOOK_A.lerp(CELEB_LOOK_B, u), 35


def apply_camera(f, shot=None):
    S = S_at(f)
    pos, tgt, lens = camera_at(S, f, shot)
    camera.location = pos
    camera.keyframe_insert("location", frame=f)
    cam_target.location = tgt
    cam_target.keyframe_insert("location", frame=f)
    cam_data.lens = lens
    cam_data.keyframe_insert("lens", frame=f)


def veil_alpha_white(S):
    a = 0.85 * (1 - span(S, S_NET, S_NET + 0.2)) if S >= S_NET else 0.0      # éclair au but
    return min(1.0, max(a, smooth(span(S, S_WHITE, S_END - 0.15))))


def veil_alpha_black(S):
    a = 1.0 - smooth(span(S, 0.0, 0.4))                                       # ouverture
    a = max(a, smooth(span(S, S_NOIR, S_NOIR + 0.4)) * (1 - smooth(span(S, S_CUT_CELEB + 0.08, S_CUT_CELEB + 0.4))))
    return a


# --------------------------------------------------------------------------- objets fixes
ring_cut.location = foot_ball(S_CROCHET, "crochet") * Vector((1, 1, 0)) + Vector((0, 0, 0.02))
ring_net.location = (HIT.x, 16.8, 0.02)
txt_but.location = Vector((0.2, 15.2, 3.45))
_to_cam = Vector((8.4, 8.4, 1.3)) - Vector(txt_but.location)          # face à la caméra du piqué
txt_but.rotation_euler = (math.radians(90), 0, math.atan2(_to_cam.x, -_to_cam.y))

# Projecteur du plan de célébration : lumière zénithale sur Messi (tache au sol) et faisceau visible.
celeb_spot_data = bpy.data.lights.new("SpotCelebration", 'SPOT')
celeb_spot_data.energy = 6000
celeb_spot_data.spot_size = math.radians(32)
celeb_spot_data.spot_blend = 0.5
celeb_spot_data.color = (1.0, 0.9, 0.7)
celeb_spot = sc.link(bpy.data.objects.new("SpotCelebration", celeb_spot_data))
celeb_spot.location = CELEB_M + Vector((0.0, 0.6, 7.5))
celeb_spot.rotation_euler = (CELEB_M - celeb_spot.location).to_track_quat('-Z', 'Y').to_euler()
_bm = sc.bmesh.new()
sc.bmesh.ops.create_cone(_bm, cap_ends=False, segments=32, radius1=0.15, radius2=1.6, depth=7.3)
sc.bmesh.ops.translate(_bm, vec=(0, 0, -3.65), verts=_bm.verts)
celeb_beam = sc.mesh_object("FaisceauCelebration", _bm, bpy.data.materials["Faisceau"])
celeb_beam.location = celeb_spot.location
celeb_beam.rotation_euler = celeb_spot.rotation_euler
celeb_beam.visible_shadow = False

# --------------------------------------------------------------------------- animation image par image
rolled = 0.0
prev_ball = None
for f in range(1, FRAMES + 1):
    S = S_at(f)
    apply_camera(f)

    # Ballon
    bp = ball_at(S)
    if prev_ball is not None:
        rolled += (bp - prev_ball).length
    prev_ball = bp
    ball.location = bp
    ball.rotation_euler = (rolled / BALL_R, 0.15 * rolled / BALL_R, 0)
    key(ball, "location", f)
    key(ball, "rotation_euler", f)

    # Traînées du lob
    s = span(S, S_PIQUE, S_NET)
    start = max(0.0, s - 0.35)
    if S > S_NET:
        start = lerp(start, 1.0, smooth(span(S, S_NET, S_NET + 0.45)))
    for tr in (trail_cyan, trail_gold):
        tr.data.bevel_factor_start = start
        tr.data.bevel_factor_end = max(s, start)
        tr.data.keyframe_insert("bevel_factor_start", frame=f)
        tr.data.keyframe_insert("bevel_factor_end", frame=f)
        key(tr, "hide_render", f, not (S_PIQUE + 0.03 <= S <= S_NET + 0.45))

    # Messi
    pose = messi_pose(S)
    mp = messi_pos(S)
    for k, (piv, plane) in messi.items():
        piv.location = mp
        key(piv, "location", f)
        key(plane, "hide_render", f, k != pose)
    halo_messi.location = mp
    key(halo_messi, "location", f)

    # Défenseur
    phase, dp, droll = defender_state(S)
    run_i = int(S * OPP["course_fps"]) % len(def_run)
    for i, (piv, plane) in enumerate(def_run):
        piv.location = dp
        key(piv, "location", f)
        key(plane, "hide_render", f, not (phase == "course" and i == run_i))
    for k, (piv, plane) in def_poses.items():
        piv.location = dp
        key(piv, "location", f)
        plane.rotation_euler = (0, math.radians(droll if k == phase else 0.0), 0)
        key(plane, "rotation_euler", f)
        key(plane, "hide_render", f, k != phase)
    halo_def.location = Vector((dp.x, dp.y + (0.5 if phase == "sol" else 0.0), 0))
    key(halo_def, "location", f)

    # Gardien
    kp, kroll, diving = keeper_state(S)
    keep_ready.location = kp
    keep_dive.location = kp
    keep_dive_plane.rotation_euler = (0, math.radians(kroll), 0)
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

    # Projecteur de célébration (seulement dans ce plan)
    key(celeb_spot, "hide_render", f, S < S_CUT_CELEB)
    key(celeb_beam, "hide_render", f, S < S_CUT_CELEB)

    # Voiles
    key_fac(veil_black_mat, f, veil_alpha_black(S))
    key_fac(veil_white_mat, f, veil_alpha_white(S))
    key(veil_black, "hide_render", f, veil_alpha_black(S) <= 0.0)
    key(veil_white, "hide_render", f, veil_alpha_white(S) <= 0.0)

    # Ondes : crochet (cyan, au sol) et but (blanche)
    r, a = sc.ring_state(f, F_CROCHET, 22, 1.3)
    ring_cut.scale = (r, r, r)
    key(ring_cut, "scale", f)
    key_fac(ring_cut_mat, f, a)
    r, a = sc.ring_state(f, F_NET, 18, 2.0)
    ring_net.scale = (r, r, r)
    key(ring_net, "scale", f)
    key_fac(ring_net_mat, f, a)

    # Filet
    kb = net_back.data.shape_keys.key_blocks["Impact"]
    kb.value = sc.net_impact_value(f, F_NET, FPS)
    kb.keyframe_insert("value", frame=f)

    # « BUT ! »
    sb = sc.but_scale(f, F_BUT, FPS)
    txt_but.scale = (sb, sb, sb)
    key(txt_but, "scale", f)
    key(txt_but, "hide_render", f, f < F_BUT or S >= S_CUT_CELEB)
    key(txt_but_shadow, "hide_render", f, f < F_BUT or S >= S_CUT_CELEB)

# Raccords nets aux coupes : demi-images pour que le flou de mouvement ne « traîne » pas la coupe.
for S_cut in (S_CUT_PIQUE, S_CUT_CELEB):
    fc = frame_of(S_cut)
    apply_camera(fc - 0.6, shot_of(S_at(fc - 1)))
    apply_camera(fc - 0.4, shot_of(S_at(fc)))

sc.spawn_sparks(spark_mesh, "EtincelleBut", 70, F_NET, (HIT.x, HIT.y - 0.4, HIT.z), 4.0, 3.0, 30, 0.03,
                spark_mats[2:] + spark_mats[:1], FPS)
sc.spawn_sparks(spark_mesh, "EtincelleTexte", 80, F_BUT, txt_but.location, 5.0, 4.5, 40, 0.035, spark_mats, FPS)
sc.spawn_sparks(spark_mesh, "EtincelleCeleb", 50, frame_of(S_CELEB + 0.2), CELEB_M + Vector((0, 0.4, 1.6)), 2.2, 2.6, 45,
                0.022, spark_mats[:2], FPS)

# =========================================================================== sortie
scene.frame_end = FRAMES
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH, relative_remap=True, compress=True)
print("CINEMATIQUE: scène enregistrée ->", BLEND_PATH, "adversaire :", OPPONENT, "gardien :", KEEPER_STYLE)
print("CINEMATIQUE: %d images (%.2f s) ; crochet image %d, piqué %d, filet %d, BUT %d, blanc %d"
      % (FRAMES, FRAMES / FPS, F_CROCHET, F_PIQUE, F_NET, F_BUT, frame_of(S_WHITE)))
for name, S in (("feinte", S_FEINTE), ("ralenti début", SLOW[0]), ("ralenti fin", SLOW[3]), ("sortie gardien", S_SORTIE),
                ("coupe piqué", S_CUT_PIQUE), ("coupe célébration", S_CUT_CELEB)):
    print("CINEMATIQUE: %s : S %.2f s -> image %d (%.2f s)" % (name, S, frame_of(S), (frame_of(S) - 1) / FPS))

PREFIX = "%s_vs_%s" % (PRESET, OPPONENT)
if PLANCHE:
    keys = [1.2, 3.05, S_CROCHET + 0.03, S_SOL - 0.02, 4.75, S_PIQUE + 0.45, S_NET + 0.6, S_CUT_CELEB + 0.5,
            S_CUT_CELEB + 1.6]
    sc.render_stills(scene, sorted({frame_of(k) for k in keys}), STILLS_DIR, PREFIX,
                     "planche_%s.png" % PREFIX, cols=3)
if STILLS:
    sc.render_stills(scene, STILLS, STILLS_DIR, PREFIX)
if COMPARE_KEEPER:
    fk = frame_of(S_PIQUE + 0.40)
    outs = []
    for style in ("adversaire", "silhouette"):
        set_keeper_style(style)
        outs += sc.render_stills(scene, [fk], STILLS_DIR, "gardien_%s_vs_%s" % (style, OPPONENT))
    set_keeper_style(KEEPER_STYLE)
    sc.make_sheet(outs, os.path.join(STILLS_DIR, "comparaison_gardien_vs_%s.png" % OPPONENT), 2)
if RENDER_VIDEO:
    sc.render_video(scene, VIDEO_PATH, PRESET, bitrate=5200 if PRESET == "final" else 3500)   # ≈ 8 Mo en final
