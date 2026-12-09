# Cinématique « CR7 2017 — but final » (v2)

Vidéo de 8,3 s (250 images, 30 i/s, 1920 × 1080), une par adversaire : le gardien est le personnage adverse.
**En attente de validation par le stagiaire** : pas d'intégration au jeu tant que la vidéo n'est pas validée.

| Fichier | Rôle |
|---|---|
| `build_scene.py` | Construit toute la scène dans Blender, l’enregistre et la rend (brouillon ou final). |
| `CR7_ButFinal.blend` | Scène générée par le script (régénérée à chaque exécution, dernier gardien demandé). |
| `apercus/` | Images clés PNG et planches `planche_<preset>_vs_<Gardien>.png`. Les `final_*.png` sont ceux de la v1. |
| `renders/` | Vidéos `CR7_2017_ButFinal_vs_<Gardien>.mp4` (final) et `..._brouillon.mp4` (draft). |

Le cycle de course vient de `art/RonaldoMessi/Run/Ronaldo_Run1..8.png`, découpés depuis `Ronaldo_Run_Sheet.png`
par `art/RonaldoMessi/Run/decouper_planche.py`.

## Commandes (Blender 5.3, depuis la racine du dépôt)

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art/Cinematiques/CR7_ButFinal/build_scene.py -- --keeper Messi --preset draft --stills 22,45,74,96,112
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art/Cinematiques/CR7_ButFinal/build_scene.py -- --keeper Messi --preset draft --video
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art/Cinematiques/CR7_ButFinal/build_scene.py -- --keeper Neymar --preset final --video
```

`--keeper` : `Messi`, `Neymar`, `Benzema` ou `Ronaldo`. `draft` : 960 × 540, 16 échantillons. `final` : 1920 × 1080, 64 échantillons, H.264 à 9 Mb/s (≈ 9,4 Mo).

## Storyboard

| Temps | Images | Plan |
|---|---|---|
| 0–0,6 s | 1–18 | Ouverture depuis le noir, plan large de trois quarts : CR7 arrêté avec le ballon à ≈ 28 m de la cage, le gardien au loin. Petite touche (image 16), le ballon roule ≈ 5,6 m. |
| 0,6–2,2 s | 18–68 | CR7 court dessus (Ronaldo_Run1..8 à 14 i/s) ; la caméra passe en travelling latéral. |
| 2,2–2,7 s | 68–82 | Frappe de loin : Ronaldo_Buteur_Frappe (jambe tendue), flash bref à l'impact (image 70), anneau cyan, traînées cyan et or. |
| 2,7–3,5 s | 82–104 | Plan du gardien face au tireur : pose d'attente, plongeon trop tard (image 88), le ballon entre en lucarne (image 100), filet creusé, éclair. |
| 3,5–6,8 s | 104–205 | « BUT ! » doré avec rebond et étincelles ; le gardien reste au sol. |
| 6,8–8,3 s | 205–250 | Fondu au blanc. |

Poses fournies par le stagiaire (dossiers `Actions`) :

- Frappe de CR7 : `art/RonaldoMessi/RonaldoActions/Ronaldo_Buteur_Frappe.png` (jambe tendue), affichée 2 images avant l'impact.
- Gardien : `<Perso>_Gardien_Attente.png` puis `<Perso>_Gardien_Plongeon.png`, dans `art/RonaldoMessi/MessiActions/`,
  `art/RonaldoMessi/RonaldoActions/`, `art/Neymar/Actions/` et `art/Benzema/Actions/`.
  Plongeon : déplacement latéral de 2,3 m, envol de 0,9 m, bras levés vers le ballon puis corps à plat au sol.

Toutes ces poses regardent à droite : celles du gardien sont retournées pour qu'il regarde CR7 (vers la gauche de l'écran).
Échelle : la pose d'attente (accroupie) mesure 0,78 × la taille réelle du joueur ; le plongeon garde la même échelle.
Le matériau des sprites resserre l'alpha (0,35 → 0,8) pour supprimer le liseré peu opaque des découpes.
Tout est animé image par image par des fonctions Python : deux exécutions donnent la même vidéo.
