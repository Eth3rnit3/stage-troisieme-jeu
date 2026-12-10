# Carnet de stage

Ce carnet conserve les apprentissages, les décisions et les difficultés de la semaine. Mise à jour en fin de journée, de **16 h 45 à 17 h**, puis pendant le bilan du vendredi. Les détails de développement restent dans les tickets GitHub ; un lien suffit pour y faire référence.

## Journal quotidien

| Jour | Réalisations et apprentissages | Difficultés et pistes explorées | Prochaine étape |
|---|---|---|---|
| Lundi | J’ai défini le concept de mon jeu : une battle de rap entre deux footballeurs. J’ai testé le match au premier à deux buts dans Unity et choisi le décor de nuit et le style BD des personnages. J’ai découvert comment des images sur fond transparent peuvent être intégrées comme personnages dans Unity. | Le tableau GitHub affichait une erreur 404. Après avoir signalé le problème, j’ai pu y accéder. | Faire tester un match complet et noter les retours. Rendre le jeu plus beau. |
| Mardi | <!-- rédigé avec l’aide de Claude --> Maintenant, chacun rappe à son tour : moi d’abord, puis l’ordi sur le même motif, et la caméra suit celui qui rappe. Ronaldo et Messi changent de pose quand je fais un « Parfait », ils célèbrent quand je réussis le QTE, et le but final passe au ralenti. On peut aussi choisir entre deux morceaux, et le tir part en courbe avec une gerbe de particules. Ce que j’ai compris : le code est rangé en couches. Les règles (qui gagne le point, quand il y a but) sont d’un côté, l’affichage (poses, particules, caméra) de l’autre. Comme ça, un effet visuel ne peut pas ajouter un but par erreur, et on peut tester les règles sans lancer le jeu. | Le bandeau « À toi ! » cachait les flèches ; on l’a déplacé et un test vérifie qu’il ne les recouvre plus. | Mettre le jeu en ligne pour y jouer sans Unity. |
| Mercredi | <!-- rédigé avec l’aide de Claude --> Le jeu est en ligne : on peut y jouer dans un navigateur, sans installer Unity. J’ai aussi ajouté des menus comme dans un jeu de combat (choix du personnage, de la tenue, du terrain et du morceau, puis l’écran « VS »), deux nouveaux joueurs (Benzema et Neymar), un bouton pour régler le son, et une vidéo 3D faite avec Blender pour le but final de CR7. Ce que j’ai compris : Unity ne met pas mon code tel quel sur Internet. Il fabrique une page web, un petit programme qui charge le jeu, le jeu lui-même (WebAssembly) et un gros fichier avec les images et les sons. GitHub Pages ne fait que donner ces fichiers au navigateur, qui fait tourner le jeu. | GitHub Pages ne marchait pas sur le dépôt du stage (dépôt privé, pas les bons droits), alors le site est sur mon dépôt perso. J’ai dû enlever la compression des fichiers, sinon GitHub Pages ne les envoyait pas correctement. | Jouer avec une manette PS5, puis un mode difficile. |
| Jeudi | <!-- rédigé avec l’aide de Claude --> Le matin, j’ai eu la vidéo du but final de Messi : il dribble le défenseur au ralenti, lobe le gardien, fondu noir, puis il célèbre. Ensuite, j’ai rendu le jeu jouable avec ma DualSense branchée en USB, dans Unity et sur le site, et le clavier marche toujours. J’ai choisi les boutons : la croix directionnelle pour les 4 flèches, Croix pour le QTE et pour valider, Rond pour revenir, Options pour passer la vidéo, Create pour couper le son. J’ai testé moi-même : tout marche. Dans l’Input Debugger de Unity, j’ai vu ma manette et ses boutons réagir en direct. Ce que j’ai compris : le jeu ne s’occupe pas de savoir si j’appuie sur une touche ou sur un bouton. Un seul fichier (`GameControls.cs`) transforme chaque bouton en action (« gauche », « QTE »…), et c’est la même règle qui juge mon appui. Seul le moment où j’enfonce le bouton compte : si je le garde appuyé, ça ne valide pas plusieurs notes. Sur le Web, le navigateur ne « voit » la manette qu’après que j’appuie sur un bouton. | Sur le site, le jeu a d’abord planté au chargement. Mon navigateur avait gardé des morceaux de l’ancienne version et les a mélangés avec la nouvelle. Maintenant, chaque version a des noms de fichiers différents ; j’ai rechargé la page et tout marchait. | L’après-midi : le mode difficile à six boutons (les 4 flèches + Croix + Rond), avec le choix Normal / Difficile avant le match. Montrer la manette à David pour qu’il valide. |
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
