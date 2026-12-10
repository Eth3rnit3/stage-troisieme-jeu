# Concepts et production des assets

**Codex est l’assistant principal pour les concepts et les assets. Claude Code prend en charge le développement et leur intégration dans Unity.** Blender sert à la création 3D et aux rendus, via son MCP. Les besoins audio suivent [AUDIO.md](AUDIO.md).

Les croquis du stagiaire définissent l’intention : personnages, décor et composition d’un écran. Codex intervient ensuite pour explorer des variantes, produire les ressources et préparer leurs exports. Le choix des propositions et les itérations restent pilotés par le stagiaire.

## Flux de production

1. Partir d’un croquis et de la story à servir ; préciser style, proportions, palette et usage dans le jeu.
2. Avec Codex, produire un concept ou un asset ciblé. Pour la 3D, utiliser Blender MCP ; pour les images, vérifier l’accès à l’outil de génération configuré dans Codex.
3. Comparer les variantes et retenir une version. Contrôler lisibilité en jeu, échelle, poids et formats.
4. Conserver le fichier source et l’export prévu pour Unity. Claude Code intègre l’asset, règle ses paramètres et teste le résultat en situation.

Les sources de production sont conservées dans `art/` à la racine ; les exports intégrés rejoignent `game/Assets/Game/Art/` ou `Audio/` selon le [cadre d’architecture](ARCHITECTURE.md).

Pour un modèle 3D, conserver le `.blend` et un export explicite compatible avec Unity, par exemple FBX. Pour les images et les sons, définir le format et les dimensions ou la durée selon l’usage. Ne pas remplacer silencieusement les fichiers sur lesquels une autre session travaille.

## Remplacer les visuels et sons provisoires

Le premier round utilise des formes simples et des sons synthétisés au lancement. Pour intégrer un asset final, sélectionner l’objet `Round` de la scène `Assets/Game/Scenes/Round.unity` et renseigner le champ correspondant du composant `RoundBootstrap`. Un champ vide garde le placeholder.

