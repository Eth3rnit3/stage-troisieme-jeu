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

## Mercredi 9 décembre — maîtriser les animations et préparer une version testable

**Disponibilité de David :** en réunion jusqu’à 12 h ; point ensemble à 13 h 30. La matinée se déroule en autonomie. Déjeuner de 12 h à 13 h 30 ce mercredi ; reprise avec David à 13 h 30.

**Objectif :** pouvoir montrer les animations, expliquer leur fonctionnement et réaliser toi-même une petite modification vérifiée. Terminer les critères de #2 et #6 avant d’ajouter des effets. Le ticket #7 reste le fil conducteur de la formation. Si un créneau est déjà passé, reprends au prochain créneau disponible en conservant les pauses, les points avec David et l’ordre des priorités.

| Heure | Travail concret | Résultat à montrer ou consigner |
|---|---|---|
| 8 h 30–8 h 45 | En autonomie : lancer le jeu, observer un QTE réussi et un but, puis choisir un réglage visuel à comparer. Préparer les questions pour le point de 13 h 30. | Un choix précis : durée de pose, transition, trajectoire du ballon ou intensité de l’effet. |
| 8 h 45–9 h 30 | Vérifier le dépôt sans écraser ton travail local. Relier la vidéo « après » à son commit exact ; si elle montre des changements non publiés, identifier les fichiers et les publier après vérification. Repérer la scène, le personnage, PoseSwitcher et le déclencheur du QTE. | Dans #7 : commit de la vidéo, chemins des fichiers et composant concerné. |
| 9 h 30–10 h 30 | Avec Codex en formation, fournir les extraits réels et comprendre le trajet QTE → réussite → pose → retour. Puis faire toi-même un réglage : par exemple comparer une pose de 1,5 s à 0,7 s si le paramètre est bien celui utilisé. Annoncer la différence attendue, tester les deux valeurs et choisir. | Deux captures ou une courte vidéo comparant les réglages, valeur retenue et justification. Réglage enregistré hors Play puis vérifié après relance. |
| 10 h 30–10 h 45 | Pause. | — |
| 10 h 45–11 h 45 | Faire toi-même une petite modification C# liée à l’animation : retrouver la méthode, expliquer une variable et la condition concernée, puis modifier un paramètre existant. Si le réglage est codé en dur, exposer un paramètre nommé dans le composant de présentation ; s’il est déjà exposé, utiliser le réglage existant et expliquer son code, sans ajouter une abstraction. | Prédiction écrite avant l’essai, diff expliqué, compilation terminée, Console lue et comportement observé. L’IA peut expliquer ou donner un indice ; tu saisis et expliques la modification. |
| 11 h 45–12 h | En autonomie : préparer la démonstration de 13 h 30. Retrouver le composant, suivre le déclencheur dans le code et noter la prédiction et le résultat du réglage testé. Lister les blocages et les questions précises. | Fichiers ouverts, exemple prêt à montrer et questions notées dans #7. Ne pas auto-valider la compréhension. |
| 12 h–13 h 30 | Déjeuner. | — |
| 13 h 30–14 h | Avec David : montrer les comparaisons, retrouver le code et réaliser un réglage demandé, sans réponse soufflée par l’IA. Traiter les questions puis confirmer la correction prioritaire de l’après-midi. | David note « réussi seul », « avec aide » ou « à reprendre », avec un exemple. Code et notes autorisés. |
| 14 h–14 h 45 | Vérifier #2 : deux réussites successives, un échec, retour à la pose de rap, round suivant et Rejouer. Puis #6 : but des deux camps, effet unique, disparition de l’effet, score inchangé et remise à zéro. | Dans chaque ticket : scénario, attendu, observé, version testée et preuve. Si un effet ne se joue qu’au but final, le signaler explicitement : le critère de #6 concerne chaque but. |
| 14 h 45–15 h 15 | Corriger avec Claude un seul écart prioritaire constaté. Si aucun écart n’est constaté, améliorer le réglage visuel choisi le matin à partir de la comparaison. | Une modification ciblée, son intérêt et le nouveau résultat du scénario concerné. |
| 15 h 15–15 h 30 | Pause. | — |
| 15 h 30–16 h | Vérifier un match et Rejouer après les changements. Exécuter les tests automatisés pertinents disponibles, noter leurs nombres et résultats réels, lire la Console. | Compte rendu dans #2/#6 ; aucune réussite annoncée sans exécution. |
| 16 h–16 h 30 | Préparer la démonstration de #7 : source et export d’un asset, diff Git, exemple réel d’appel MCP et proposition de l’IA contrôlée ou ajustée. Compléter le carnet et l’objectif du sprint. | Fichiers et exemples ouverts pour une démonstration courte ; difficultés et notions restant à reprendre notées. |
| 16 h 30–16 h 45 | Avec David : démontrer une réussite, un échec, un but et Rejouer ; expliquer le code modifié, le rôle de Unity/C#, les fichiers d’asset, Git et une action MCP réellement utilisée. | Résultats des exercices dans #7 ; David et Kenzo décident de l’acceptation de #2/#6. |
| 16 h 45–17 h | Relire le diff, sélectionner les fichiers, committer, pousser et vérifier le commit sur GitHub. Noter le point de reprise pour le test utilisateur de jeudi. | Liens vers les commits, carnet à jour et liste précise des points à reprendre. |

**Priorités si le temps manque :** démonstration technique, critères manquants de #2/#6, puis réglage visuel. Reporter tout nouvel effet. Conserver une seule story de développement en cours. Les assistants de production modifient les mêmes fichiers successivement ; la formation Codex reste sans écriture sur le projet.

## Jeudi — test utilisateur et corrections

- **Jeudi** : organiser un test utilisateur, corriger les problèmes et préparer la démo.

| Heure | Format | Objectif |
|---|---|---|
| 8 h 30–8 h 45 | Ensemble | Définir la priorité du jour et traiter les dépendances. |
| 8 h 45–10 h 30 | Autonomie | Développer la story en cours et tester le comportement obtenu. |
| 10 h 30–10 h 45 | Pause | — |
| 10 h 45–11 h 45 | Autonomie | Poursuivre le développement ; préparer les questions du point technique. |
| 11 h 45–12 h | Ensemble | Examiner les problèmes et décider de la suite. |
| 12 h–14 h | Déjeuner | — |
| 14 h–15 h 15 | Autonomie | Développer, tester et mettre à jour les tickets. |
| 15 h 15–15 h 30 | Pause | — |
| 15 h 30–16 h 30 | Autonomie | Poursuivre selon la priorité du jour ; jeudi, exploiter les retours du test utilisateur. |
| 16 h 30–16 h 45 | Ensemble | Démonstration des avancées et validation des critères d’acceptation. |
| 16 h 45–17 h | Autonomie | Mettre à jour le carnet et préparer la reprise. |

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
