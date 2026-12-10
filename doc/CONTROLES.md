# Commandes : clavier et manette DualSense (PS5)

Story « DualSense PS5 » du jeudi 10 décembre. Périmètre : DualSense **branchée en USB** sur le PC Windows, dans l’éditeur Unity puis dans le build Web. Bluetooth, vibrations et gâchettes adaptatives sont hors périmètre.

Correspondance choisie par Kenzo (carte validée le 10/12 à 8 h 56) : croix directionnelle = les 4 flèches, Croix = QTE / valider / Rejouer, Rond = retour / Menu, Options = passer la cinématique, Create = couper le son.

## Tableau par phase

| Phase | Action | Clavier | DualSense |
|---|---|---|---|
| Menus (titre → difficulté → VS) | Choisir | Flèches | Croix directionnelle |
| | Valider / Jouer | Entrée | **Croix** |
| | Retour à l’écran précédent | Échap, Retour arrière | **Rond** |
| | Choix direct d’un morceau | 1, 2 | — |
| Écran « VS » | Passer | Entrée | Croix |
| Tour du joueur (rythme) | Lane gauche / bas / haut / droite | ← ↓ ↑ → | Croix directionnelle ← ↓ ↑ → |
| Tour du joueur (rythme), **mode Difficile seulement** | Passe (note croix bleue) | **A** (touche marquée A sur AZERTY) | **Croix** |
| | Dribble (note rond rouge) | **E** | **Rond** |
| QTE | Bonus | Espace | **Croix** |
| Cinématique du but final | Passer | Entrée, Espace, clic | **Options** |
| Écran de fin | Rejouer | Entrée | **Croix** |
| | Menu (écran titre) | Échap, Retour arrière | **Rond** |
| Partout | Couper / remettre le son | M | **Create** |

Le stick gauche n’est pas utilisé : il doublerait la croix directionnelle et créerait des appuis involontaires.

**Pas de conflit dans une même phase :** pendant un tour, la Croix est la Passe pendant la phase de rythme (mode Difficile seulement ; en Normal elle n’y fait rien) et le QTE pendant la phase QTE, deux phases distinctes de `RapTurn` (voir « Mode Difficile ») ; Valider et Rejouer ne sont lus que dans les menus et sur l’écran de fin ; le Rond est le Dribble pendant le rythme en Difficile et ne fait rien d’autre en jeu ; Options n’est lu que pendant la cinématique. L’écran de fin ignore tout appui pendant 0,5 s après son apparition (`RoundController.ResultInputDelaySeconds`) : une Croix martelée pendant le but ou l’appui qui passe la cinématique ne relance pas le match. Les menus ignorent les touches à la frame où un écran est construit (`MenuView.builtFrame`, déjà en place).

**Un appui compte une fois :** toutes les lectures utilisent le front montant (`wasPressedThisFrame`). Maintenir une direction ne rejoue pas la note suivante ; maintenir la Croix ne valide pas plusieurs écrans.

Les aides affichées (bas des menus, consigne du QTE « ESPACE / CROIX ! », sous les boutons de l’écran de fin) sont générées depuis la même correspondance : si on change un bouton, l’affichage suit.

## Trajet d’un appui : bouton → action logique → jugement

Exemple : flèche gauche de la croix directionnelle pendant ton tour.

