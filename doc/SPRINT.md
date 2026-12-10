# Sprint — du concept au prototype jouable

Tu assures la conception et le développement du jeu. David intervient comme commanditaire et tuteur technique : vous définissez les priorités ensemble et validez les fonctionnalités à partir de démonstrations.

Le périmètre se décide **lundi après les croquis**. La revue a lieu vendredi à 9 h 30.

## Objectif du sprint

- Expérience proposée au joueur : Jouer une battle de rap entre deux joueurs de foot sur un terrain de foot. Le joueur appuie sur les touches en rythme et le gagnant de chaque round marque un but.
- Périmètre jouable pour la démo : Un match solo au clavier contre l’ordinateur, au premier à deux buts, avec les deux personnages et le décor de nuit.
- Critères de réussite de la démo : Jouer un match complet. Vérifier que le score augmente après chaque but, que l’écran final affiche le bon résultat et que le bouton Rejouer relance le match à 0–0.
- Première story prévue pour mardi : Rendre le jeu plus beau.

## Avancement au jeudi 10 décembre (midi)

<!-- brouillon à relire par Kenzo ; les statuts officiels restent ceux du tableau GitHub -->

| Objectif ou story | Avancement | Statut proposé |
|---|---|---|
| Match solo au clavier contre l’ordi, au premier à 2 buts, deux personnages, décor de nuit | Fait lundi, puis enrichi : tour par tour, Ronaldo, Messi, Benzema et Neymar, choix des tenues et de la map. | Critères de la démo à revérifier avec David |
| Score après chaque but, écran final et Rejouer à 0–0 | Fait et couvert par les tests PlayMode (2–0, 0–2, 2–1, Rejouer, Menu). | À valider |
| Rendre le jeu plus beau : poses, pose de réussite après le QTE (#2), tir et effet de but (#6), but final au ralenti | Fait (commits 64738e5 et 5b4571e) ; cinématiques 3D du but final de CR7 (mercredi) et de Messi (jeudi). | À valider |
| Choix du morceau avant le match | Fait (commit 5b4571e : Bitume 90 BPM, Dernier Round 125 BPM). | À valider |
| Publier le jeu sur le Web (#7) | Fait mercredi : site GitHub Pages sur `walegain/project-foot-rap-battle` ; mis à jour jeudi. | À valider |
| Menus façon jeu de combat, bouton de volume | Faits mercredi. | À valider |
| Jouer à la DualSense PS5 en USB (jeudi matin) | Fait : Unity et Web testés par Kenzo avec la vraie manette ; 4 tests automatiques ; [CONTROLES.md](CONTROLES.md). | **À valider** (acceptation par David et Kenzo) |
| Mode difficile à six actions | Pas commencé (prévu jeudi après-midi). | À faire |
| Huit actions, Bluetooth, vibrations | Hors périmètre pour l’instant. | Si temps |

Aucune story n’est marquée « Accepté » ici : l’acceptation se fait avec David.

## Backlog et validation

[Tableau « Stage — prototype Unity »](https://github.com/users/Eth3rnit3/projects/2)

Les stories, priorités et résultats des tests sont suivis sur GitHub. Ce document conserve l’objectif et les règles du sprint, sans recopier le backlog.

| Statut | Condition |
|---|---|
| À faire | Le besoin, les critères d’acceptation et le test sont définis. |
| En cours | La story est en développement. Une seule story en cours à la fois. |
| À valider | Les tests de développement passent ; la fonctionnalité est prête pour une démonstration. |
| Accepté | Les critères ont été vérifiés ensemble. Le ticket peut être fermé. |

Une user story exprime un résultat utile au joueur : **« En tant que…, je veux…, pour… »**. Les étapes techniques figurent dans une checklist du ticket. Les critères décrivent des comportements observables ; ils sont convenus avant le développement.

À partir des croquis, rédigez trois à cinq stories assez ciblées pour être développées et testées séparément. Si une story est trop large, réduisez son périmètre. Priorités : **indispensable**, **utile ensuite**, **si temps**. L’objectif de mardi est une première expérience jouable ; mercredi est consacré aux ajouts prioritaires.

## Répartition des sessions

Claude Code conduit le développement, l’intégration et les tests via Unity MCP et Blender MCP. Codex produit les concepts et les assets à partir des croquis ; Blender MCP permet la production 3D. La génération audio suit [AUDIO.md](AUDIO.md). Les assistants interviennent successivement pour modifier les mêmes fichiers. Une [conversation de formation à l’oral avec Codex](FORMATION.md), sans écriture sur le projet, peut rester ouverte en parallèle du développement Claude.

## Cadre technique

Le développement suit [ARCHITECTURE.md](ARCHITECTURE.md). Les critères communs de livraison couvrent le respect des responsabilités, les dépendances autorisées, les tests des règles modifiées et la vérification dans Unity. Ils complètent les critères fonctionnels des stories.

## Cycle de travail

1. Au point de **8 h 30–8 h 45**, sélectionner la priorité et clarifier les éventuelles dépendances.
2. Passer la story en « En cours », développer et tester par étapes.
3. Consigner les essais et les résultats dans le ticket. En cas de blocage, ajouter l’étiquette « bloqué » et préparer les éléments de diagnostic pour le point technique.
4. Passer en « À valider » après les tests, puis démontrer le comportement obtenu.
5. Après validation, passer en « Accepté » et fermer le ticket. Si un critère n’est pas satisfait, préciser l’écart et reprendre le développement.

Un blocage ne change pas automatiquement la priorité : la story reste en cours jusqu’à une décision de réorientation. En attendant le point technique, tu peux préparer un test, travailler un visuel ou avancer sur une activité indépendante convenue.

[Gestion des tickets et de Git](GITHUB.md) · [Agenda](AGENDA.md)

## Revue de sprint

- Stories acceptées et éléments livrés : …
- Écarts entre l’objectif et le résultat : …
- Retours du test et décisions associées : …
- Fonctionnalités reportées : …

La revue porte sur le produit livré ; la rétrospective analyse la méthode de travail. Elle est consignée dans le [carnet](CARNET.md).
