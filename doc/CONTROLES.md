# Commandes : clavier et manette DualSense (PS5)

Story « DualSense PS5 » du jeudi 10 décembre. Périmètre : DualSense **branchée en USB** sur le PC Windows, dans l’éditeur Unity puis dans le build Web. Bluetooth, vibrations et gâchettes adaptatives sont hors périmètre.

Correspondance choisie par Kenzo (carte validée le 10/12 à 8 h 56) : croix directionnelle = les 4 flèches, Croix = QTE / valider / Rejouer, Rond = retour / Menu, Options = passer la cinématique, Create = couper le son.

## Tableau par phase

| Phase | Action | Clavier | DualSense |
|---|---|---|---|
| Menus (titre → VS) | Choisir | Flèches | Croix directionnelle |
| | Valider / Jouer | Entrée | **Croix** |
| | Retour à l’écran précédent | Échap, Retour arrière | **Rond** |
| | Choix direct d’un morceau | 1, 2 | — |
| Écran « VS » | Passer | Entrée | Croix |
| Tour du joueur (rythme) | Lane gauche / bas / haut / droite | ← ↓ ↑ → | Croix directionnelle ← ↓ ↑ → |
| QTE | Bonus | Espace | **Croix** |
| Cinématique du but final | Passer | Entrée, Espace, clic | **Options** |
| Écran de fin | Rejouer | Entrée | **Croix** |
| | Menu (écran titre) | Échap, Retour arrière | **Rond** |
| Partout | Couper / remettre le son | M | **Create** |

Le stick gauche n’est pas utilisé : il doublerait la croix directionnelle et créerait des appuis involontaires.

**Pas de conflit dans une même phase :** pendant un tour, la Croix ne fait que le QTE (Valider et Rejouer ne sont lus que dans les menus et sur l’écran de fin) ; le Rond ne fait rien en jeu ; Options n’est lu que pendant la cinématique. L’écran de fin ignore tout appui pendant 0,5 s après son apparition (`RoundController.ResultInputDelaySeconds`) : une Croix martelée pendant le but ou l’appui qui passe la cinématique ne relance pas le match. Les menus ignorent les touches à la frame où un écran est construit (`MenuView.builtFrame`, déjà en place).

**Un appui compte une fois :** toutes les lectures utilisent le front montant (`wasPressedThisFrame`). Maintenir une direction ne rejoue pas la note suivante ; maintenir la Croix ne valide pas plusieurs écrans.

Les aides affichées (bas des menus, consigne du QTE « ESPACE / CROIX ! », sous les boutons de l’écran de fin) sont générées depuis la même correspondance : si on change un bouton, l’affichage suit.

## Trajet d’un appui : bouton → action logique → jugement

Exemple : flèche gauche de la croix directionnelle pendant ton tour.

1. **Bouton physique → action logique** (Presentation) : `game/Assets/Game/Unity/Presentation/GameControls.cs:56` associe `GameAction.Left` à `Key.LeftArrow` et `GamepadButton.DpadLeft`. `GameControls.Pressed` (ligne 71) regarde le clavier et **toutes** les manettes branchées (`Gamepad.all`, liste vide si aucune : pas de `NullReference` au débranchement).
2. **Action logique → lane** : `GameControls.CollectLanePresses` (ligne 227) transforme Left/Down/Up/Right en `Lane`.
3. **Lecture pendant le tour** : `RoundController.CollectPresses` (`RoundController.cs:288`) puis `HandlePress` (ligne 299) appelle `round.Press(lane)`.
4. **Cas d’usage** (Application) : `PlayRoundUseCase.Press` (`Application/PlayRoundUseCase.cs:68`) ajoute l’heure de la musique (`IMusicClock`).
5. **Règle** (Domain) : `RapTurn.Press` (`Domain/RapTurn.cs:65`) cherche la note de la lane dans la fenêtre, puis `TimingWindows.Judge` (`Domain/TimingWindows.cs:20`) décide Parfait / OK / Raté ; une mauvaise direction consomme la note attendue comme Raté.

Le QTE suit le même chemin : `GameControls.cs:60` (Espace / Croix) → `RoundController.cs:216` → `PlayRoundUseCase.PressQte` (ligne 72) → `RapTurn.PressQte` (`RapTurn.cs:91`).

Domain et Application ne savent pas quel périphérique a été utilisé : **le jugement et le score sont identiques au clavier et à la manette**.

Autres lecteurs de `GameControls` : `MenuView.cs:218-243` (menus et VS), `SongSelectView.cs:170-179` (morceaux hors menus), `VolumeView.cs:138` (muet), `FinalGoalCinematic.cs:117` (passer), `RoundController.cs:269-273` (écran de fin, par le même `onClick` que la souris).

## Branchement, débranchement, Web

