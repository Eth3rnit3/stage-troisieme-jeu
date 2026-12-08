Intègre Ronaldo 2017 et Messi 2016 dans la scène Unity du match existant.

Les deux PNG sont prêts dans `art/RonaldoMessi/`. Affecte Ronaldo au joueur et Messi à l’ordinateur. Crée deux prefabs dédiés et branche-les sur les champs `playerPrefab` et `cpuPrefab` du composant `RoundBootstrap` dans `game/Assets/Game/Scenes/Round.unity`. Conserve les anciens prefabs et les règles du match.

- Importe chaque PNG en `Sprite (2D and UI)`, mode `Single`, avec transparence, pivot `Bottom Center` et **400 pixels par unité** pour commencer. Ça donne environ 2,2 unités pour Ronaldo et 1,64 pour Messi dans sa posture accroupie. Aligne les semelles au sol et reprends l’ordre de tri des joueurs actuels.
- Le PNG de Ronaldo regarde à droite, celui de Messi à gauche. `ActorRig` inverse déjà le visuel de l’ordinateur. Active donc `Flip X` sur le `SpriteRenderer` du prefab Messi pour qu’il regarde à gauche une fois en jeu. Vérifie le sens du regard des deux joueurs en mode Play.
- Les deux micros sont déjà dessinés. Ajoute un enfant inactif nommé `MainMicro` à chaque prefab pour que le micro que `ActorRig` y attache reste masqué. Garde un repère `Pied` près du crampon orienté vers le ballon, en suivant les coordonnées locales du rig avant retournement.
- Pour cette passe, utilise les poses fixes et garde les mouvements de la séquence existante. En Play Mode, vérifie le cadrage pendant le rap, le dribble, le tir et le but des deux côtés. Vérifie l’absence de double micro et le retour à l’écran de départ du match via **Rejouer**.
