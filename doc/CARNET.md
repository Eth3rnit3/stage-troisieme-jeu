# Carnet de stage

Ce carnet conserve les apprentissages, les décisions et les difficultés de la semaine. Mise à jour en fin de journée, de **16 h 45 à 17 h**, puis pendant le bilan du vendredi. Les détails de développement restent dans les tickets GitHub ; un lien suffit pour y faire référence.

## Journal quotidien

| Jour | Réalisations et apprentissages | Difficultés et pistes explorées | Prochaine étape |
|---|---|---|---|
| Lundi | J’ai défini le concept de mon jeu : une battle de rap entre deux footballeurs. J’ai testé le match au premier à deux buts dans Unity et choisi le décor de nuit et le style BD des personnages. J’ai découvert comment des images sur fond transparent peuvent être intégrées comme personnages dans Unity. | Le tableau GitHub affichait une erreur 404. Après avoir signalé le problème, j’ai pu y accéder. | Faire tester un match complet et noter les retours. Rendre le jeu plus beau. |
| Mardi | <!-- brouillon à relire par Kenzo --> Le match se joue en tour par tour : je rappe, puis l’ordi rejoue le même motif, et la caméra suit celui qui rappe. Ronaldo et Messi ont 8 poses qui changent sur chaque « Parfait », une pose de réussite après un QTE réussi et un but final au ralenti (story #2). J’ai ajouté le choix entre deux morceaux (Bitume 90 BPM, Dernier Round 125 BPM) et un tir animé avec une gerbe de particules aux couleurs du buteur (story #6). Notion apprise : la clean architecture. La règle (qui gagne le point, quand un but compte) est dans Domain et Application, en C# pur ; l’affichage (poses, particules, caméra) est dans Presentation. Un effet visuel ne peut donc pas compter un but en trop. | Garder le bandeau « À toi ! » loin des flèches pour qu’il ne cache pas les notes (corrigé, avec un test). Ajouter les morceaux et l’effet de but dans le même commit, car ils touchaient les mêmes fichiers. | Publier le jeu sur le Web pour qu’on puisse y jouer sans Unity. |
| Mercredi | <!-- brouillon à relire par Kenzo --> J’ai fait un build Unity Web et je l’ai publié avec GitHub Pages : on peut jouer dans un navigateur, sans installer Unity (story #7). J’ai ajouté des menus façon jeu de combat (titre, mode, personnage, tenue, map, morceau, écran « VS »), Benzema 2022 et Neymar 2011, un bouton de volume (M pour couper, réglage gardé) et une cinématique 3D du but final de CR7, faite avec Blender et rendue en vidéo, une version par gardien adverse. Notions apprises : un build Web, c’est une page `index.html`, un chargeur JavaScript, un fichier WebAssembly (le code du jeu) et un fichier de données ; GitHub Pages ne fait que servir ces fichiers. Une vidéo rendue dans Blender se lit dans Unity comme un film. | GitHub Pages n’était pas utilisable sur le dépôt du stage (dépôt privé, pas les droits d’administration). Le site est donc publié sur mon dépôt perso `walegain/project-foot-rap-battle`. J’ai aussi désactivé la compression du build pour que GitHub Pages serve les fichiers sans réglage spécial du serveur. | Jouer à la manette PS5, puis un mode difficile à six actions. |
| Jeudi | <!-- brouillon à relire par Kenzo --> Matin : cinématique du but final de Messi 2016 (crochet au ralenti, ballon piqué, fondu au noir, célébration), une version par adversaire. Story DualSense : on peut jouer à la manette PS5 en USB, dans Unity et sur le site, et le clavier marche toujours. J’ai choisi les boutons : croix directionnelle = les 4 flèches, Croix = QTE / valider / Rejouer, Rond = retour / Menu, Options = passer la cinématique, Create = couper le son. Je l’ai testé moi-même dans Unity et sur le Web : tout marche. Dans l’Input Debugger, j’ai vu la manette (DualSenseGamepadHID, environ 240 messages par seconde). Notions apprises : un bouton physique devient une « action logique » (Gauche, QTE…) dans un seul fichier, `GameControls.cs`, puis la même règle juge l’appui, que ce soit au clavier ou à la manette. Seul le moment où on enfonce le bouton compte, donc garder le bouton appuyé ne valide pas plusieurs notes. Dans un navigateur, la manette n’apparaît qu’après un premier appui sur un bouton. | Sur le site, le premier essai a planté au chargement (« Maximum call stack size exceeded »). Cause probable : mon navigateur avait gardé en cache des fichiers de l’ancienne version et les a mélangés avec la nouvelle. Correctif : chaque build a maintenant des noms de fichiers uniques ; après un rechargement, tout marche. | Après-midi : mode difficile à six actions (4 directions + Croix + Rond), choix Normal / Difficile avant le match. Faire valider la story DualSense par David. |
| Vendredi | … | … | … |

## Points techniques à préparer

Pour chaque problème, conserve le contexte nécessaire au diagnostic : résultat attendu, résultat observé, message d’erreur exact et tentatives déjà effectuées. Traite en priorité ce qui bloque le développement.

| Sujet ou ticket | Résultat attendu | Résultat observé | Hypothèses et essais | Point prévu | Décision ou suite |
|---|---|---|---|---|---|
| Publication Web (#7), mercredi | Site GitHub Pages du dépôt du stage | Pages pas utilisable sur le dépôt privé du stage, faute de droits d’administration | Publier ailleurs | Point de 13 h 30 | Site publié sur `walegain/project-foot-rap-battle` (branche `gh-pages`) |
| DualSense sur le Web, jeudi 10/12 | Le jeu se charge et la manette marche | « RangeError: Maximum call stack size exceeded » au chargement (version 9206412) | Pas reproduit sur un autre navigateur, avec ou sans manette simulée → mélange de versions dans le cache du navigateur | — | Fichiers du build nommés par empreinte (`webGLNameFilesAsHashes`, commit c1db7ce) ; après rechargement, tout marche |

## Tests et retours utilisateurs

| Date et testeur | Scénario testé | Résultat attendu | Observation | Correction ou décision et résultat du nouveau test |
|---|---|---|---|---|
| 10/12, Kenzo | DualSense en USB dans Unity : menus, 4 directions, mauvaise direction, appui maintenu, QTE, débranchement, match complet, Rejouer | Tout fonctionne à la manette, clavier conservé | Tout fonctionne | Résultats détaillés dans [CONTROLES.md](CONTROLES.md) |
| 10/12, Kenzo | Mêmes scénarios sur le site publié (Brave, Windows 11) | Pareil que dans Unity | 1er essai : plantage au chargement ; 2e essai après correctif : tout fonctionne | Noms de fichiers par empreinte (c1db7ce), rechargement de la page |

## Rétrospective du vendredi

- Méthodes efficaces à conserver : …
- Difficultés d’organisation et ajustements possibles : …
- Exemple d’amélioration issue d’un test ou d’un retour : …

## Bilan personnel

- Réalités du métier découvertes pendant la semaine : …
- Compétences techniques et méthodes acquises : …
- Réalisation la plus satisfaisante et raisons : …
- Sujets à approfondir : …
- Emplacement de la version finale et procédure de lancement : …