1. **Bouton physique → action logique** (Presentation) : `game/Assets/Game/Unity/Presentation/GameControls.cs:66` associe `GameAction.Left` à `Key.LeftArrow` et `GamepadButton.DpadLeft`. `GameControls.Pressed` (ligne 83) regarde le clavier et **toutes** les manettes branchées (`Gamepad.all`, liste vide si aucune : pas de `NullReference` au débranchement).
2. **Action logique → lane** : `GameControls.CollectLanePresses` (ligne 298) transforme les actions de la difficulté en `Lane` (Left/Down/Up/Right en Normal, plus Pass/Dribble en Difficile).
3. **Lecture pendant le tour** : `RoundController.CollectPresses` (`RoundController.cs:294`) puis `HandlePress` (ligne 305) appelle `round.Press(lane)`.
4. **Cas d’usage** (Application) : `PlayRoundUseCase.Press` (`Application/PlayRoundUseCase.cs:68`) ajoute l’heure de la musique (`IMusicClock`).
5. **Règle** (Domain) : `RapTurn.Press` (`Domain/RapTurn.cs:66`) cherche la note de la lane dans la fenêtre, puis `TimingWindows.Judge` (`Domain/TimingWindows.cs:20`) décide Parfait / OK / Raté ; une mauvaise direction consomme la note attendue comme Raté.

Le QTE suit le même chemin : `GameControls.cs:72` (Espace / Croix) → `RoundController.cs:220` → `PlayRoundUseCase.PressQte` (ligne 72) → `RapTurn.PressQte` (`RapTurn.cs:92`).

Domain et Application ne savent pas quel périphérique a été utilisé : **le jugement et le score sont identiques au clavier et à la manette**.

Autres lecteurs de `GameControls` : `MenuView.cs:208-244` (menus et VS), `SongSelectView.cs:170-179` (morceaux hors menus), `VolumeView.cs:138` (muet), `FinalGoalCinematic.cs:117` (passer), `RoundController.cs:273-277` (écran de fin, par le même `onClick` que la souris).

## Branchement, débranchement, Web

