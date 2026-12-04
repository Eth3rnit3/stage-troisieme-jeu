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

## Informations à conserver

| Asset | Story / usage | Source ou outil et paramètres | Fichier source | Export retenu | Vérification dans Unity |
|---|---|---|---|---|---|
| … | … | … | … | … | … |

Les modèles IA téléchargés, caches et clés API restent hors du dépôt. Les sources utiles, exports retenus et informations de production sont conservés avec le projet. Si une ressource externe est utilisée, conserver son origine et sa licence.

Aucun concept ni asset du jeu n’est produit pendant la préparation de l’environnement.
