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
| Visuals > Player Prefab / Cpu Prefab | Footballeur vu de côté, **pivot aux pieds**, regard vers la droite (sinon cocher Flip X sur son SpriteRenderer), environ 5,9 unités de haut (Ronaldo ; Messi accroupi ≈ 4,4). L’ordinateur est retourné automatiquement. Enfants optionnels nommés `MainMicro` (main qui tient le micro ; **inactif** si le micro est déjà dessiné) et `Pied` (pied qui frappe). |
| Visuals > Mic Prefab | Micro, pivot au niveau de la prise en main ; placé dans `MainMicro`. |
| Visuals > Ball Prefab | Ballon, pivot au centre, environ 0,7 unité de diamètre. |
| Visuals > Goal Prefab | But vu de côté, pivot au sol sur la ligne de but, filet vers la gauche (x négatif), environ 2,2 unités de haut. Enfant optionnel `Cible` : point visé par le tir ; enfant optionnel `Sol` : sol du filet où le ballon retombe. Sans rendu si les cages sont dessinées dans le décor (`CageDessinee.prefab`). |
| Visuals > Pitch Prefab | Terrain et décor ; la ligne des pieds est à y = 0 dans le prefab. Le décor plein écran couvre le cadrage large 16:9 avec une petite marge (secousse de caméra). |
| Visuals > Ui Font, couleurs | Police de l’interface et couleurs des maillots provisoires. |
| Beat Clip + Bpm + Beat Offset Seconds | Beat en boucle. Indiquer son tempo et l’instant du premier temps dans le fichier. |
| Sounds | Bruitages : Parfait, OK, Raté, QTE réussi, frappe, but. |

Les animations de fin (dribble, crochet, tir, but) déplacent uniquement les objets : un sprite fixe ou un personnage animé fonctionne sans changer le code.

### Poses des rappeurs

À chaque « Parfait », le rappeur dont c’est le tour prend une de ses poses au hasard (jamais deux fois la même d’affilée) ; il revient à sa pose de base au début de chaque tour et avant le crochet, le tir et le but. Les poses sont réglées sur le composant `PoseSwitcher` de `Ronaldo.prefab` et `Messi.prefab` (même GameObject que le SpriteRenderer) :

- **Base Pose** : sprite hors « Parfait » (vide = sprite du SpriteRenderer) ;
- **Poses** : liste de sprites, une case par pose ; **Lift** décale la pose vers le haut, en unités (0,3 pour le saut `Ronaldo_Pose1`, 0 ailleurs : pieds au sol).

Pour ajouter ou remplacer une pose : déposer le PNG détouré dans `Assets/Game/Art/RonaldoMessi/Poses/` (copie source dans `art/RonaldoMessi/Poses/`), même sens du regard que la pose de base du personnage (Ronaldo vers la droite, Messi vers la gauche : le Flip X du prefab s’applique à toutes ses poses), sans micro supplémentaire. Import : Sprite Single, pivot **Bottom Center** (le PNG doit être recadré au ras des pieds), filtre Bilinear, sans compression ni mipmaps, et le PPU de la planche (73 pour Ronaldo, 88 pour Messi) : la tête doit avoir la même taille à l’écran que sur la pose de base. Puis glisser le sprite dans une case de **Poses**. Un prefab sans `PoseSwitcher` (formes provisoires) garde simplement sa pose.

### Poses de réussite (QTE)

Quand un rappeur réussit son QTE (Espace pendant la jauge), il prend une pose de réussite avec un petit grossissement, puis revient seul à sa pose de base. Les QTE réussis alternent strictement entre la pose A et la pose B : deux QTE réussis à la suite n’ont jamais la même pose. Un QTE raté ne déclenche rien, et la réaction ne change ni les points ni le résultat. Le tour suivant, la séquence du but et **Rejouer** remettent toujours la pose de base.

