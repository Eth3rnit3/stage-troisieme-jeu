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
| Visuals > Player Prefab / Cpu Prefab | Footballeur vu de côté, **pivot aux pieds**, regard vers la droite, environ 2,2 unités de haut. L’ordinateur est retourné automatiquement. Enfants optionnels nommés `MainMicro` (main qui tient le micro) et `Pied` (pied qui frappe). |
| Visuals > Mic Prefab | Micro, pivot au niveau de la prise en main ; placé dans `MainMicro`. |
| Visuals > Ball Prefab | Ballon, pivot au centre, environ 0,36 unité de diamètre. |
| Visuals > Goal Prefab | But vu de côté, pivot au sol sur la ligne de but, filet vers la gauche (x négatif), environ 2,2 unités de haut. Enfant optionnel `Cible` : point visé par le tir. |
| Visuals > Pitch Prefab | Terrain et décor ; la ligne des pieds est à y = 0 dans le prefab. |
| Visuals > Ui Font, couleurs | Police de l’interface et couleurs des maillots provisoires. |
| Beat Clip + Bpm + Beat Offset Seconds | Beat en boucle. Indiquer son tempo et l’instant du premier temps dans le fichier. |
| Sounds | Bruitages : Parfait, OK, Raté, QTE réussi, frappe, but. |

Les animations de fin (dribble, crochet, tir, but) déplacent uniquement les objets : un sprite fixe ou un personnage animé fonctionne sans changer le code.

## Informations à conserver

| Asset | Story / usage | Source ou outil et paramètres | Fichier source | Export retenu | Vérification dans Unity |
|---|---|---|---|---|---|
| … | … | … | … | … | … |

Les modèles IA téléchargés, caches et clés API restent hors du dépôt. Les sources utiles, exports retenus et informations de production sont conservés avec le projet. Si une ressource externe est utilisée, conserver son origine et sa licence.

Aucun concept ni asset du jeu n’est produit pendant la préparation de l’environnement.
