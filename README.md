# Stage de troisième — prototype Unity

L’objectif de la semaine : concevoir et livrer un prototype jouable dont les personnages s’inspirent des élèves de ta classe. Vendredi, tu présentes le résultat, les choix réalisés et ce que les tests ont permis d’améliorer.

Le stage porte aussi sur le travail de développeur : transformer une idée en fonctionnalités, définir des priorités, diagnostiquer les problèmes et livrer une version testée.

## Démarrage lundi

- **8 h 30–8 h 45** : échange sur le métier, le déroulement du stage et la configuration à retenir.
- **Matinée** : préparer ton PC Windows, récupérer le dépôt, configurer Unity, Blender et leurs serveurs MCP. Connecter Claude Code pour le développement et Codex pour les assets. Vérifier l’environnement au point technique de 11 h 45.
- **Après-midi** : définir le concept, produire les premiers personnages, un décor et le croquis d’un écran. À partir de ces éléments, fixer l’objectif du sprint et rédiger les premières user stories.

Le concept, les visuels et les fonctionnalités restent à définir. Aucun jeu n’est préconstruit dans ce dépôt.

## Organisation du dépôt

La documentation est regroupée dans [`doc/`](doc/README.md). `config/` contient les exemples de configuration. Le README, les consignes `AGENTS.md` / `CLAUDE.md` et les fichiers de configuration restent à la racine pour servir de points d’entrée aux outils.

## Documents et suivi

| Support | Contenu |
|---|---|
| [Installation Windows](doc/INSTALLATION-WINDOWS.md) | Configuration du poste et vérifications de fonctionnement. |
| [Clean architecture](doc/ARCHITECTURE.md) | Responsabilités, dépendances autorisées et critères de qualité. |
| [Formation à l’oral](doc/FORMATION.md) | Échanges avec Codex sur Git, Unity, C# et l’architecture, en parallèle du développement. |
| [Outils](doc/OUTILS.md) | Rôle des outils, workflow Unity/Git et utilisation des assistants IA. |
| [Connexions MCP](doc/MCP.md) | Unity et Blender dans Claude Code, Blender dans Codex ; tests de connexion. |
| [Production des assets](doc/ASSETS.md) | Croquis, concepts, génération avec Codex et intégration dans Unity. |
| [Audio](doc/AUDIO.md) | Clé Gemini, modèles audio et essai local sur Radeon. |
| [Commandes et manette](doc/CONTROLES.md) | Clavier et DualSense PS5 par phase, mode Difficile à six actions, trajet bouton → jugement, tests manuels USB (Unity et Web). |
| [Agenda](doc/AGENDA.md) | Horaires, travail autonome et points techniques. |
| [Sprint](doc/SPRINT.md) | Objectif de la semaine et règles de validation. |
| [GitHub](doc/GITHUB.md) | Stories, bugs, commits et suivi du travail. |
| [Carnet de stage](doc/CARNET.md) | Décisions, difficultés, apprentissages et bilan. |

