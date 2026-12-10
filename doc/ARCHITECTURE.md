# Clean architecture du prototype Unity

Le cadre retenu sépare les règles du jeu, leur orchestration et les détails Unity. Le but est de pouvoir faire évoluer une fonctionnalité et tester ses règles sans dépendre d’une scène complète.

La règle centrale de la clean architecture est la **direction des dépendances** : les détails techniques dépendent du cœur, et le cœur reste indépendant de ces détails. [Principe de référence de Robert C. Martin](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html).

Ce document fixe les conventions du projet. Les fonctionnalités et les classes seront définies après les croquis et les premières stories ; aucun gameplay n’est implémenté ici.

## Responsabilités et dépendances

| Couche | Contenu | Dépendances autorisées |
|---|---|---|
| **Domain** | État, valeurs et règles du jeu, en C# pur. | Bibliothèque standard ; aucune autre couche du projet. |
| **Application** | Cas d’usage qui orchestrent les règles ; interfaces nécessaires à leurs échanges avec l’extérieur. | Domain. |
| **Presentation** | Entrées joueur, UI, animation et composants Unity qui affichent les résultats ou déclenchent un cas d’usage. | Application et, si nécessaire, les données Domain exposées. |
| **Infrastructure** | Adaptateurs techniques réellement nécessaires : stockage, audio, horloge ou autres services Unity. | Contrats Application et types Domain. |
| **Bootstrap** | Création des objets et câblage explicite des dépendances au démarrage. | Les autres couches ; aucune ne dépend de Bootstrap. |

**Domain et Application ne référencent ni `UnityEngine` ni `UnityEditor`.** Aucun `MonoBehaviour`, `GameObject`, `Transform`, `ScriptableObject` ou accès direct à une scène dans ces couches. Les données qui franchissent la frontière restent des types C# simples.

Presentation et Infrastructure peuvent utiliser Unity, mais ne s’appellent pas directement : elles passent par les contrats et résultats d’Application. Bootstrap relie les implémentations aux contrats. Une interface est introduite pour une dépendance externe utile, pas automatiquement pour chaque classe.

## Organisation prévue du dépôt

Les chemins suivants constituent la cible pour la création du projet, pas des dossiers déjà créés :

```text
README.md                  Point d’entrée
AGENTS.md / CLAUDE.md       Consignes chargées par les assistants
doc/                       Documentation et supports du stage
config/                    Exemples de configuration
art/                       Sources Blender et autres sources de production
game/                      Projet Unity, à créer lundi
  Assets/Game/
    Domain/
    Application/
    Unity/
      Presentation/
      Infrastructure/
      Bootstrap/
    Tests/
    Scenes/
    Prefabs/
    Art/
    Audio/
  Packages/
  ProjectSettings/
```

Les sources de production restent dans `art/` ; les exports utilisés par le jeu rejoignent les dossiers appropriés de `game/Assets/Game/`. Les bibliothèques et modèles de génération restent hors du dépôt. Les scènes, prefabs et ressources Unity sont versionnés avec leurs fichiers `.meta`.

## Rendre les frontières vérifiables

À la création du projet Unity, configurer trois assemblies avec des fichiers `.asmdef` :

| Assembly | Dossier | Références du projet | Références moteur |
|---|---|---|---|
| `Game.Domain` | `Domain/` | Aucune | Désactivées. |
| `Game.Application` | `Application/` | `Game.Domain` | Désactivées. |
| `Game.Unity` | `Unity/` | `Game.Application`, `Game.Domain` | Autorisées. |