Fichiers utilisés en attendant les poses dessinées d’après les croquis du stagiaire :

| Prefab | Success Pose A | Success Pose B |
|---|---|---|
| `Ronaldo.prefab` | `Ronaldo_Pose1.png` (saut, poing serré), Lift 0,3 | `Ronaldo_Pose5.png` (poing levé), Lift 0 |
| `Messi.prefab` | `Messi_Pose1.png` (saut, poing serré), Lift 0 | `Messi_Pose5.png` (poing levé), Lift 0 |

- Sources : `art/RonaldoMessi/Poses/` ; exports importés : `game/Assets/Game/Art/RonaldoMessi/Poses/`.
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

## Informations à conserver

| Asset | Story / usage | Source ou outil et paramètres | Fichier source | Export retenu | Vérification dans Unity |
|---|---|---|---|---|---|
| Ronaldo, Messi | Rappeurs joueur / ordi | PNG fournis par le stagiaire (fond transparent) | `art/RonaldoMessi/Ronaldo2017.png`, `Messi2016.png` | `Art/RonaldoMessi/*.png` : Sprite Single, 150 px/unité, pivot au bas des semelles ; `Ronaldo.prefab`, `Messi.prefab` (Flip X), tri 12, `MainMicro` inactif | Captures batch `VisualCaptureTests` : entiers, regards croisés, un seul micro chacun |
| Décor City de nuit | Fond plein écran sans personnages, cages dessinées | PNG 1920 × 1080 fourni par le stagiaire | `art/RonaldoMessi/CityNight_Decor_1920x1080.png` | `Decor.prefab` : 102 px/unité (18,8 × 10,6 unités), sol de jeu à 887 px depuis le haut, tri −10 ; `CageDessinee.prefab` (`Cible`, `Sol` dans les filets dessinés) | Ballon qui finit dans la cage dessinée, aucun bord visible pendant les zooms |
| Poses Ronaldo, Messi | 8 poses par rappeur, tirées au hasard sur « Parfait » | Planches fournies par le stagiaire, détourées (fond transparent) | `art/RonaldoMessi/Poses/Ronaldo_Pose1..8.png`, `Messi_Pose1..8.png` (1 et 4 : en l’air / jambe levée) | `Art/RonaldoMessi/Poses/*.png` : Sprite Single, pivot Bottom Center, 73 px/unité (Ronaldo, ≈ 5,8 unités debout) et 88 px/unité (Messi), calés sur la taille de tête de la pose de base ; `PoseSwitcher` des prefabs | Test PlayMode `PerfectPresses_ChangePose_ThenBasePoseForNextTurnAndGoal` ; captures batch : poses entières, regards croisés, un seul micro, tête de même taille |
| Poses de réussite (QTE) | Réaction du rappeur après un QTE réussi, alternance A / B | Poses 1 et 5 des planches du stagiaire, provisoires en attendant les dessins d’après ses croquis | `art/RonaldoMessi/Poses/Ronaldo_Pose1.png`, `Ronaldo_Pose5.png`, `Messi_Pose1.png`, `Messi_Pose5.png` | Mêmes sprites que les poses de « Parfait » ; `PoseSwitcher` des prefabs : Success Pose A / B, durée 0,8 s, punch 1,15 | Test PlayMode `SuccessPoseTests` ; captures `5_reussite_A.png` et `6_reussite_B.png` |
| Ballon classique | Ballon blanc et noir | `art/RonaldoMessi/ballon_classique.ps1` (System.Drawing) | le script | `BallonClassique.png` 160 × 160, 206 px/unité, `BallonClassique.prefab` tri 20 | Captures batch |

Les modèles IA téléchargés, caches et clés API restent hors du dépôt. Les sources utiles, exports retenus et informations de production sont conservés avec le projet. Si une ressource externe est utilisée, conserver son origine et sa licence.

Aucun concept ni asset du jeu n’est produit pendant la préparation de l’environnement.
