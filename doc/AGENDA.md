# Agenda de la semaine

**Lundi à jeudi : 8 h 30–12 h et 14 h–17 h. Vendredi : 8 h 30–11 h.**

Point quotidien : **8 h 30–8 h 45**. David est en réunion de 9 h à 9 h 30 ; les questions non urgentes sont traitées aux points prévus.

Pause déjeuner : **12 h–14 h**, du lundi au jeudi. Total hebdomadaire hors déjeuner : **28 h 30**, pauses de journée incluses, soit 6 h 30 par jour du lundi au jeudi et 2 h 30 vendredi. Hors pauses de journée, les activités représentent 26 h 30.

[Agenda de référence](https://chatgpt.com/space/page_7352cd7a78a08191b9436eb08c1346f0)

## Lundi — environnement et conception

| Heure | Format | Objectif |
|---|---|---|
| 8 h 30–8 h 45 | Ensemble | Échanger sur le métier et le programme. Confirmer les versions Unity/Blender, la configuration MCP et la répartition Claude/Codex. |
| 8 h 45–10 h 30 | Autonomie | Consulter le [guide des outils](OUTILS.md), suivre l’[installation Windows](INSTALLATION-WINDOWS.md) et configurer Unity, Blender et leurs MCP. Vérifier les connexions Claude/Codex dans des projets d’essai. Consigner les blocages. |
| 10 h 30–10 h 45 | Pause | — |
| 10 h 45–11 h 45 | Autonomie | Terminer les tests MCP Unity/Blender, vérifier l’accès audio Gemini et documenter la configuration dans le README. |
| 11 h 45–12 h | Ensemble | Point technique : valider Unity/Blender et les appels MCP, résoudre les blocages et prioriser ce qui reste. |
| 12 h–14 h | Déjeuner | — |
| 14 h–14 h 30 | Ensemble | Discuter du concept, du public et de l’ambiance du jeu. |
| 14 h 30–15 h 30 | Autonomie | Créer les croquis du personnage, du décor et de l’écran ; explorer les concepts et assets avec Codex à partir de cette direction artistique. |
| 15 h 30–15 h 45 | Pause | — |
| 15 h 45–16 h 15 | Ensemble | Revue des croquis et choix des premiers éléments à intégrer. |
| 16 h 15–16 h 45 | Ensemble | Définir l’objectif du sprint à partir des croquis, rédiger les premières stories et sélectionner celle de mardi. |
| 16 h 45–17 h | Autonomie | Mettre à jour le carnet et noter le point de reprise. |

## Mardi 8 décembre — animations, effets visuels et démonstration technique

**Mission pour Kenzo :** rendre la battle et les buts plus vivants, puis démontrer que tu comprends les outils et le code utilisés. Tu choisis la direction artistique à partir de tes croquis. Les livrables et exercices ci-dessous sont à réaliser ; aucune validation n’est acquise d’avance.

### Livrables attendus

1. **Réaction au QTE réussi — story #2.** Préparer deux poses de réussite distinctes, les alterner sur deux réussites successives, puis revenir à la pose de rap. Un échec ne joue aucune pose de réussite. Conserver les sources des assets et les exports intégrés. Choisir avec David si cette réaction accompagne le QTE Espace ou une autre action précisément identifiée.
2. **Séquence de but améliorée.** Rendre lisibles la préparation du tir, le déplacement du ballon et la célébration du vainqueur. Ajouter un effet bref au but, au choix de Kenzo : particules, flash local ou texte animé « BUT ! ». L’effet apparaît une seule fois par but ; il disparaît avant le round suivant et après Rejouer. Les flèches et le score restent lisibles. Créer un ticket dédié et préciser le résultat visuel attendu avant de développer.
3. **Comparaison avant/après et explication.** Garder une courte capture vidéo avant les changements et une après, avec les mêmes actions. Préparer une démonstration dans Unity et une explication à partir des vrais fichiers du projet.

### Déroulement

| Heure | Format | Travail concret et preuve attendue |
|---|---|---|
| 8 h 30–8 h 45 | Avec David | Jouer la version actuelle. Choisir les deux poses et l’effet de but à partir des croquis ; Kenzo décrit ou dessine la succession des poses. Confirmer les critères ci-dessus. |
| 8 h 45–9 h 15 | Autonomie | Enregistrer l’avant, repérer la scène, le personnage et le script qui déclenche sa réaction. Compléter #2 et créer le ticket de l’effet de but. Commencer par #2, une seule story en cours. |
| 9 h 15–10 h 30 | Production | Avec Codex pour les assets puis Claude pour l’intégration, préparer les deux poses et les déclencher après réussite. Kenzo inspecte les fichiers produits et effectue lui-même un réglage de durée ou d’amplitude dans Unity. |
| 10 h 30–10 h 45 | Pause | — |
| 10 h 45–11 h 15 | Autonomie | Vérifier deux réussites successives, un échec et le retour à la pose de rap. Noter les résultats dans #2. Corriger si nécessaire. |
| 11 h 15–11 h 45 | Formation et préparation | Fournir à Codex le code concerné et se faire expliquer les points flous, sans écriture sur le projet. Retrouver soi-même le déclencheur du QTE, la condition de réussite et la commande de changement de pose. Préparer l’exercice de 11 h 45. |
| 11 h 45–12 h | Avec David | Démontrer les poses. Sans génération ni réponse soufflée par l’IA, montrer le composant et le script concernés, prédire l’effet d’un réglage, le modifier et vérifier la prédiction en Play. David et Kenzo évaluent #2 ; si un critère manque, la terminer avant la suite. |
| 12 h–14 h | Déjeuner | — |
| 14 h–15 h 15 | Production | Améliorer la séquence de but et intégrer l’effet choisi. Réutiliser le système d’animation existant si adapté. Exposer un paramètre utile (durée, intensité ou taille) et le régler soi-même dans Unity. Ne pas modifier les règles du score pour obtenir un effet visuel. |
| 15 h 15–15 h 30 | Pause | — |
| 15 h 30–16 h | Autonomie | Vérifier un but de chaque camp, le round suivant et Rejouer : attribution du score inchangée, pas de double effet ni d’effet restant à l’écran. Attendre la compilation et lire la Console. Consigner les résultats et enregistrer l’après. |
| 16 h–16 h 30 | Autonomie | Préparer la démonstration technique ci-dessous. Relire le diff, vérifier les sources/exports et les fichiers .meta. Compléter les tickets et l’objectif de SPRINT.md. |
| 16 h 30–16 h 45 | Avec David | Montrer l’avant/après et réaliser les exercices techniques. Kenzo explique une difficulté et sa résolution. Vérifier les critères des animations et de l’effet ; David et Kenzo décident de l’acceptation. |
| 16 h 45–17 h | Autonomie | Compléter CARNET.md avec ce qui est compris et ce qui reste à travailler. Sélectionner les fichiers, relire le diff, committer et pousser en référençant les tickets. Noter le point de reprise. |

### Démonstration de compréhension

Les assistants restent disponibles pendant l’apprentissage et la production. Pendant les exercices avec David, Kenzo manipule et explique lui-même ; il peut consulter le code et ses notes. L’objectif est de vérifier son raisonnement sur un exemple réel du jeu.

| Technologie | Preuve concrète demandée |
|---|---|
| **Unity** | Retrouver la scène, le GameObject du personnage, son composant d’affichage et le script concerné. Modifier une durée ou une amplitude, annoncer le résultat attendu, lancer Play et vérifier. Expliquer comment conserver le réglage après la sortie de Play. |
| **C# et architecture** | Dans le vrai code, montrer la condition de réussite du QTE et l’appel qui provoque la réaction visuelle. Expliquer une variable, une condition et une méthode utilisées. Montrer où le but est compté et pourquoi un flash ou une pose ne doit pas compter un but supplémentaire. |
| **Assets et Blender, si utilisé** | Retrouver le fichier source et l’export utilisé par Unity ; expliquer leur différence. Si Blender a servi, ouvrir le .blend et identifier l’objet ou le rendu concerné. Ne pas imposer de détour Blender pour un asset qui n’en a pas besoin. |
| **Git** | Montrer dans le diff une modification qu’il comprend, expliquer pourquoi elle est incluse et distinguer enregistrement, commit et push. |
| **IA et MCP** | À partir d’une action réellement utilisée, distinguer la consigne à l’assistant, l’appel MCP et la modification dans Unity ou Blender. Citer une proposition de l’IA qu’il a contrôlée, ajustée ou refusée et montrer comment il l’a vérifiée. |

Pour chaque exercice, David relève : **réussi seul**, **réussi avec aide**, ou **à reprendre**, avec l’exemple observé. Si une notion reste floue, reprendre une manipulation plus simple et la réexpliquer. Ne pas déclarer une technologie maîtrisée sur la seule qualité du rendu.

**Priorité si le temps manque :** terminer les deux poses et leur explication ; réduire l’effet de but à un seul effet bref. Reporter les effets supplémentaires. Claude et Codex interviennent successivement sur les mêmes fichiers ; la session Codex de formation reste sans écriture.

## Mercredi 9 décembre — publier le jeu sur GitHub Pages

**Mission :** obtenir un lien permettant de jouer dans un navigateur sur un autre ordinateur, sans installer Unity. Publier un build Unity Web, le faire tester et livrer une correction issue du test. La réussite est à vérifier ; aucun déploiement n’est encore effectué.

David est en réunion jusqu’à 12 h. La matinée est autonome ; le point ensemble a lieu à **13 h 30**. Déjeuner de 12 h à 13 h 30 ce mercredi.

### Livrables attendus

- Un build Unity Web testé localement via HTTP, avec sa version/son commit identifié.
- Une page GitHub Pages qui charge le jeu, indique les commandes et permet de terminer un match puis de rejouer.
- Un test sur un autre ordinateur, avec navigateur, résultat et problème observé consignés.
- Une correction ciblée suivie d’une deuxième publication, si le test révèle un problème ; sinon une seconde publication avec une amélioration de la page ou de ses consignes.
- Une explication par Kenzo du parcours sources → build → déploiement → navigateur, et un exemple de diagnostic à partir des outils du navigateur.

### Planning

| Heure | Travail de Kenzo | Résultat concret |
|---|---|---|
| 8 h 30–9 h | Relever la version du projet et vérifier les modifications locales. Dans Unity Hub, vérifier le module Web Build Support de la version Unity utilisée ; l’installer s’il manque. Examiner les réglages de build et la scène de démarrage. | Version Unity, module disponible ou erreur exacte, scène retenue. Ne pas attendre David pour commencer. |
| 9 h–10 h 30 | Avec Claude si nécessaire, produire un premier build Web dans un dossier de sortie distinct des sources. Commencer par une configuration de compression simple compatible avec l’hébergement statique ; tester via Build And Run ou un serveur HTTP local. | Le jeu s’ouvre par une adresse HTTP locale ; noter durée et taille du build. Si échec, conserver le premier message d’erreur utile et l’hypothèse testée. |
| 10 h 30–10 h 45 | Pause. | — |
| 10 h 45–11 h 45 | Tester les différences avec l’éditeur : prise de focus clavier, flèches sans défilement gênant de la page, audio après interaction, taille du jeu, fin de match et Rejouer. Préparer une page simple avec titre, commandes et version. Préparer la publication des seuls fichiers nécessaires au build, sans changer la visibilité du dépôt. | Un build local utilisable et une liste courte des problèmes Web. Vérifier les chemins relatifs pour une publication dans un sous-dossier GitHub Pages. |
| 11 h 45–12 h | Préparer le point : montrer index.html, le chargeur JavaScript, les fichiers de données et WebAssembly réellement produits. Examiner Settings → Pages si accessible et proposer la source de publication. | Schéma de quatre étapes sources → build → hébergement → navigateur, fichiers réels à l’appui ; questions administratives prêtes pour David. |
| 12 h–13 h 30 | Déjeuner. | — |
| 13 h 30–14 h | Avec David : montrer le build local et expliquer les quatre étapes. Vérifier l’accès à Pages pour ce dépôt privé, choisir la source de publication et faire réaliser par David les réglages administratifs nécessaires. | Mode de déploiement décidé et accès confirmé. Si le forfait ne permet pas Pages sur ce dépôt privé, David décide de l’usage éventuel d’un dépôt public contenant uniquement le build ; ne pas rendre les sources publiques par défaut. |
| 14 h–15 h 15 | Publier le build sur GitHub Pages, suivre le déploiement et ouvrir l’URL. Utiliser Console et Network du navigateur pour vérifier les fichiers chargés et diagnostiquer une erreur éventuelle. | URL jouable et version publiée identifiée. Expliquer une requête de fichier et son statut HTTP. |
| 15 h 15–15 h 30 | Pause. | — |
| 15 h 30–16 h | Faire ouvrir le lien sur un autre ordinateur par une personne qui découvre le jeu. Lui laisser lire les commandes et jouer sans guider chaque action. | Noter : chargement, compréhension des commandes, clavier, audio, fin du match, Rejouer ; choisir un seul problème prioritaire. |
| 16 h–16 h 30 | Corriger le problème choisi, reconstruire si nécessaire et republier. Si aucun problème n’est constaté, améliorer une consigne de la page et republier. Vérifier la nouvelle version avec un rechargement approprié. | Deuxième publication et vérification de la correction ou de l’amélioration. |
| 16 h 30–16 h 45 | Avec David : ouvrir le lien, montrer le résultat du test et la deuxième publication. Expliquer les fichiers servis, le rôle de Pages, le chargement dans le navigateur et la méthode de mise à jour. | Démonstration du livrable et de la compréhension ; David et Kenzo évaluent le résultat. |
| 16 h 45–17 h | Mettre à jour README, carnet et tickets : URL, procédure de build/publication, commit, tests réels et blocages restants. Vérifier commit et push des fichiers concernés. | Quelqu’un d’autre peut ouvrir le jeu et retrouver comment publier la version suivante. |

### Compréhension à démontrer dans #7

Tu peux utiliser les assistants pour apprendre et résoudre les problèmes. Pendant les points avec David, montre et explique toi-même, sans réponse soufflée par l’IA :

1. La différence entre le projet Unity, les fichiers du build et le site publié ; pourquoi les sources C# seules ne constituent pas une page jouable.
2. Le rôle d’index.html, du chargeur JavaScript, du WebAssembly et des données, à partir de ton propre build.
3. La différence entre une réussite dans l’éditeur, sur le serveur local et sur l’URL publique.
4. Une requête dans Network et une erreur réelle si tu en rencontres une : fichier demandé, statut, hypothèse, correction, nouveau résultat. Ne pas inventer un incident pour le compte rendu.
5. Le lien entre commit, fichiers déployés et version visible ; réaliser une mise à jour et expliquer comment vérifier que la nouvelle version est chargée.

### Points techniques et solution de repli

GitHub Pages héberge des fichiers statiques. Le projet reste privé ; un site Pages standard peut être public même si ses sources sont privées, et la disponibilité de Pages sur un dépôt privé dépend du forfait. David tranche ce point à 13 h 30. Vérifier aussi les limites de taille des fichiers et du site avant l’envoi.

La compression Unity exige une configuration compatible du serveur : utiliser une sortie non compressée pour le premier essai si sa taille le permet, ou la décompression de secours Unity. Choisir à partir du résultat réel et ne pas supposer que les en-têtes HTTP requis sont configurés.

Si la publication reste bloquée, conserver le build local qui fonctionne, documenter le blocage exact et préparer les fichiers et la procédure pour que David puisse débloquer l’accès. Ne pas passer la journée à ajouter des animations : la priorité est la livraison Web et son diagnostic.

Références : [déploiement Unity Web](https://docs.unity.com/en-us/engine/6000.5/manual/platform-specific/webgl/building-distribution/deploying), [source de publication GitHub Pages et accès aux dépôts privés](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site).

## Jeudi 10 décembre — DualSense et difficulté à six actions

**Objectif :** terminer un match avec une manette PS5 (DualSense), puis proposer un mode difficile à six actions distinctes. Conserver le mode normal à quatre directions et le clavier. Huit actions (ajout de Carré et Triangle) restent un bonus après validation des six actions. Kenzo choisit la disposition des symboles et la présentation des nouveaux contrôles.

La priorité est la DualSense branchée en USB sur le PC Windows de Kenzo, puis le même essai sur le build Web. La compatibilité doit être démontrée pour la combinaison réelle navigateur/OS/connexion ; elle n’est pas acquise parce que la manette fonctionne dans l’éditeur. Bluetooth reste un bonus. Le projet utilise déjà Unity Input System : examiner l’existant avant d’ajouter une dépendance.

| Heure | Travail concret | Résultat attendu |
|---|---|---|
| 8 h 30–8 h 45 | Avec David : montrer la version actuelle, confirmer la manette disponible et choisir les correspondances des commandes. | Schéma des quatre directions, du QTE et des commandes de menu ; pas de conflit entre note et QTE dans la même phase. |
| 8 h 45–9 h 30 | Brancher la DualSense en USB, identifier les contrôles réellement reçus dans Unity et dans le navigateur. Chercher la procédure soi-même, demander aux assistants une explication ciblée en cas de blocage. | Liste des contrôles reconnus et environnement exact ; premier appui observé dans les deux environnements. |
| 9 h 30–10 h 30 | Relier la croix directionnelle aux quatre actions existantes, puis prévoir le QTE, le choix du morceau, le démarrage et Rejouer. | Un match normal jouable à la manette, clavier conservé. Un appui maintenu ne produit pas de notes répétées artificiellement. |
| 10 h 30–10 h 45 | Pause. | — |
| 10 h 45–11 h 45 | Tester les quatre directions, le QTE, le match complet et Rejouer. Débrancher la manette : pas de crash, clavier utilisable ; reconnecter et vérifier sa reprise. Refaire le test sur le build Web, publié si disponible. | Résultats réels dans le ticket manette, avec navigateur, OS et USB ; pas de compatibilité Bluetooth annoncée sans essai. |
| 11 h 45–12 h | Avec David : démontrer un match normal et expliquer comment une entrée manette devient la même action de jeu qu’une touche clavier. | Vérification de la story manette ; identifier un éventuel blocage avant d’ajouter des actions. |
| 12 h–14 h | Déjeuner. | — |
| 14 h–14 h 30 | Dessiner le mode difficile : quatre directions + Croix + Rond, six symboles distincts et leurs équivalents clavier. Choisir avec Kenzo une disposition lisible et un motif introduisant progressivement les nouveaux boutons. | Commandes affichées avant le match, disposition approuvée par Kenzo, aucune action impossible ou ambiguë. |
| 14 h 30–15 h 15 | Implémenter le choix Normal/Difficile avant le match. Ajouter deux types d’action au motif, leur jugement et leur affichage. Garder le même morceau et le même tempo pour comparer ; préserver le mode normal. | Six actions réellement distinctes ; le bouton voisin ne valide pas la note attendue. Aucune obligation d’appuis simultanés dans ce premier mode. |
| 15 h 15–15 h 30 | Pause. | — |
| 15 h 30–16 h | Vérifier les six actions, réussite/erreur/note manquée, CPU compatible avec les nouveaux motifs et choix de difficulté conservé dans Rejouer. Exécuter les tests ciblés des règles modifiées et vérifier la Console. | Résultats consignés ; le mode normal reste jouable. Domain/Application restent indépendants de Unity et de la manette. |
| 16 h–16 h 30 | Faire tester les deux modes à une autre personne avec le même morceau ; relever les erreurs de lecture ou de correspondance. Ajuster un problème prioritaire puis reconstruire/publier le build Web si disponible. | Comparaison réelle des deux modes, version identifiée et commandes compréhensibles sans explications continues. |
| 16 h 30–16 h 45 | Avec David : démontrer les deux modes et expliquer le parcours bouton physique → action logique → jugement → affichage. Retrouver soi-même une correspondance dans le projet et expliquer comment la changer. | Validation des critères ensemble et résultat de l’exercice de compréhension dans #7. |
| 16 h 45–17 h | Compléter tickets, README et carnet : commandes, versions testées, limites connues, commits. Committer, pousser et noter la version prévue pour vendredi. | Procédure de lancement et de test reproductible. |

**Si le temps manque :** livrer la manette fiable en mode normal, puis les six actions. Reporter Bluetooth, huit actions, vibrations et gâchettes adaptatives. Si la publication Web de mercredi est encore bloquée, le signaler au point du matin et décider avec David du temps réservé à sa résolution. Une seule story de développement en cours.

Références : [Unity Input System — périphériques Web](https://github.com/Unity-Technologies/InputSystem/blob/develop/Packages/com.unity.inputsystem/Documentation~/supported-devices-reference.md), [Gamepad API](https://developer.mozilla.org/en-US/docs/Web/API/Gamepad_API/Using_the_Gamepad_API).

## Vendredi — revue et rétrospective

| Heure | Format | Objectif |
|---|---|---|
| 8 h 30–8 h 45 | Ensemble | Définir les dernières vérifications et le déroulé de la revue. |
| 8 h 45–9 h 30 | Autonomie | Effectuer les vérifications et préparer le lancement de la démo. |
| 9 h 30–10 h | Ensemble | Revue de sprint : présenter le prototype, faire tester une partie à David et comparer le résultat à l’objectif. |
| 10 h–10 h 20 | Ensemble | Rétrospective : analyser la méthode de travail et les ajustements possibles. |
| 10 h 20–10 h 45 | Autonomie | Finaliser la sauvegarde et le bilan personnel. |
| 10 h 45–11 h | Ensemble | Bilan de la semaine. |

## Travail autonome

Le [tableau GitHub](https://github.com/users/Eth3rnit3/projects/2) indique la priorité en cours. En cas de blocage, consigne le résultat attendu, le comportement observé et les tentatives de résolution dans le ticket. Prépare une question précise pour le prochain point ; entre-temps, avance sur un travail indépendant déjà convenu. Les règles du sprint sont dans [SPRINT.md](SPRINT.md).

La configuration Unity/Blender/MCP fait partie du socle à terminer lundi. En cas de retard, prioriser les corrections au point technique sans décaler les horaires. L’évaluation audio locale sur Radeon reste une expérimentation distincte, limitée dans le temps ; la voie API reste disponible selon les accès du compte.