Pour les deux premières, activer **No Engine References**. Unity n’ajoute alors pas de références à ses assemblies moteur et éditeur. Les références entre assemblies sont définies explicitement et restent sans cycle. [Documentation Unity](https://docs.unity.com/en-us/engine/6000.0/manual/programming-environment/script-compilation/assembly-definition-files/class-assembly-definition-importer).

Les assemblies de test sont distinctes et référencent les assemblies qu’elles vérifient. Ne pas laisser du code de jeu en dehors de ces assemblies pour contourner les règles. Les trois dossiers sous `Unity/` partagent une assembly : leur séparation reste une règle de revue, sans multiplier les assemblies au démarrage.

## Développer une story de bout en bout

1. Définir le comportement attendu et ses critères d’acceptation.
2. Identifier la règle dans Domain et l’orchestration éventuelle dans Application. Une story uniquement visuelle peut ne toucher que Presentation ou les assets.
3. Ajouter les adaptateurs nécessaires et les relier dans Bootstrap.
4. Tester les règles en C# sans lancer de partie, puis vérifier l’intégration Unity et le comportement en Play.
5. Relire le diff : responsabilités, dépendances, cas limites et fichiers générés.

Exemple de découpage, uniquement si une future story le demande : une règle de score serait portée par Domain ; le traitement de l’action par Application ; l’affichage par Presentation ; une éventuelle sauvegarde par Infrastructure. Le composant d’affichage ne décide pas lui-même de la règle de score.

## Critères communs de livraison

Avant de demander une validation :

- [ ] Le code est dans la couche correspondant à sa responsabilité.
- [ ] Domain et Application compilent sans références au moteur ; aucune dépendance circulaire n’est introduite.
- [ ] Les règles modifiées sont couvertes par des tests ciblés sur leurs comportements et cas limites.
- [ ] L’intégration concernée est vérifiée dans Unity, avec contrôle de la Console.
- [ ] Les résultats sont consignés dans le ticket ; une modification structurelle est expliquée ci-dessous.

Ces critères complètent les critères fonctionnels de la story. Ils s’appliquent aux changements concernés, sans imposer de tests de code à une modification purement documentaire ou visuelle.

## Garder une architecture proportionnée

Utiliser des noms explicites, des classes à responsabilité claire et un câblage simple. Éviter les managers globaux qui concentrent règles, UI et accès techniques. Aucun framework d’injection, bus d’événements global ou abstraction générique n’est ajouté sans besoin démontré par une story.

Une nouvelle couche ou dépendance doit résoudre un problème concret du prototype. La clean architecture doit faciliter le développement, les tests et la reprise du code pendant cette semaine.

## Décisions d’architecture

| Date | Décision | Motif et conséquences | Story ou commit |
|---|---|---|---|
| 2026-12-07 | Projet `game/` en Unity 6000.6.12f1, rendu intégré (sans URP), 2D vue de côté. | Formes et sons provisoires générés au lancement ; aucun asset binaire à remplacer, il suffit de renseigner les champs de `RoundBootstrap` dans l’Inspecteur. | Premier round jouable |
| 2026-12-07 | Dossier `Assets/Game/Editor/` et assembly `Game.Editor` (éditeur uniquement). | Héberge le menu **Jeu > Créer la scène Round** ; ne fait pas partie du jeu livré. | Premier round jouable |
| 2026-12-07 | Horloge musicale `IMusicClock` dans Application, implémentée par `AudioMusicClock` (Infrastructure, `AudioSettings.dspTime`). | Le jugement du timing dépend du temps du morceau, pas des frames ; une fausse horloge permet de tester les règles sans Unity. | Premier round jouable |
| 2026-12-07 | Joueur automatique (`AutoPlayMode`) dans Presentation. | Permet de démontrer et de tester en PlayMode les deux issues du round sans clavier. | Premier round jouable |
| 2026-12-07 | Match au premier à 2 buts : `Match` (Domain) et `PlayMatchUseCase` (Application), qui relance le beat via `IMusicClock.Start` à chaque round. | Le score du match est une règle testable sans Unity ; chaque round a son propre motif rythmique (3 motifs en boucle). `RoundController` enchaîne les rounds à l'écran. | Match complet |
| 2026-12-07 | But final mis en scène par `FinalGoalDirector` (Presentation) ; `CameraFitter` accepte une prise de contrôle temporaire (`SetFocus` / `ClearFocus`). | Ralenti (`Time.timeScale` 0,25), zoom qui suit le ballon, flash, « BUT ! », confettis, uniquement quand le but termine le match. Le temps et la caméra sont remis à la normale en fin de séquence, au Rejouer et à la sortie du mode Play (`OnDisable` de `RoundController`). Aucune règle ajoutée dans Domain/Application. | But final spectaculaire |
| 2026-12-07 | Tour par tour : `RapTurn` (prestation d'un rappeur, ex-`RapRound`), `BattleRound` (tour du joueur puis tour de l'ordi, `RoundResult`) et `CpuRapper` (plan d'appuis déterministe pour une graine, niveau `CpuSkill`) dans Domain ; `PlayRoundUseCase` relance le beat à chaque tour et rejoue le plan de l'ordi aux instants prévus. Le score fixe de l'ordi disparaît. | Les appuis de l'ordi passent par les mêmes règles de jugement que ceux du joueur ; égalité = ordi ; l'ordi n'atteint jamais le score maximal, donc un joueur parfait gagne toujours. `TurnCamera` (Presentation) cadre le rappeur actif via `CameraFitter.SetFocus` et déplace la piste ; il rend la main avant la séquence du but. | Tour par tour |
| 2026-12-07 | Visuel « maquette » : Ronaldo et Messi, décor plein écran, piste et tableau redessinés (Presentation et assets uniquement). | `NoteTrackView` : notes qui montent vers des cibles en haut, couleur du rappeur actif ; `TurnCamera` garde la piste au centre entre les rappeurs, écartés à ±3,9 (zoom du tour 4,4) ; `GoalView.Floor` (enfant `Sol`) pour que le ballon retombe dans une cage dessinée ; nouvelles formes générées dans `ShapeFactory`. Test PlayMode `VisualCaptureTests` ([Explicit]) pour des captures 1920 × 1080 dans %TEMP%/RoundCaptures. Aucune règle modifiée. | Ronaldo / Messi |
| 2026-12-08 | Choix du morceau : `SongDefinition` (Application : nom, BPM, offset, `ApplyTo(RoundSettings)`), `SongAsset` (Presentation : la même chose avec le clip, réglée dans l'Inspecteur) et `SongSelectView` (Presentation, uGUI construit au lancement). `RoundBootstrap` affiche l'écran, applique clip + tempo + offset avant de construire le match et garde le morceau pour Rejouer. `SongAudioImportSettings` (Editor) impose PCM / Decompress On Load / préchargé dans `Assets/Game/Audio/`. | Les motifs restent en temps (`BeatPattern`) : seul le tempo change leur place en secondes, testée sans Unity (`SongTimingTests`). En mode automatique l'écran est sauté (morceau réglable), donc les tests PlayMode existants n'en dépendent pas. | Deux morceaux jouables |
| 2026-12-08 | Séquence du but complétée dans `GoalSequence` (préparation du tir, ballon en courbe, célébration) ; effet de but derrière l'interface `IGoalEffect` (Presentation), implémentée par `GoalParticles` (ParticleSystem construit au lancement), réglée par `GoalEffectSettings` dans `RoundVisualAssets`. `PoseSwitcher.ShowCelebrationPose` tient une pose de réussite pendant la célébration. | L'effet doit pouvoir être remplacé (flash, texte) sans toucher à la séquence ni au nettoyage : une seule ligne de `StageView.Build` le crée. `RoundController.GoalPhase` expose la phase en cours pour les tests et les captures. Le but reste compté par `Match.RecordRound` avant la séquence ; aucune règle modifiée. | Tir animé et effet de but |
| 2026-12-09 | Réglage du volume : `VolumeSetting` (Application : pourcentage 0–100, muet, volume 0–1) et contrat `IVolumeStore`, implémenté par `PlayerPrefsVolumeStore` (Infrastructure, clés `volume` et `muted`) ; `VolumeView` (Presentation, uGUI construit au lancement, canevas devant le HUD) applique `AudioListener.volume` et lit la touche M. `RoundBootstrap` le crée une fois et le relit à chaque Rejouer. | Bouton visible sur l'écran de choix, en jeu et en fin de match. Les contrôles ont `Navigation.None` et rendent le focus après chaque interaction : les flèches et Espace restent au jeu (test PlayMode `VolumeTests`). Aucune règle de jeu modifiée. | Bouton de volume (build Web) |
| 2026-12-09 | Menus et sélection : `CharacterDefinition`, `OutfitDefinition`, `MapDefinition`, `GameCatalog` (validation, index), `MatchSetup` (combattants, map, morceau) et `MatchSetupFlow` (pile d’écrans titre → mode → persos et tenues → map → morceau → « VS », retour, curseurs) dans Application ; `CharacterAsset` / `OutfitAsset` / `MapAsset`, `MenuView` (uGUI construit au lancement, intègre `SongSelectView`) et `StageCast` dans Presentation ; `RoundBootstrap` construit le catalogue depuis l’Inspecteur, consomme la `MatchSetup` et la garde pour Rejouer ; bouton Menu en fin de match. | La logique de navigation se teste sans Unity (`MatchSetupFlowTests`) ; la vue ne fait qu’afficher l’écran courant et transmettre touches et clics. Orientation : `ActorRig.Facing` reste le sens voulu par le côté, `NativeFacing` (réglé par tenue) le sens du prefab tel qu’affiché ; le visuel reçoit `Facing × NativeFacing`, donc sprite, poses, `MainMicro` et `Pied` suivent sans cas particulier, et n’importe quel personnage joue des deux côtés. En mode automatique, `Default Setup` remplace les menus. Aucune règle de jeu modifiée. | Menus et sélection des personnages |
| 2026-12-09 | Cinématique de but final par adversaire : `FinalGoalCinematicChoice` (Application : variante de l'adversaire, sinon cinématique commune, sinon aucune), `OutfitAsset.finalGoalCinematicsByOpponent` (Presentation : id du personnage adverse → fichier de StreamingAssets), `StageCast.For` reçoit les ids des deux personnages. | Le gardien de la vidéo est le personnage adverse ; Ronaldo côté joueur ou ordi, adversaire sans variante = effet habituel. Règle testée sans Unity (`FinalGoalCinematicChoiceTests`), lecture inchangée (`FinalGoalCinematic`, repli à 3 s) ; bruitages recalés sur la v2 (2,3 s et 3,3 s). | Cinématique CR7 v2 |
| 2026-12-10 | Manette DualSense : `GameControls` (Presentation) porte la seule correspondance bouton physique → action logique (`GameAction`), clavier + toutes les manettes de l'Input System, front montant uniquement ; remplace `KeyboardRoundInput` et `MenuKeys`. `GamepadStatusView` (Presentation) affiche branchement / débranchement (`InputSystem.onDeviceChange`) et la consigne Web. L'écran de fin lit Rejouer / Menu au clavier et à la manette après 0,5 s. | Le jugement et le score restent dans Domain/Application, identiques pour les deux périphériques (même `PlayRoundUseCase.Press` / `PressQte`). Aucune dépendance ajoutée (Input System 1.20.1 déjà présent) ; les tests PlayMode utilisent `InputTestFixture` du même package (référence `Unity.InputSystem.TestFramework`). Détails et procédure : doc/CONTROLES.md. | DualSense PS5 |
| 2026-12-10 | Mode Difficile : deux actions logiques ajoutées au cœur (`Lane.Pass`, `Lane.Dribble`), `Difficulty` (Normal / Hard) et `LaneSet` dans Domain ; motifs `BeatPattern.HardRound1-3` aux mêmes instants que les motifs Normal ; la difficulté fait partie de `MatchSetup` (choisie à l'écran `SetupStep.Difficulty`, conservée par Rejouer) et est passée à `PlayMatchUseCase`. Presentation : `GameControls` associe Passe = A (`Key.Q`, position AZERTY) / Croix et Dribble = E / Rond ; `NoteTrackView` affiche 4 ou 6 colonnes avec symboles dessinés. | `RapTurn`, `CpuRapper` et le score n'ont pas changé : ils étaient déjà génériques sur `Lane`. Aucun bouton ni type Unity dans Domain/Application. Croix sert à la Passe pendant la phase `Rhythm` et au QTE pendant la phase `Qte` : `RoundController` lit la phase une fois par frame, un appui ne fait jamais les deux. Détails : doc/CONTROLES.md. | Mode Difficile |