- `GamepadStatusView` (Presentation) écoute `InputSystem.onDeviceChange` : « Manette connectée : *nom* » ou « Manette déconnectée — clavier actif » pendant 3 s en haut de l’écran. Désabonnement dans `OnDisable` / `OnDestroy`. Le clavier marche en permanence, manette branchée ou non.
- Unity (Windows, USB) : l’Input System 1.20.1, déjà dans le projet, reconnaît la DualSense comme `DualSenseGamepadHID`. Aucune dépendance ajoutée.
- Web : l’Input System lit la [Gamepad API](https://developer.mozilla.org/en-US/docs/Web/API/Gamepad_API/Using_the_Gamepad_API) du navigateur (mapping « standard »). **Le navigateur n’expose la manette qu’après un premier appui de bouton, page au premier plan.** Tant qu’aucune manette n’est détectée, les menus du build Web affichent « Manette : appuie sur un bouton pour la connecter ».
- Vérifier ce que Windows reçoit, hors Unity : **Window > Analysis > Input Debugger** dans l’éditeur (la manette apparaît sous *Devices*, double-clic = valeurs en direct) ; dans le navigateur, une page de test de la Gamepad API.

## Changer une correspondance

Un seul endroit : le tableau `Bindings` de `GameControls.cs` (lignes 54-67). Une ligne par action ; noms PlayStation des boutons : `Cross` = Croix, `Circle` = Rond, `Square` = Carré, `Triangle` = Triangle, `Start` = Options, `Select` = Create.

Exemple (manipulation de démo) : mettre le QTE sur Triangle → ligne 60, remplacer `Pad(GamepadButton.Cross)` par `Pad(GamepadButton.Triangle)`, sauvegarder, attendre la compilation, Play : la consigne du QTE devient « ESPACE / TRIANGLE ! » et seul Triangle donne le bonus. Remettre `Cross` ensuite (le test `DualSenseTests` vérifie la Croix).

## Notes de démo (Kenzo, avec David)

1. **Montrer un contrôle détecté** : Play, **Window > Analysis > Input Debugger**, double-clic sur la DualSense, appuyer sur la flèche gauche de la croix directionnelle : `dpad/left` passe à 1.
2. **Retrouver sa correspondance** : `GameControls.cs`, ligne 56 : `GameAction.Left` ← `Key.LeftArrow` / `GamepadButton.DpadLeft`.
3. **Expliquer le trajet** : ligne 56 → `CollectLanePresses` (ligne 227) → `RoundController.HandlePress` (ligne 299) → `PlayRoundUseCase.Press` → `RapTurn.Press` → `TimingWindows.Judge` : « la manette et le clavier donnent la même `Lane`, donc la même règle ».
4. **Manipulation à faire toi-même** : passer le QTE sur Triangle (ligne 60, voir ci-dessus), Play, montrer « ESPACE / TRIANGLE ! » et que la Croix ne donne plus le bonus ; puis remettre `Cross`.

## Tests automatiques (DualSense virtuelle)

`game/Assets/Game/Tests/PlayMode/DualSenseTests.cs`, avec `InputTestFixture` (assembly `Unity.InputSystem.TestFramework`, fournie par le package Input System 1.20.1) : l’Input System est isolé, aucune vraie manette ni clavier ne perturbe le test. La manette virtuelle est un `DualSenseGamepadHID`, la classe utilisée pour la vraie manette en USB ; on lui envoie le rapport d’état DualSense complet (la croix directionnelle est un chapeau à 9 positions qui ne s’écrit pas bouton par bouton).

| Test | Vérifie |
|---|---|
| `Dpad_FourDirections_WrongDirection_Hold_AndCrossQte` | Chaque direction juge la note de sa lane ; mauvaise direction = Raté, à la manette comme au clavier ; maintien = un seul appui (la note suivante de la même lane reste ratée) ; flèche du clavier manette branchée ; consigne « ESPACE / CROIX » ; Croix pendant le QTE = bonus. |
| `Unplug_DuringTurn_KeyboardContinues_ThenReplugResumes_QteMissed` | Débranchement en plein tour, bouton maintenu : aucune erreur, message « déconnectée », clavier utilisable ; rebranchement : message « connectée » et la croix directionnelle rejoue ; QTE sans appui = raté. |
| `Menus_CrossConfirms_CircleGoesBack_DpadMoves_CreateMutes` | Consigne Web sans manette puis disparition ; Create coupe et remet le son ; Croix valide, Rond revient, croix directionnelle déplace (personnages, morceau) jusqu’au lancement du match ; en jeu, Croix et Rond hors QTE ne relancent rien. |
| `ResultScreen_CrossReplays_CircleReturnsToMenu_PressIgnoredWhenScreenAppears` | Aides « Croix » / « Rond » sur l’écran de fin ; un appui à l’apparition est ignoré ; Croix = Rejouer (0–0) ; Rond = retour à l’écran titre. |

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