[Tableau du projet](https://github.com/users/Eth3rnit3/projects/2) · [Brief de conception](https://github.com/Eth3rnit3/stage-troisieme-jeu/issues/1) · [Agenda de référence](https://chatgpt.com/space/page_7352cd7a78a08191b9436eb08c1346f0)

## Répartition des outils

- **Claude Code** : sessions principales de développement, intégration et tests avec Unity MCP et Blender MCP.
- **Codex** : concepts et production des assets, dont la 3D via Blender MCP, à partir de tes croquis ; formation en questions-réponses à l’oral dans une conversation dédiée.
- **Audio** : clé Gemini fournie par David ; musique locale à évaluer sur la Radeon RX 7700 XT 12 Go.

## Lancement du projet

**Moteur retenu : Unity.** La version exacte et les outils associés seront confirmés lundi. Le dépôt contient actuellement les supports et la configuration ; le projet Unity sera créé dans `game/` en suivant le [cadre d’architecture](doc/ARCHITECTURE.md).

- **Jouer dans le navigateur** : https://walegain.github.io/project-foot-rap-battle/ (clavier ou DualSense en USB ; avec la manette, cliquer dans la page puis appuyer sur un bouton). La version publiée est dans `version.txt` du site. Publier une nouvelle version : build avec `Game.EditorTools.WebBuild.Build` vers `../stage-troisieme-jeu-web`, puis commit et push de la branche `gh-pages` de ce dossier sur `walegain/project-foot-rap-battle`. **Garder les fichiers `Build/` de la version précédente** à côté des nouveaux (le build les efface : les remettre avec `git checkout HEAD -- Build/<anciens fichiers>` avant le commit) : GitHub Pages et le navigateur gardent `index.html` en cache jusqu'à 10 min, et un ancien `index.html` qui demande un fichier supprimé reçoit la page 404 (« Unknown data format (id="<!DOCTYPE html>") »). On peut supprimer une version deux publications plus tard.
- Projet du jeu : `game/` (Unity 6000.6.12f1, rendu intégré, vue de côté en 2D).
- Scène de démarrage : `game/Assets/Game/Scenes/Round.unity`. Si elle manque, menu **Jeu > Créer la scène Round**.
- Lancement : ouvrir `game/` depuis Unity Hub, ouvrir la scène Round, cliquer sur Play. Match au premier à 2 buts, en tour par tour : dans chaque round tu rappes d’abord (flèches au rythme, Espace pendant le QTE), puis l’ordi rappe le même motif et on le voit jouer, rater ou réussir. Le meilleur score du round marque le but ; en cas d’égalité, le but va à l’ordi. La caméra cadre le rappeur dont c’est le tour. Niveau de l’ordi (Parfait 55 %, OK 30 %, raté 15 %, QTE 70 %) réglable dans l’Inspecteur de `Round` ; un joueur parfait gagne toujours.
- Menus au lancement : **JOUER** → mode (**Joueur vs Ordi** ; « 2 joueurs » grisé, bientôt) → ton personnage (grille de portraits, aperçu à gauche) → ta tenue → personnage de l’ordi (face-à-face, aperçu à droite ; le même personnage est autorisé) → sa tenue → map (City Night) → morceau (Bitume 90 BPM, Dernier Round 125 BPM) → écran « VS » (1,5 s, Entrée pour passer) → match. Personnages, tenues et maps se règlent dans l’Inspecteur : voir [Personnages, tenues et maps](doc/ASSETS.md#personnages-tenues-et-maps).
- Commandes des menus : flèches (ou croix directionnelle de la manette) pour choisir, **Entrée** / **Croix** pour valider, **Échap**, **Retour arrière** / **Rond** pour revenir à l’écran précédent ; souris : survol = aperçu, clic = choix, bouton **Retour** en haut à gauche. Touches 1 / 2 sur l’écran des morceaux.
- Difficulté, choisie après le morceau : **Normal** (4 flèches) ou **Difficile** (6 actions : les flèches, plus la Passe = **A** / **Croix** et le Dribble = **E** / **Rond**, même morceau et même tempo). Rejouer garde le morceau et la difficulté.
- Commandes en jeu : flèches ou croix directionnelle au rythme (et A / Croix, E / Rond en Difficile), **Espace** / **Croix** pendant le QTE. Fin de match : **Rejouer** (Entrée / Croix, même configuration, 0–0) ou **Menu** (Échap / Rond, retour à l’écran titre).
- Manette PS5 (DualSense) en USB : tableau complet, correspondance à modifier et procédure de test dans [doc/CONTROLES.md](doc/CONTROLES.md).
- Son : bouton haut-parleur en bas à droite (curseur 0–100 %, 80 % par défaut, clic sur l’icône du curseur pour couper) ; **M** ou **Create** (manette) : couper le son ou le rétablir. Le réglage est gardé d’un lancement à l’autre (PlayerPrefs `volume` et `muted`).
- Tests : **Window > General > Test Runner**, onglets EditMode (règles du round et du match) et PlayMode (matchs complets 2–0, 0–2, 2–1, tour de l’ordi et cadrage, bouton Rejouer, environ 8 min au total : chaque round dure environ 35 s).
- Démo sans clavier : sélectionner l’objet `Round`, champ **Auto Play** dans l’Inspecteur (`PerfectPlayer` = victoire, `MissEverything` = défaite ; n’agit que sur ton tour, l’ordi joue toujours seul). Les menus sont alors sautés : le match utilise **Default Setup** (Ronaldo contre Messi, City Night, Bitume).

## Validation du poste Windows

- Unity Editor 6000.6.12f1
- Blender 5.3.0
- MCP for Unity 10.3.0
- Projet d’essai local : `C:\Users\kenzo\code\unity-test-stage`
- Lancement : ouvrir `unity-test-stage` depuis Unity Hub, puis cliquer sur Play.
- Test C# : `TestStage.cs` affiche son message dans la Console Unity sans erreur.
- Claude Code : lecture et modification testées dans Unity et Blender.
- Codex : lecture et modification testées dans Blender.