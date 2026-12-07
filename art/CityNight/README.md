# City de nuit

La scène `Round.unity` utilise six prefabs dans `game/Assets/Game/Art/CityNight/`. Les éléments sont des sprites orthographiques rendus depuis des modèles originaux dans Blender 5.3. Les footballeurs sont fictifs et le prototype retourne automatiquement celui de l’ordinateur.

| Prefab | Source Blender | Repère utilisé dans Unity |
|---|---|---|
| Terrain | Collection Terrain, 1920 × 960 | Origine au niveau des pieds, tri −10 |
| Joueur et Ordi | Collections Joueur et Ordi, 280 × 460 chacune | Origine aux pieds, enfants `MainMicro` et `Pied` |
| Micro | Collection Micro, 144 × 120 | Origine à la prise en main |
| Ballon | Collection Ballon, 160 × 160 | Origine au centre, diamètre visible de 0,36 unité |
| But | Collection But, 240 × 420 | Origine au sol, sur la ligne de but, filet vers la gauche |

`CityNight.blend` contient les collections sources. Les éléments sont centrés sur leurs propres repères, donc isole une collection pour la modifier. `build_city_night.py` reproduit les sources et les exports à partir des paramètres de construction d’origine. Pour retoucher une version à la main, travaille dans le fichier Blender et exporte uniquement la collection retouchée au même cadrage.

Dans Unity, ouvrir `Assets/Game/Scenes/Round.unity` et lancer Play. Contrôler que les deux receveurs de but et les deux joueurs restent dans le cadre pendant le dribble, et que les flèches restent lisibles. Dans l’Inspecteur de `Round`, les réglages `PerfectPlayer` et `MissEverything` permettent de voir les deux animations.
