# Cinématique « Messi 2016 — but final »

Vidéo de 11,8 s (354 images, 30 i/s, 1920 × 1080, sans son). Elle s'inspire de l'action de Messi en 2015 contre un défenseur : conduite de balle, feinte, crochet au ralenti qui fait tomber le défenseur, puis ballon piqué au-dessus du gardien.
Il y a une variante par adversaire (`--opponent`). L'adversaire joue le défenseur. Le gardien est une silhouette anonyme, choix du stagiaire.

Dans le jeu, elle est jouée quand Messi « Real Madrid 2016 » marque le but décisif, côté joueur comme côté ordi. Le fonctionnement est le même que pour la cinématique de CR7.

| Fichier | Rôle |
|---|---|
| `build_scene.py` | Construit la scène dans Blender, l'enregistre, puis rend les images clés, la planche, la comparaison des gardiens ou la vidéo. |
| `../common/scene_commune.py` | Contient les briques communes : stade de nuit, néons, projecteurs, cage, filet, ballon, sprites, texte, voiles, étincelles et sorties. Ce sont des copies identiques des fonctions de la cinématique CR7, que je n'ai pas modifiée. |
| `Messi_ButFinal.blend` | Scène générée par le script (dernier adversaire demandé). |
| `apercus/` | Contient la planche `planche_draft_vs_<Adv>.png`, les images `final_vs_<Adv>_###.png`, `comparaison_gardien_vs_Ronaldo.png` et `controle_CR7/`. |
| `renders/` | Contient `Messi_2016_ButFinal_vs_<Adv>.mp4` (final, environ 8 Mo) et les brouillons `*_brouillon.mp4`. |

## Commandes (Blender 5.3, depuis la racine du dépôt)

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art/Cinematiques/Messi_ButFinal/build_scene.py -- --opponent Ronaldo --preset draft --planche
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art/Cinematiques/Messi_ButFinal/build_scene.py -- --opponent Neymar --preset final --video
```

Options :

- `--opponent` : `Ronaldo`, `Neymar`, `Benzema` ou `Messi`.
- `--gardien` : `silhouette` (par défaut) ou `adversaire`.
- `--stills 37,127` : rend seulement les images indiquées.
- `--compare-gardien` : rend l'image de comparaison des deux gardiens.

Les presets de rendu :

- `draft` : 960 × 540, 16 échantillons.
- `final` : 1920 × 1080, 64 échantillons, H.264 à 5,2 Mb/s.

## Minutage (images de la vidéo, 30 i/s)

| Images | Temps | Phase |
|---|---|---|
| 1–89 | 0–3,0 s | Ouverture depuis le noir. Messi conduit le ballon : alternance Sprint / Dribble, une touche toutes les deux foulées. La caméra le suit en travelling latéral. Le défenseur arrive en courant, puis se met en garde. |
| 90–104 | 3,0–3,5 s | Messi ralentit et fait une feinte de corps. Le défenseur se jette du côté de la feinte. |
| 100–139 | 3,3–4,6 s | **Ralenti** à 0,4× pendant 0,8 s. Le crochet a lieu à l'image 105, avec une onde cyan au sol. La caméra pivote d'environ 44° et zoome. Le défenseur bascule en arrière, glisse, puis reste assis. |
| 139–187 | 4,6–6,2 s | Messi accélère. Le gardien sort à partir de l'image 161. |
| 188–230 | 6,2–7,7 s | Plan du piqué. Le **contact a lieu à l'image 198 (6,57 s)**. Le ballon passe en cloche environ 2,8 m au-dessus du gardien. |
| 231–259 | 7,7–8,6 s | Le **ballon entre dans le filet à l'image 231 (7,67 s)**. Le filet se creuse, avec un éclair, une onde et un tremblement de caméra. « BUT ! » doré apparaît au-dessus du but. |
| 260–283 | 8,6–9,4 s | Fondu au noir (0,4 s), coupe dans le noir, puis retour de l'image. |
| 273–335 | 9,1–11,2 s | Célébration : Messi de face montre son maillot n°10 (`Messi_Celebration_Maillot`), sous un projecteur. La caméra fait un travelling avant lent, avec des étincelles dorées. |
| 336–354 | 11,2–11,8 s | Fondu au blanc. |

Le jeu joue les bruitages de frappe et de filet à 6,567 s et 7,667 s (champs `finalGoalKickSeconds` et `finalGoalImpactSeconds` de la tenue).
Si le moment du piqué ou du filet change, il faut mettre ces deux valeurs à jour dans `Round.unity`.

## Sprites

Tous les sprites regardent à droite. Sur les plans d'action, la caméra reste du côté +X : la droite de l'écran est donc orientée vers le but.
Messi n'est jamais retourné. Le défenseur et le gardien sont retournés pour regarder Messi.

**Messi** (`art/RonaldoMessi/MessiActions/`, sans micro) :

- Conduite et accélération : `Messi_Buteur_Sprint` en alternance avec `Messi_Buteur_Dribble`.
- Feinte : `Messi_Defenseur_Blocage`.
- Crochet et approche du piqué : `Messi_Defenseur_TacleDebout`.
- Piqué : `Messi_Buteur_Frappe`.
- Célébration : `Messi_Celebration_Maillot`, de face, détourage net sans halo.

**Défenseur.** Le mapping est dans `OPPONENTS`. Les hauteurs dépendent de la taille de chaque joueur.

- Approche : `Ronaldo_Run1..8`. Les autres adversaires alternent `Buteur_Sprint` et `Buteur_Dribble`.
- Garde : `Defenseur_Blocage`.
- Il se jette sur la feinte, puis bascule en arrière : `Defenseur_TacleDebout`. Le plan pivote de −6° à +62° autour des pieds et glisse de 0,35 m.
- Au sol : `Defenseur_TacleGlisse`.

**Gardien** : `Gardien_Attente` et `Gardien_Plongeon` de l'adversaire, multipliés par un bleu nuit pour donner une silhouette anonyme.

Le ballon est placé à chaque touche sur la pointe du pied avant de la pose affichée. Cette position a été mesurée sur les PNG.
Entre deux touches, il roule en avant en ralentissant.