- `GamepadStatusView` (Presentation) écoute `InputSystem.onDeviceChange` : « Manette connectée : *nom* » ou « Manette déconnectée — clavier actif » pendant 3 s en haut de l’écran. Désabonnement dans `OnDisable` / `OnDestroy`. Le clavier marche en permanence, manette branchée ou non.
- Unity (Windows, USB) : l’Input System 1.20.1, déjà dans le projet, reconnaît la DualSense comme `DualSenseGamepadHID`. Aucune dépendance ajoutée.
- Web : l’Input System lit la [Gamepad API](https://developer.mozilla.org/en-US/docs/Web/API/Gamepad_API/Using_the_Gamepad_API) du navigateur (mapping « standard »). **Le navigateur n’expose la manette qu’après un premier appui de bouton, page au premier plan.** Tant qu’aucune manette n’est détectée, les menus du build Web affichent « Manette : appuie sur un bouton pour la connecter ».
- Vérifier ce que Windows reçoit, hors Unity : **Window > Analysis > Input Debugger** dans l’éditeur (la manette apparaît sous *Devices*, double-clic = valeurs en direct) ; dans le navigateur, une page de test de la Gamepad API.

## Changer une correspondance

Un seul endroit : le tableau `Bindings` de `GameControls.cs` (lignes 64-79). Une ligne par action ; noms PlayStation des boutons : `Cross` = Croix, `Circle` = Rond, `Square` = Carré, `Triangle` = Triangle, `Start` = Options, `Select` = Create.

Exemple (manipulation de démo) : mettre le QTE sur Triangle → ligne 72, remplacer `Pad(GamepadButton.Cross)` par `Pad(GamepadButton.Triangle)`, sauvegarder, attendre la compilation, Play : la consigne du QTE devient « ESPACE / TRIANGLE ! » et seul Triangle donne le bonus. Remettre `Cross` ensuite (le test `DualSenseTests` vérifie la Croix).

## Notes de démo (Kenzo, avec David)

1. **Montrer un contrôle détecté** : Play, **Window > Analysis > Input Debugger**, double-clic sur la DualSense, appuyer sur la flèche gauche de la croix directionnelle : `dpad/left` passe à 1.
2. **Retrouver sa correspondance** : `GameControls.cs`, ligne 66 : `GameAction.Left` ← `Key.LeftArrow` / `GamepadButton.DpadLeft`.
3. **Expliquer le trajet** : ligne 66 → `CollectLanePresses` (ligne 298) → `RoundController.HandlePress` (ligne 305) → `PlayRoundUseCase.Press` → `RapTurn.Press` → `TimingWindows.Judge` : « la manette et le clavier donnent la même `Lane`, donc la même règle ».
4. **Manipulation à faire toi-même** : passer le QTE sur Triangle (ligne 72, voir ci-dessus), Play, montrer « ESPACE / TRIANGLE ! » et que la Croix ne donne plus le bonus ; puis remettre `Cross`.

## Mode Difficile : six actions

Story « mode Difficile » du jeudi 10 décembre après-midi. Disposition choisie par Kenzo (carte du 10/12, 14 h 06) : colonnes ← ↓ ↑ → puis **Croix bleue** et **Rond rouge** à droite ; touches clavier **A** et **E** (demande de Kenzo, à la place de S et D).

| Action logique (cœur) | Symbole sur la piste | Clavier | DualSense |
|---|---|---|---|
| `Lane.Left` / `Down` / `Up` / `Right` | Flèches (couleur du rappeur) | ← ↓ ↑ → | Croix directionnelle |
| `Lane.Pass` (Passe) | Croix pleine bleue, cible croix fine | **A** (`Key.Q`, voir plus bas) | **Croix** |
| `Lane.Dribble` (Dribble) | Anneau épais rouge, cible petit anneau | **E** (`Key.E`) | **Rond** |

- **Choix avant le match** : nouvel écran « DIFFICULTÉ » après le choix du morceau (`SetupStep.Difficulty`). Deux cartes : NORMAL (4 symboles, « Flèches / croix directionnelle ») et DIFFICILE (6 symboles, « + A / Croix (passe) · E / Rond (dribble) »), avec le rappel « Morceau : … · même tempo dans les deux modes ». Navigation flèches / croix directionnelle, Entrée / Croix, Échap / Rond.
- **Pendant le match** : 6 colonnes, un trait plus marqué sépare les flèches des deux nouvelles actions, et le bas des colonnes rappelle « A / Croix » et « E / Rond ». Les symboles sont dessinés (`ShapeFactory.Cross`, `Donut`) : pas de glyphes ✕ ◯, absents de la police du build Web.
- **Normal inchangé** : 4 colonnes aux mêmes positions, mêmes motifs, et A, E, Croix et Rond ne font rien pendant le rythme.
- **Rejouer** garde le morceau et la difficulté (ils font partie de `MatchSetup`). **Menu** ramène au titre ; l’écran « DIFFICULTÉ » propose la difficulté du dernier match, et on peut revenir à NORMAL.
- **Même morceau, même tempo** : les motifs Difficile reprennent exactement les instants des motifs Normal (`BeatPattern.HardRound1-3`) ; seule l’action demandée change. Pas d’accélération, pas d’appui simultané.
- **Introduction progressive** (round 1) : 1re mesure en flèches seules ; 2e mesure, une seule Passe, sur un temps ; 3e mesure, le premier Dribble ; 4e mesure, les deux. Rounds 2 et 3 : les six actions dès le début, plus souvent, y compris sur des contretemps.

### Croix et QTE : pas de conflit

`RapTurn` a deux phases distinctes : `Rhythm` (les notes) puis `Qte`, qui ne s’ouvre que 2 temps après la dernière note (`RoundSettings.BeatsBeforeQte`), bien après la fin de sa fenêtre de jugement (vérifié par `HardRules_KeepTheSameQteTiming_AsNormal_OnTheSameSong`). `RoundController.Update` lit la phase **une fois** par frame : en `Rhythm`, il ne lit que les actions de la piste (`CollectLanePresses`, Croix = Passe) ; en `Qte`, il ne lit que le QTE (Espace / Croix). Un même appui ne peut donc jamais faire les deux. Espace reste le QTE au clavier, A n’est pas le QTE.

### A et E sur un clavier AZERTY

Dans l’Input System, `Key.*` désigne une **position physique**, nommée d’après le clavier QWERTY américain. La touche marquée **A** sur un clavier AZERTY est à la position `Key.Q` ; **E** est au même endroit sur les deux claviers (`Key.E`). La correspondance utilise donc `Key.Q` et `Key.E` (`GameControls.cs:70-71`), et le libellé affiché est le nom réel de la touche dans la disposition active (`GameControls.LetterLabel`, ligne 164 ; sur le Web, toujours « A » / « E », voir plus bas), avec « A » / « E » si ce nom n’est pas disponible. Conséquence : sur un clavier QWERTY, la Passe est la touche marquée Q.

A et E ne servent à rien d’autre : aucune autre ligne de `Bindings` ni aucune vue n’utilise `Key.Q` ou `Key.E`.

**Build Web (vérifié le 10/12 dans le build local, navigateur intégré de l’app Claude, Chromium) :** le build reçoit la **position physique** de la touche (`KeyboardEvent.code`), comme dans l’éditeur. Essai : un événement `code = "KeyM"`, `key = ","` (la touche « , » d’un clavier AZERTY) coupe le son ; `code = "Semicolon"`, `key = "m"` (la touche « M » d’un clavier AZERTY) ne fait rien. La touche marquée A d’un AZERTY envoie `code = "KeyQ"` : elle déclenche donc bien la Passe sur le Web. En revanche, le nom de touche fourni au jeu Web reste la lettre QWERTY (le rappel affichait « Q ») : dans le build Web, le libellé est fixé à « A » / « E » (clavier AZERTY du projet). Limite : sur le Web avec un clavier QWERTY, le rappel dit « A » alors que la touche est Q. **À confirmer par Kenzo sur son vrai clavier** (les événements ci-dessus étaient simulés).

Remarque, hors story : pour la même raison, **couper le son au clavier (`Key.M`) se fait avec la touche « , » d’un clavier AZERTY**, pas avec M. Non corrigé ici (une seule story en cours) ; à décider avec David.

### Trajet d’une note Passe : génération → affichage → appui → jugement

1. **Génération** (Domain) : `BeatPattern.HardRound1` (`Domain/BeatPattern.cs:56`) place `new BeatStep(5, Lane.Pass)` ; `BeatPattern.ForRound(round, Difficulty.Hard)` (ligne 86) choisit le motif, appelé par `PlayMatchUseCase.StartNextRound` (`Application/PlayMatchUseCase.cs:42`) avec la difficulté du `MatchSetup` ; `RoundRulesFactory` en fait une `Note` datée.
2. **Affichage** (Presentation) : `RoundController.BeginTurn` crée `new NoteTrackView(…, match.Difficulty, …)` (`RoundController.cs:145`) ; `NoteTrackView.LaneX(lane, 6)` (`NoteTrackView.cs:154`) place la colonne, `NoteSymbol` (ligne 184) dessine la croix bleue, `AddLaneLabel` (ligne 202) écrit « A / Croix ».
3. **Appui** : `GameControls.cs:70` associe `GameAction.Pass` à `Key.Q` et `GamepadButton.Cross` ; `ActionOf(Lane.Pass)` (ligne 280) et `CollectLanePresses(…, Difficulty.Hard)` (ligne 298) renvoient `Lane.Pass` ; `RoundController.cs:294` puis `HandlePress` (ligne 305) appellent `round.Press(Lane.Pass)`.
4. **Jugement** : `PlayRoundUseCase.Press` (`Application/PlayRoundUseCase.cs:68`) → `RapTurn.Press` (`Domain/RapTurn.cs:66`) → `TimingWindows.Judge` : exactement la même règle que pour une flèche. Une autre action consomme la note comme Raté ; une note laissée passer est ratée par `RapTurn.Advance`.

L’ordinateur suit le même chemin à partir de l’étape 4 : `CpuRapper.Plan` vise chaque `Note` avec sa `Lane`, Passe et Dribble compris.

### Action logique ou bouton de manette ?

Une **action logique** (`Lane.Pass`) dit ce que le jeu demande : « fais une passe maintenant ». Le cœur du jeu (Domain, Application) ne connaît que ça : les motifs, le jugement, le score et l’ordinateur. Un **bouton** (Croix, touche A) est une façon physique de déclencher l’action ; il n’existe que dans Presentation (`GameControls`). On peut changer le bouton sans toucher aux règles, et ajouter un périphérique sans toucher au jugement. Les tests EditMode du mode Difficile n’utilisent aucun bouton.

### Notes de démo — mode Difficile (Kenzo, avec David)

1. Menu → morceau → écran DIFFICULTÉ : montrer les deux cartes et les commandes affichées. Jouer un round en Normal puis en Difficile **sur le même morceau**.
2. Montrer une note Passe : croix bleue dans la 5e colonne, « A / Croix » en bas. La jouer à la Croix, puis une autre à la touche A ; appuyer sur Rond sur une Passe (Raté).
3. Expliquer le trajet ci-dessus, de `BeatPattern.cs:56` à `RapTurn.Press`.
4. **Manipulation à faire toi-même** : dans `GameControls.cs:70`, remplacer `Keys(Key.Q)` par `Keys(Key.W)` (la touche marquée Z sur AZERTY), sauvegarder, attendre la compilation, Play en Difficile : le rappel devient « Z / Croix » et Z joue la Passe. Remettre `Key.Q` ensuite (le test `HardModePlayTests` vérifie A).

### Essais réels du mode Difficile

Version testée : source **d419c61** (build Web publié, `version.txt`), Windows 11 Professionnel 26H2, DualSense en USB.

| Date | Testeur | Environnement | Périphérique | Modes | Résultat | Ressenti / difficultés |
|---|---|---|---|---|---|---|
| 10/12 | Kenzo | Unity 6000.6.12f1 (éditeur) et Brave 159 (build Web) | DualSense (USB) et clavier/souris | Normal et Difficile | Tout fonctionne dans Unity et sur Brave (« tout marche nickel », constaté par Kenzo) | Difficile « plutôt simple » à la manette, « bien difficile » au clavier/souris |
| 10/12 | Un ami de Kenzo (autre testeur) | Non relevé | Non relevé | Non relevé | A abandonné la partie en cours (jeu fermé), le trouvant trop difficile pour lui ; aucun dysfonctionnement signalé | Difficultés de lecture ou de contrôle précises non relevées ; morceau et score non relevés |

**À compléter si possible** (critère de la story) : pour l’autre testeur, le morceau joué, le mode (Normal puis Difficile), le périphérique, et ce qui a été mal lu ou mal joué (symboles, couleurs, rappels A / Croix et E / Rond, touches).

**Piste à discuter avec David :** l’écart manette / clavier vient sans doute des touches A et E, éloignées des flèches : au clavier il faut les deux mains. Ce n’est pas changé ici ; le mapping se modifie dans `GameControls.cs:70-71` (voir la manipulation de démo).

**Second essai possible**, si David le demande : refaire jouer l’autre testeur de façon plus guidée, en Normal d’abord puis en Difficile sur le même morceau, en relevant ses difficultés dans le tableau.

## Tests automatiques (DualSense virtuelle)

`game/Assets/Game/Tests/PlayMode/DualSenseTests.cs`, avec `InputTestFixture` (assembly `Unity.InputSystem.TestFramework`, fournie par le package Input System 1.20.1) : l’Input System est isolé, aucune vraie manette ni clavier ne perturbe le test. La manette virtuelle est un `DualSenseGamepadHID`, la classe utilisée pour la vraie manette en USB ; on lui envoie le rapport d’état DualSense complet (la croix directionnelle est un chapeau à 9 positions qui ne s’écrit pas bouton par bouton).

| Test | Vérifie |
|---|---|
| `Dpad_FourDirections_WrongDirection_Hold_AndCrossQte` | Chaque direction juge la note de sa lane ; mauvaise direction = Raté, à la manette comme au clavier ; maintien = un seul appui (la note suivante de la même lane reste ratée) ; flèche du clavier manette branchée ; consigne « ESPACE / CROIX » ; Croix pendant le QTE = bonus. |
| `Unplug_DuringTurn_KeyboardContinues_ThenReplugResumes_QteMissed` | Débranchement en plein tour, bouton maintenu : aucune erreur, message « déconnectée », clavier utilisable ; rebranchement : message « connectée » et la croix directionnelle rejoue ; QTE sans appui = raté. |
| `Menus_CrossConfirms_CircleGoesBack_DpadMoves_CreateMutes` | Consigne Web sans manette puis disparition ; Create coupe et remet le son ; Croix valide, Rond revient, croix directionnelle déplace (personnages, morceau) jusqu’au lancement du match ; en jeu, Croix et Rond hors QTE ne relancent rien. |
| `ResultScreen_CrossReplays_CircleReturnsToMenu_PressIgnoredWhenScreenAppears` | Aides « Croix » / « Rond » sur l’écran de fin ; un appui à l’apparition est ignoré ; Croix = Rejouer (0–0) ; Rond = retour à l’écran titre. |

Mode Difficile : `Tests/EditMode/HardModeTests.cs` (règles, sans bouton) et `Tests/PlayMode/HardModePlayTests.cs` (scène, clavier + DualSense virtuelle).

| Test | Vérifie |
|---|---|
| `EachAction_RightActionOnTime_IsPerfect`, `EachAction_EveryOtherAction_DoesNotValidateTheNote`, `EachAction_NoteLeftToPass_IsMissed` (×6 actions) | Bonne action = réussite ; chacune des 5 autres actions ne valide pas la note (et la bonne action juste après ne la rattrape pas) ; note laissée passer = Raté. |
| `NormalPatterns_AreExactlyTheFormerOnes…`, `HardPatterns_UseAllSixActions_OnTheSameBeatsAsNormal_NeverTwoAtOnce`, `HardRound1_IntroducesPass_ThenDribble_Progressively`, `HardRules_KeepTheSameQteTiming_AsNormal_OnTheSameSong` | Normal inchangé ; mêmes instants qu’en Normal, aucun simultané, six actions par round ; introduction progressive ; QTE au même moment, après la fenêtre de la dernière note. |
| `Cpu_PlaysHardPatterns…`, `HardMatch_PerfectPlayer_WinsTwoRounds…`, `HardMatch_PlayerWhoPlaysNothing_Loses…`, `Pass_DuringQtePhase_IsIgnored_AndQteStillWorks` | Ordinateur sur motifs étendus, sans score maximal ; match complet et score cohérents ; Passe ignorée pendant le QTE. |
| `Flow_DifficultyIsChosenAfterTheSong…`, `ReturnToMenu_ProposesTheLastDifficulty…`, `Setup_Difficulty_IsPartOfTheChoices…` | Choix après le morceau, conservé dans `MatchSetup` ; retour au menu = dernier choix proposé, Normal re-choisissable, même morceau. |
| `SixActions_PadAndKeyboard_RightWrongMissed_CrossIsPassThenQte_CpuPlaysExtendedPattern` (PlayMode) | 4 directions à la manette ; Croix sur une flèche = Raté ; Croix sur une Passe = réussite sans déclencher le QTE ; E sur une flèche = Raté ; E sur un Dribble ; Rond sur une Passe = Raté et ne quitte pas le match ; A (`Key.Q`) sur une Passe ; Dribble laissé passer = Raté ; Croix pendant le QTE = bonus ; tour de l’ordi à 6 colonnes avec Passe et Dribble, but inscrit. |
| `Menu_ChooseHard_ReplayKeepsSongAndDifficulty_ThenMenuBackToNormal` (PlayMode) | Écran DIFFICULTÉ (4 et 6 symboles, commandes affichées), Difficile au clavier ; Rejouer garde morceau + difficulté ; Menu → retour au Normal sur le même morceau (4 colonnes, motif d’origine) ; A et E ignorés en Normal. |
| `HardMatch_PerfectPlayer_WinsTwoNil_ScoreAndEndScreenConsistent` (PlayMode) | Match complet en Difficile : motifs Difficile à chaque round, 2–0, écran de fin. |

Pendant les tests PlayMode, `Tests/PlayMode/MuteDuringTests.cs` coupe le son (`AudioSource.mute` sur toutes les sources, uniquement pendant une exécution de tests ; ni le réglage de volume, ni Windows ne changent).

**Un simulateur ne remplace pas l’essai sur la vraie manette** : ces tests valident la logique, pas le pilote Windows ni le navigateur.

## Procédure de test manuel (vraie DualSense)

À faire par Kenzo, en notant le résultat réel dans le tableau ci-dessous et dans le ticket. Ne pas déduire la compatibilité navigateur du succès dans Unity.

1. Brancher la DualSense en **USB** (câble de données, pas seulement de charge). Fermer Steam (Steam Input peut intercepter la manette).
2. **Unity** : ouvrir `game/`, scène Round, **Window > Analysis > Input Debugger** : noter le nom de l’appareil (`DualSenseGamepadHID` attendu). Play.
3. Menus à la manette : Croix (JOUER), croix directionnelle, Rond (retour), choix du morceau, Croix sur « VS ». Create : son coupé puis rétabli.
4. En jeu : chaque direction sur sa note ; une mauvaise direction (Raté attendu) ; maintenir une direction sur deux notes identiques (la 2e doit être ratée) ; QTE réussi à la Croix au round 1, QTE raté volontairement au round 2.
5. Débrancher le câble pendant un tour : message « Manette déconnectée — clavier actif », pas d’erreur rouge dans la Console, continuer aux flèches et Espace. Rebrancher : message « Manette connectée », la manette reprend.
6. Finir le match : Options pour passer la cinématique, puis Croix = Rejouer ; refaire un match, Rond = Menu.
7. **Web** : build local (`Game.EditorTools.WebBuild.Build`, dossier `stage-troisieme-jeu-web`, servi en local) puis URL publiée si disponible. Cliquer dans la page, **appuyer sur un bouton** pour que le navigateur expose la manette (la consigne doit disparaître), puis refaire 3 à 6. Noter le nom et la version du navigateur (`chrome://version`, `about:support` pour Firefox).

### Résultats observés

| Date | OS | Environnement (Unity ou navigateur + version) | Connexion | Interaction nécessaire | Scénarios 3-6 | Résultat | Limites observées |
|---|---|---|---|---|---|---|---|
| 10/12 | Windows 11 Professionnel 26H2 (build 26300.9974) | Unity 6000.6.12f1 (éditeur), source 9206412 | USB (Input Debugger : DualSenseGamepadHID, « DualSense Wireless Controller », Sony, interface HID, ~240 Hz, délai moyen ~1,5 ms) | Aucune | 3 à 6 | OK, constaté par Kenzo | Aucune |
| 10/12 | Windows 11 Professionnel 26H2 (build 26300.9974) | Build Web publié, source c1db7ce — Brave 159.1.101.63 (relevé sur le PC : navigateur par défaut ; Chrome 158 et Edge 158 aussi installés) | USB | Appui sur un bouton, page au premier plan | 3 à 6 | OK, constaté par Kenzo | Premier essai (source 9206412) : RangeError « Maximum call stack size exceeded » au chargement, attribuée à un mélange de versions en cache ; corrigé par des noms de fichiers par empreinte (c1db7ce), rechargement forcé ensuite |

Hors périmètre, non testé : Bluetooth, vibrations, gâchettes adaptatives, pavé tactile, plusieurs manettes en même temps (toutes les manettes branchées pilotent le joueur).