| Champ de l’Inspecteur | Contenu attendu |
|---|---|
| Personnages, Maps | Personnages jouables avec leurs tenues, et terrains proposés dans les menus. Voir [Personnages, tenues et maps](#personnages-tenues-et-maps). |
| Visuals > Player Prefab / Cpu Prefab | Utilisés seulement si la liste **Personnages** est vide. Même convention que les prefabs de tenue : footballeur vu de côté, **pivot aux pieds**, environ 5,9 unités de haut (Ronaldo ; Messi accroupi ≈ 4,4), enfants optionnels `MainMicro` (main qui tient le micro ; **inactif** si le micro est déjà dessiné) et `Pied` (pied qui frappe). |
| Visuals > Mic Prefab | Micro, pivot au niveau de la prise en main ; placé dans `MainMicro`. |
| Visuals > Ball Prefab | Ballon, pivot au centre, environ 0,7 unité de diamètre. |
| Visuals > Goal Prefab | But vu de côté, pivot au sol sur la ligne de but, filet vers la gauche (x négatif), environ 2,2 unités de haut. Enfant optionnel `Cible` : point visé par le tir ; enfant optionnel `Sol` : sol du filet où le ballon retombe. Sans rendu si les cages sont dessinées dans le décor (`CageDessinee.prefab`). |
| Visuals > Pitch Prefab | Utilisé seulement si la liste **Maps** est vide. Terrain et décor ; la ligne des pieds est à y = 0 dans le prefab. Le décor plein écran couvre le cadrage large 16:9 avec une petite marge (secousse de caméra). |
| Visuals > Ui Font, couleurs | Police de l’interface et couleurs des maillots provisoires. |
| Morceaux | Un élément par morceau proposé avant le match : nom affiché, clip en boucle, tempo (BPM) et instant du premier temps dans le fichier. Voir [Morceaux](#morceaux). |
| Sounds | Bruitages : Parfait, OK, Raté, QTE réussi, frappe, but. |

Les animations de fin (dribble, crochet, tir, but) déplacent uniquement les objets : un sprite fixe ou un personnage animé fonctionne sans changer le code.

### Poses des rappeurs

À chaque « Parfait », le rappeur dont c’est le tour prend une de ses poses au hasard (jamais deux fois la même d’affilée) ; il revient à sa pose de base au début de chaque tour et avant le crochet, le tir et le but. Les poses sont réglées sur le composant `PoseSwitcher` de `Ronaldo.prefab` et `Messi.prefab` (même GameObject que le SpriteRenderer) :

- **Base Pose** : sprite hors « Parfait » (vide = sprite du SpriteRenderer) ;
- **Poses** : liste de sprites, une case par pose ; **Lift** décale la pose vers le haut, en unités (0,3 pour le saut `Ronaldo_Pose1`, 0 ailleurs : pieds au sol).

Pour ajouter ou remplacer une pose : déposer le PNG détouré dans `Assets/Game/Art/RonaldoMessi/Poses/` (copie source dans `art/RonaldoMessi/Poses/`), même sens du regard que la pose de base du personnage (dans les PNG, Ronaldo regarde vers la droite et Messi vers la gauche ; le Flip X du prefab Messi s’applique à toutes ses poses), sans micro supplémentaire. Le jeu retourne ensuite le personnage entier selon son côté (voir [Personnages, tenues et maps](#personnages-tenues-et-maps)). Import : Sprite Single, pivot **Bottom Center** (le PNG doit être recadré au ras des pieds), filtre Bilinear, sans compression ni mipmaps, et le PPU de la planche (73 pour Ronaldo, 88 pour Messi) : la tête doit avoir la même taille à l’écran que sur la pose de base. Puis glisser le sprite dans une case de **Poses**. Un prefab sans `PoseSwitcher` (formes provisoires) garde simplement sa pose.

### Poses de réussite (QTE)

Quand un rappeur réussit son QTE (Espace pendant la jauge), il prend une pose de réussite avec un petit grossissement, puis revient seul à sa pose de base. Les QTE réussis alternent strictement entre la pose A et la pose B : deux QTE réussis à la suite n’ont jamais la même pose. Un QTE raté ne déclenche rien, et la réaction ne change ni les points ni le résultat. Le tour suivant, la séquence du but et **Rejouer** remettent toujours la pose de base.

Fichiers utilisés en attendant les poses dessinées d’après les croquis du stagiaire :

| Prefab | Success Pose A | Success Pose B |
|---|---|---|
| `Ronaldo.prefab` | `Ronaldo_Pose1.png` (saut, poing serré), Lift 0,3 | `Ronaldo_Pose5.png` (poing levé), Lift 0 |
| `Messi.prefab` | `Messi_Pose1.png` (saut, poing serré), Lift 0 | `Messi_Pose5.png` (poing levé), Lift 0 |
| `Benzema.prefab` | `Benzema_Pose5.png` (saut, poing levé), Lift 0,3 | `Benzema_Pose2.png` (poing levé), Lift 0 |
| `Neymar.prefab` | `Neymar_Pose5.png` (saut, poing levé), Lift 0,3 | `Neymar_Pose2.png` (poing levé), Lift 0 |

- Sources : `art/RonaldoMessi/Poses/` ; exports importés : `game/Assets/Game/Art/RonaldoMessi/Poses/`. Benzema et Neymar : `art/Benzema/`, `art/Neymar/` ; exports dans `game/Assets/Game/Art/Benzema/Poses/` et `game/Assets/Game/Art/Neymar/Poses/`.
- Réglages sur le composant `PoseSwitcher` du prefab, rubrique **Pose de réussite (QTE)** :
  - **Success Pose A / B** : sprite et **Lift**, comme pour les poses de « Parfait ». Une case vide est remplacée par l’autre ; si les deux sont vides, il n’y a pas de réaction.
  - **Success Pose Duration** : durée en secondes de temps réel. Le ralenti du but ne l’allonge pas. Valeur par défaut : 0,8.
  - **Success Punch Scale** : grossissement à l’apparition. 1 = aucun effet ; valeur par défaut : 1,15.

Pour remplacer une pose de réussite :

1. Déposer le PNG détouré dans `art/RonaldoMessi/Poses/` (source), puis dans `game/Assets/Game/Art/RonaldoMessi/Poses/`. Par exemple : `Ronaldo_Reussite1.png`.
2. Garder le même sens du regard que la pose de base. Ne pas ajouter de second micro.
3. Utiliser les mêmes réglages d’import que les autres poses : Texture Type **Sprite (2D and UI)**, Sprite Mode **Single**, Alpha Is Transparency, pivot **Bottom Center** (PNG recadré au ras des pieds), Filter Mode **Bilinear**, Compression **None**, sans mipmaps, et le PPU de la planche (73 pour Ronaldo, 88 pour Messi).
4. Glisser le sprite dans **Success Pose A** ou **B** du `PoseSwitcher`. Régler **Lift** si la pose est en l’air.
5. Vérifier avec les tests PlayMode `SuccessPoseTests`, puis avec les captures `VisualCaptureTests.CaptureSuccessPoses` (`5_reussite_A.png`, `6_reussite_B.png` dans `%TEMP%\RoundCaptures`).

## Personnages, tenues et maps

Les menus proposent, dans cet ordre : personnage du joueur, sa tenue, personnage de l’ordi, sa tenue, map, morceau. Tout vient de la scène `Round`, objet `Round`, composant `RoundBootstrap`, rubriques **Personnages** et **Maps**. N’importe quel personnage peut jouer à gauche (joueur) comme à droite (ordi), et le même personnage peut être choisi des deux côtés (miroir). Les couleurs restent liées au côté : cyan pour le joueur, orange pour l’ordi.

Contenu actuel :

| Personnage | Tenue (libellé) | Prefab | Sens natif |
|---|---|---|---|
| Ronaldo (`ronaldo`) | Real Madrid 2017 (`real-madrid-2017`) | `Art/RonaldoMessi/Ronaldo.prefab` | Right |
| Messi (`messi`) | Real Madrid 2016 (`real-madrid-2016`) | `Art/RonaldoMessi/Messi.prefab` | Right |
| Benzema (`benzema`) | Real Madrid 2022 (`real-madrid-2022`) | `Art/Benzema/Benzema.prefab` | Right |
| Neymar (`neymar`) | Santos 2011 (`santos-2011`) | `Art/Neymar/Neymar.prefab` | Right |

| Map | Vignette | Décor | But |
|---|---|---|---|
| City Night (`city-night`) | `CityNight_Decor_1920x1080.png` | `Decor.prefab` | `CageDessinee.prefab` |

### Orientation : le « sens natif »

Chaque tenue indique **Native Facing** : le sens du regard du prefab **tel qu’il s’affiche dans la scène, Flip X compris**. Le jeu en déduit seul le retournement : le joueur, à gauche, regarde vers la droite ; l’ordi, à droite, regarde vers la gauche. Tout l’intérieur du prefab est retourné ensemble : sprite, poses de « Parfait » (8 pour Ronaldo et Messi, 6 pour Benzema et Neymar), poses de réussite et de célébration (et leur **Lift**), `MainMicro`, `Pied`. Le tir part vers la cage adverse et la caméra cadre le bon côté sans réglage supplémentaire.

- `Ronaldo2017.png` regarde vers la droite, Flip X décoché : le prefab regarde à droite, **Right**.
- `Messi2016.png` (et ses poses) regarde vers la gauche ; Flip X est coché dans `Messi.prefab`, qui s’affiche donc vers la droite : **Right** aussi.
- `Benzema_Idle.png`, `Neymar_Idle.png` et toutes leurs poses regardent vers la droite, Flip X décoché : **Right**.
- Un futur prefab qui s’affiche vers la gauche sans Flip X : **Left**.

Repère simple : ouvrir le prefab ; s’il regarde vers la droite dans la vue Scene, choisir Right, sinon Left. L’enfant `Pied` doit être placé devant le personnage (côté du regard), il sert de repère aux tests.

### Ajouter une tenue à un personnage

1. Préparer le prefab de la tenue comme les prefabs existants : SpriteRenderer (pivot aux pieds, tri 12), `PoseSwitcher` avec la pose de base, les poses de « Parfait » et de réussite **de la même tenue**, enfants `MainMicro` (inactif si le micro est dessiné) et `Pied`. Le plus simple : dupliquer `Ronaldo.prefab` (Ctrl+D) et remplacer les sprites.
2. Sources dans `art/RonaldoMessi/`, exports et prefab dans `game/Assets/Game/Art/RonaldoMessi/` (mêmes réglages d’import que les poses).
3. `RoundBootstrap` > **Personnages** > le personnage > **Outfits** > `+` : **Id** (minuscules, sans espace, par exemple `portugal-2016`), **Label** (« Portugal 2016 »), **Prefab**, **Native Facing**.
4. Play : l’écran de tenue liste la nouvelle tenue, l’aperçu change au survol.

### Ajouter un personnage

1. Créer au moins un prefab de tenue (étapes ci-dessus).
2. **Personnages** > `+` : **Id** (`zidane`), **Display Name** (« Zidane »), **Outfits** (au moins une).
3. Portrait de la grille : laisser **Portrait** vide pour recadrer automatiquement le sprite de base sur le haut du corps (**Portrait Crop** = part du sprite montrée depuis le haut, 0,5 par défaut) ; ou glisser un sprite carré dédié.
4. La grille affiche au plus 3 portraits par ligne, en lignes aussi pleines que possible (4 personnages : 2 × 2 ; 5 : 3 + 2). Les flèches haut et bas changent de ligne vers la case la plus proche à l’écran, en boucle ; gauche et droite suivent l’ordre de lecture. Le premier personnage est proposé au joueur, le deuxième à l’ordi.
5. Pour un PNG en pied, étroit (Benzema, Neymar), **Portrait Crop** 0,35 cadre tête et buste sur toute la largeur de la case.

### Ajouter une map

1. Préparer un décor plein écran comme `Decor.prefab` (ligne des pieds à y = 0, tri −10) et, si les cages sont dessinées dans le décor, un but invisible comme `CageDessinee.prefab` (enfants `Cible` et `Sol`).
2. **Maps** > `+` : **Id** (`stade`), **Display Name** (« Stade »), **Thumbnail** (vignette 16:9 ; vide = sprite du décor), **Decor Prefab**, **Goal Prefab** (vide = **Visuals > Goal Prefab**).
3. Play : la carte apparaît sur l’écran de map, le fond des menus suit la map mise en avant.

### Configuration par défaut (tests et mode automatique)

Rubrique **Test** > **Default Setup** : index du personnage et de la tenue du joueur et de l’ordi, de la map et du morceau (0 = premier de chaque liste). Valeurs actuelles : Ronaldo (0) contre Messi (1), City Night (0), Bitume (0). Quand **Auto Play** n’est pas sur Off, les menus sont sautés et cette configuration est jouée ; les tests PlayMode qui appellent `Restart(mode)` l’utilisent aussi.

### Vérifier

Tests EditMode `MatchSetupTests` et `MatchSetupFlowTests` ; tests PlayMode `MenuFlowTests` (parcours clavier et souris, Échap, Rejouer, Menu) et `MatchupOrientationTests` (10 combinaisons, dont chaque nouveau personnage côté joueur et côté ordi et en miroir ; plus un contrôle des prefabs : aucune pose vide, poses de réussite, `MainMicro` inactif ; à chaque frame : chacun regarde l’adversaire ; tir vers la bonne cage, une gerbe, +1 but) ; captures `MenuCaptureTests` (`20_titre.png` à `30_but_messi_vs_ronaldo.png` dans `%TEMP%\RoundCaptures`) et `NewCharactersCaptureTests` (`40_grille_4_persos.png` à `49_taille_neymar_vs_messi.png` : grille, tenues, match Benzema contre Neymar, poses, tailles comparées à Ronaldo et Messi).

## Morceaux

Avant le match, l’avant-dernier écran des menus propose les morceaux de la liste **Morceaux** du `RoundBootstrap` (boutons, touches 1 / 2 ou flèches + Entrée). Le clip, le tempo et le décalage du morceau choisi sont appliqués ensemble, puis le match est construit à 0–0. **Rejouer** garde le même morceau (et toute la configuration). En mode automatique (rubrique Test), les menus sont sautés et **Default Setup > Song** désigne le morceau joué (0 = premier).

| Morceau affiché | Fichier | BPM | Beat Offset Seconds | Durée | Début du QTE |
|---|---|---:|---:|---:|---:|
| Bitume — 90 BPM | `Bitume_90BPM.wav` | 90 | 0 | 16 s (24 temps) | 13,333 s (temps 20) |
| Dernier Round — 125 BPM | `DernierRound_125BPM.wav` | 125 | 0 | 11,52 s (24 temps) | 9,6 s (temps 20) |

- **Provenance** : instrumentaux originaux générés hors de Unity par `art/Musique/generer_beats.ps1` (synthèse C# compilée par PowerShell, sans réseau ni échantillon externe). Le script réécrit les deux WAV dans son dossier.
- **Sources** : `art/Musique/` (WAV et script) ; **exports importés** : `game/Assets/Game/Audio/`.
- **Format** : WAV PCM 16 bits, mono, 48 000 Hz. Chaque clip compte exactement 24 temps et commence sur le temps 0 (offset 0). Les deux fichiers accentuent le temps 20, où s’ouvre le QTE.
- **Placement** : les motifs des rounds sont écrits en temps (`BeatPattern`). Avec les réglages actuels, le premier appui tombe au temps 4 (4 × 60 / BPM + offset) et le QTE au temps 20 ; il dure 1,2 s et se termine avant la fin du clip.
- **Import** : imposé par `SongAudioImportSettings` (Editor) à tout fichier de `Assets/Game/Audio/` : Load Type **Decompress On Load**, Compression **PCM**, **Preload Audio Data**, sans Load In Background, fréquence d’origine. Aucune compression Vorbis/MP3, dont le décodage peut décaler le début du clip.

Pour ajouter un morceau :

1. Produire un instrumental original (ou de licence connue) en WAV, au tempo fixe, dont le temps 0 est repéré. Pour garder le placement actuel, il doit couvrir au moins 20 temps + la durée du QTE ; 24 temps conviennent.
2. Déposer la source dans `art/Musique/` (avec le script ou les informations de production), puis le WAV dans `game/Assets/Game/Audio/`. Les réglages d’import sont appliqués automatiquement.
3. Dans la scène `Round`, objet `Round`, composant `RoundBootstrap` : ajouter un élément à **Morceaux** (Display Name, Clip, Bpm, Beat Offset Seconds = instant du temps 0 dans le fichier, en secondes).
4. Vérifier : tests EditMode `SongTimingTests` (ajouter le morceau aux cas), tests PlayMode `SongSelectionTests`, puis à l’oreille en Play : la première flèche sur le temps 4 et l’ouverture du QTE sur l’accent. Une alerte s’affiche dans la Console si le clip est plus court que la fin du QTE.

## Effet de but

À l’entrée du ballon dans la cage, une **gerbe de particules** unique (confettis et petites étincelles blanches) jaillit du point visé (`Cible`) aux couleurs du buteur : cyan pour le joueur, orange pour l’ordi. Elle s’ajoute au flash et au gros « BUT ! » du but final. Les particules retombent sous la gravité et ont toutes disparu au plus tard après **Effect Duration** ; le round suivant les efface de toute façon et Rejouer reconstruit la scène.

- **Code** : `Unity/Presentation/GoalParticles.cs` (ParticleSystem construit au lancement, matériau des sprites, sans asset externe), déclenché par `GoalSequence` (phase « But et célébration »). Effacé par `StageView.ResetForRound`.
- **Réglages** : scène `Round`, objet `Round`, composant `RoundBootstrap`, rubrique **Visuels > Goal Effect** :

| Champ | Défaut | Effet |
|---|---:|---|
| Burst Count | 60 | Nombre de particules de la gerbe (une seule émission par but). |
| Effect Size | 1 | Multiplie la taille des particules et la distance parcourue (0,5 = moitié, 1,5 = +50 %). |
| Effect Duration | 0,8 s | Durée de vie maximale d’une particule, en temps réel (0,2 à 2 s). Rester sous 1,3 s, la durée de la célébration. |

Pendant le mode Play, une valeur modifiée s’applique dès le but suivant, mais Unity l’oublie à la sortie du mode Play : reporter la valeur retenue hors Play, puis enregistrer la scène.

Pour remplacer l’effet par un flash local, un texte « BUT ! » ou un prefab de particules :

1. Écrire un composant de Presentation qui implémente `IGoalEffect` : `Play(position, couleurDuButeur)` une fois par but, `Clear()` au round suivant, `PlayCount` et `IsVisible` pour les tests.
2. Dans `StageView.Build`, remplacer la ligne `GoalEffect = GoalParticles.Create(...)` par la création du nouvel effet. Rien d’autre à changer : la séquence du but et le nettoyage passent par l’interface.
3. Vérifier avec les tests PlayMode `GoalCelebrationTests` (adapter les vérifications propres aux particules), puis avec les captures `GoalCaptureTests` (`13_preparation_tir.png`, `14_ballon_en_vol.png`, `15_celebration_effet.png`, `16_celebration_ordi.png` dans `%TEMP%\RoundCaptures`).

La pose de célébration du gagnant reprend sa **Success Pose A** (B si A est vide) du `PoseSwitcher`, tenue pendant toute la célébration sans changer l’alternance A / B des QTE.

## Cinématiques

Une tenue peut avoir une **cinématique de but final** : une vidéo plein écran jouée quand cette tenue marque le but décisif (joueur ou ordi), à la place du ralenti, du flash, du gros « BUT ! » et des confettis. Les autres tenues gardent l’effet habituel. Deux tenues en ont une, avec **une variante par adversaire** :

- Ronaldo « Real Madrid 2017 » : le personnage adverse y joue le gardien.
- Messi « Real Madrid 2016 » : l’adversaire y joue le défenseur ; le gardien est une silhouette anonyme (voir plus bas).

**Source Blender.** `art/Cinematiques/CR7_ButFinal/` contient `build_scene.py` (toute la scène est construite par script), le `CR7_ButFinal.blend` généré, les aperçus `apercus/`, les vidéos `renders/` et un README (storyboard détaillé). Style 2,5D : les sprites sont des plans avec alpha tournés vers la caméra ; ballon, cage et filet (clé de forme « Impact »), terrain de nuit, projecteurs, néons cyan et magenta, décor City Night en panorama, traînées, ondes de choc, étincelles et texte 3D sont en 3D. EEVEE, 1920 × 1080, 30 i/s, 250 images (8,3 s), bloom par le compositeur (Glare).

Storyboard : plan large, CR7 pousse un peu le ballon à ≈ 28 m de la cage, court dessus, frappe de loin (impact à 2,3 s), le gardien plonge trop tard, lucarne à 3,3 s, filet, « BUT ! » doré, fondu au blanc.

Poses utilisées (fournies par le stagiaire) :

- Course de CR7 : `art/RonaldoMessi/Run/Ronaldo_Run1..8.png`, découpées de `Ronaldo_Run_Sheet.png` par `decouper_planche.py` (même dossier).
- Frappe de CR7 : `art/RonaldoMessi/RonaldoActions/Ronaldo_Buteur_Frappe.png`.
- Gardien : `<Perso>_Gardien_Attente.png` puis `<Perso>_Gardien_Plongeon.png` de chaque personnage (`art/RonaldoMessi/MessiActions/`, `RonaldoActions/`, `art/Neymar/Actions/`, `art/Benzema/Actions/`). Dessinées vers la droite, elles sont retournées pour que le gardien regarde CR7. Échelle : la pose d’attente mesure 0,78 × la taille réelle du joueur.

**Rendu** (Blender 5.3, depuis la racine du dépôt), une exécution par adversaire, `--keeper Messi|Neymar|Benzema|Ronaldo` :

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art/Cinematiques/CR7_ButFinal/build_scene.py -- --keeper Messi --preset draft --stills 22,45,69,96,112
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art/Cinematiques/CR7_ButFinal/build_scene.py -- --keeper Messi --preset final --video
```

Le brouillon (960 × 540, 16 échantillons) écrit des PNG et une planche `planche_draft_vs_<Gardien>.png` dans `apercus/` (avec `--video` : `renders/..._brouillon.mp4`) ; le rendu final (64 échantillons) écrit `renders/CR7_2017_ButFinal_vs_<Gardien>.mp4`.

**Export.** MP4 H.264, 1920 × 1080, 30 i/s, sans son, 9 Mb/s (≈ 9 Mo par variante). Les fichiers sont copiés de `renders/` vers `game/Assets/StreamingAssets/Cinematics/CR7_2017_ButFinal_vs_<Gardien>.mp4` : la version Web ne lit qu’une URL, pas un `VideoClip` importé. Le jeu les lit avec `VideoPlayer` en source URL (`Application.streamingAssetsPath`), dans une `RenderTexture` affichée par une `RawImage` plein écran (`VideoCinematicPlayer`, `FinalGoalCinematic`). Le module **Video** est activé dans `Packages/manifest.json`.

**Choix de la vidéo.** Sur la tenue du buteur (rubrique Personnages du `RoundBootstrap`) : **Final Goal Cinematics By Opponent** (identifiant du personnage adverse → fichier), prioritaire sur **Final Goal Cinematic** (cinématique commune, vide pour CR7 2017). Le choix (`FinalGoalCinematicChoice`, couche Application) prend la variante de l’adversaire, sinon la cinématique commune, sinon aucune : un adversaire sans variante garde l’effet habituel. Côté ordi, l’adversaire est le personnage du joueur.

**Comportement.** Chargement lancé dès la fin du round décisif ; si la vidéo n’est pas prête 3 s après, ou en cas d’erreur ou de fichier absent, l’effet habituel est joué. Pendant la vidéo : temps normal, musique baissée à 25 %, bruitages de frappe (2,3 s) et de but (3,3 s), Entrée, Espace ou clic pour passer. Ensuite, écran de fin (Rejouer, Menu). Rejouer et Menu libèrent lecteur, RenderTexture et canevas.

**Ajouter un adversaire** (nouveau personnage face à CR7 2017) :

1. Fournir ses poses `<Perso>_Gardien_Attente.png` et `<Perso>_Gardien_Plongeon.png` (fond transparent, regard à droite).
2. Dans `build_scene.py`, ajouter une ligne au dictionnaire `KEEPERS` (dossier des poses, taille réelle), puis faire le brouillon `--keeper <Perso>`, regarder la planche et lancer le rendu final.
3. Copier la vidéo dans `StreamingAssets/Cinematics/` et ajouter, sur la tenue Ronaldo « Real Madrid 2017 », une ligne **Opponent Id** (id du personnage) → **File** (`Cinematics/CR7_2017_ButFinal_vs_<Perso>.mp4`).
4. Ajouter l’id à la liste `Opponents` de `FinalGoalCinematicTests`, lancer les tests PlayMode, puis les captures `CinematicCaptureTests` sur un poste avec décodeur vidéo.

**Ajouter une cinématique à une autre tenue.** Partir de `art/Cinematiques/Messi_ButFinal/build_scene.py`. Il construit le stade, la cage, le ballon et les sprites avec le module partagé `art/Cinematiques/common/scene_commune.py`. Adapter la chorégraphie et les chemins de sortie, rendre, puis renseigner la cinématique commune ou les variantes par adversaire de la tenue. Renseigner aussi sur la tenue **Final Goal Kick Seconds** et **Final Goal Impact Seconds** : ce sont les instants (s) de la frappe et du filet dans la vidéo, pour les bruitages. Par défaut, ils valent 2,3 et 3,3, les valeurs de CR7.

### Cinématique « Messi 2016 — but final »

La séquence s’inspire de l’action de Messi en 2015 face à un défenseur. Source : `art/Cinematiques/Messi_ButFinal/`, avec `build_scene.py`, un README (minutage détaillé), `apercus/` et `renders/`. Une exécution par adversaire : `--opponent Ronaldo|Neymar|Benzema|Messi`.

Elle dure 11,8 s (354 images, 30 i/s). Déroulement :

1. Conduite de balle en travelling.
2. Feinte de corps.
3. Crochet à l’image 105, avec un ralenti à 0,4× pendant 0,8 s, une rotation et un zoom de la caméra.
4. Le défenseur bascule en arrière et reste au sol.
5. Messi accélère et fait un ballon piqué (image 198, 6,567 s). Le ballon passe au-dessus du gardien.
6. Filet (image 231, 7,667 s), éclair, « BUT ! » doré.
7. Fondu au noir, puis plan de célébration : Messi de face montre son maillot n°10 sous un projecteur.
8. Fondu au blanc.

Poses utilisées (sans micro) :

- Messi, `art/RonaldoMessi/MessiActions/` :
  - `Messi_Buteur_Sprint` et `Messi_Buteur_Dribble` (conduite) ;
  - `Messi_Defenseur_Blocage` (feinte) ;
  - `Messi_Defenseur_TacleDebout` (crochet) ;
  - `Messi_Buteur_Frappe` (piqué) ;
  - `Messi_Celebration_Maillot` (célébration).
- Défenseur : approche avec `Ronaldo_Run1..8` pour Ronaldo, `Buteur_Sprint` et `Buteur_Dribble` pour les autres. Ensuite `Defenseur_Blocage`, puis `Defenseur_TacleDebout` (il bascule en arrière autour des pieds) et `Defenseur_TacleGlisse` au sol. Le mapping est dans `OPPONENTS`.
- Gardien : `Gardien_Attente` et `Gardien_Plongeon` de l’adversaire, teintés en silhouette bleu nuit. `--gardien adversaire` garde les couleurs d’origine.

Export : `StreamingAssets/Cinematics/Messi_2016_ButFinal_vs_<Adv>.mp4`, H.264 1920 × 1080, 30 i/s, 5,2 Mb/s, environ 8 Mo, sans son.
Sur la tenue Messi « Real Madrid 2016 », la liste **Final Goal Cinematics By Opponent** donne ronaldo, neymar, benzema et messi. Les instants de bruitage sont 6,567 s et 7,667 s.

## Informations à conserver

| Asset | Story / usage | Source ou outil et paramètres | Fichier source | Export retenu | Vérification dans Unity |
|---|---|---|---|---|---|
| Ronaldo, Messi | Rappeurs joueur / ordi | PNG fournis par le stagiaire (fond transparent) | `art/RonaldoMessi/Ronaldo2017.png`, `Messi2016.png` | `Art/RonaldoMessi/*.png` : Sprite Single, 150 px/unité, pivot au bas des semelles ; `Ronaldo.prefab`, `Messi.prefab` (Flip X), tri 12, `MainMicro` inactif | Captures batch `VisualCaptureTests` : entiers, regards croisés, un seul micro chacun |
| Décor City de nuit | Fond plein écran sans personnages, cages dessinées | PNG 1920 × 1080 fourni par le stagiaire | `art/RonaldoMessi/CityNight_Decor_1920x1080.png` | `Decor.prefab` : 102 px/unité (18,8 × 10,6 unités), sol de jeu à 887 px depuis le haut, tri −10 ; `CageDessinee.prefab` (`Cible`, `Sol` dans les filets dessinés) | Ballon qui finit dans la cage dessinée, aucun bord visible pendant les zooms |
| Poses Ronaldo, Messi | 8 poses par rappeur, tirées au hasard sur « Parfait » | Planches fournies par le stagiaire, détourées (fond transparent) | `art/RonaldoMessi/Poses/Ronaldo_Pose1..8.png`, `Messi_Pose1..8.png` (1 et 4 : en l’air / jambe levée) | `Art/RonaldoMessi/Poses/*.png` : Sprite Single, pivot Bottom Center, 73 px/unité (Ronaldo, ≈ 5,8 unités debout) et 88 px/unité (Messi), calés sur la taille de tête de la pose de base ; `PoseSwitcher` des prefabs | Test PlayMode `PerfectPresses_ChangePose_ThenBasePoseForNextTurnAndGoal` ; captures batch : poses entières, regards croisés, un seul micro, tête de même taille |
| Benzema (Real Madrid 2022), Neymar (Santos 2011) | Personnages 3 et 4 : pose de base, 6 poses de « Parfait », réussite A / B | PNG produits par Codex (GPT), déjà détourés (fond transparent, liseré sombre, sans halo blanc), recadrés au ras des pieds ; une image par pose, pas de planche | `art/Benzema/Benzema_Idle.png`, `Benzema_Pose1..6.png` ; `art/Neymar/Neymar_Idle.png`, `Neymar_Pose1..6.png` (5 : sautée) | `Art/Benzema/`, `Art/Neymar/` (poses dans `Poses/`) : Sprite Single, pivot Bottom Center, Bilinear, sans compression ni mipmaps ; 88 px/unité pour Benzema (≈ 5,7 unités, même taille de tête que Ronaldo) et 92 px/unité pour Neymar (≈ 5,55 unités, crête comprise), même PPU pour la pose de base et les poses ; `Benzema.prefab`, `Neymar.prefab` : tri 12, sans Flip X, sens natif Right, `MainMicro` inactif (micro dessiné), `Pied` devant ; Pose5 Lift 0,3 ; portraits recadrés à 0,35 | Tests `MatchupOrientationTests` ; captures `NewCharactersCaptureTests` : entiers, regards croisés, un seul micro, tailles comparées à Ronaldo et Messi |
| Poses de réussite (QTE) | Réaction du rappeur après un QTE réussi, alternance A / B | Poses 1 et 5 des planches du stagiaire, provisoires en attendant les dessins d’après ses croquis | `art/RonaldoMessi/Poses/Ronaldo_Pose1.png`, `Ronaldo_Pose5.png`, `Messi_Pose1.png`, `Messi_Pose5.png` | Mêmes sprites que les poses de « Parfait » ; `PoseSwitcher` des prefabs : Success Pose A / B, durée 0,8 s, punch 1,15 | Test PlayMode `SuccessPoseTests` ; captures `5_reussite_A.png` et `6_reussite_B.png` |
| Morceaux Bitume, Dernier Round | Beats en boucle au choix avant le match | `art/Musique/generer_beats.ps1` (synthèse C#, 48 kHz, 24 temps, accent au temps 20) | `art/Musique/Bitume_90BPM.wav`, `DernierRound_125BPM.wav`, le script | `Audio/*.wav` : Decompress On Load, PCM, préchargé ; liste Morceaux du `RoundBootstrap` (90 et 125 BPM, offset 0) | Tests `SongTimingTests`, `SongSelectionTests` ; captures `11_choix_morceau.png`, `12_jeu_125bpm.png` |
| Ballon classique | Ballon blanc et noir | `art/RonaldoMessi/ballon_classique.ps1` (System.Drawing) | le script | `BallonClassique.png` 160 × 160, 206 px/unité, `BallonClassique.prefab` tri 20 | Captures batch |
| Cinématique but final CR7 2017 (v2) | But décisif de Ronaldo « Real Madrid 2017 », une vidéo par adversaire (gardien) | Blender 5.3, EEVEE, script `build_scene.py --keeper` (sprites en 2,5D) ; poses du stagiaire : course `Ronaldo_Run1..8`, `Ronaldo_Buteur_Frappe`, `<Perso>_Gardien_Attente` et `_Plongeon` | `art/Cinematiques/CR7_ButFinal/build_scene.py`, `renders/` | `StreamingAssets/Cinematics/CR7_2017_ButFinal_vs_Messi|Neymar|Benzema|Ronaldo.mp4` : H.264 1920 × 1080, 30 i/s, 8,3 s, sans son ; tenue Ronaldo, liste Final Goal Cinematics By Opponent | Tests EditMode `FinalGoalCinematicChoiceTests`, PlayMode `FinalGoalCinematicTests` ; captures `CinematicCaptureTests` |
| Cinématique but final Messi 2016 | But décisif de Messi « Real Madrid 2016 », une vidéo par adversaire (défenseur) ; gardien en silhouette anonyme | Blender 5.3, EEVEE, script `build_scene.py --opponent`, module partagé `art/Cinematiques/common/scene_commune.py` ; poses `MessiActions` sans micro, `Messi_Celebration_Maillot`, poses `Defenseur_*` et `Gardien_*` de chaque adversaire | `art/Cinematiques/Messi_ButFinal/build_scene.py`, `renders/` | `StreamingAssets/Cinematics/Messi_2016_ButFinal_vs_Ronaldo|Neymar|Benzema|Messi.mp4` : H.264 1920 × 1080, 30 i/s, 11,8 s, sans son ; tenue Messi, liste Final Goal Cinematics By Opponent, bruitages à 6,567 s et 7,667 s | PlayMode `FinalGoalCinematicTests` (Messi joueur et ordi contre chaque adversaire) |

Les modèles IA téléchargés, caches et clés API restent hors du dépôt. Les sources utiles, exports retenus et informations de production sont conservés avec le projet. Si une ressource externe est utilisée, conserver son origine et sa licence.

Aucun concept ni asset du jeu n’est produit pendant la préparation de l’environnement.
