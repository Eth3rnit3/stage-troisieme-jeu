# Outils et environnement de développement

La chaîne de travail associe Unity pour le jeu, C# pour les comportements, Git pour l’historique et GitHub pour le suivi du projet. Claude Code conduit les sessions de développement ; Codex prend en charge les concepts, les assets et les échanges de formation à l’oral. Blender et les serveurs MCP font partie de l’environnement requis.

L’environnement sera configuré sur ton PC Windows lundi matin : [procédure d’installation](INSTALLATION-WINDOWS.md).

## Rôle des outils

| Outil | Fonction dans le projet |
|---|---|
| **Unity Hub** | Gérer les installations de Unity Editor et ouvrir les projets avec la version correspondante. |
| **Unity Editor** | Composer les scènes, intégrer les ressources, configurer les objets et exécuter le jeu en mode Play. |
| **C# et VS Code** | Implémenter les comportements du jeu dans des scripts, naviguer dans le code et diagnostiquer les erreurs. |
| **Git** | Versionner les fichiers, inspecter les modifications et conserver des étapes identifiables du développement. |
| **GitHub** | Héberger le dépôt distant et centraliser les stories, les bugs et leur validation. |
| **Claude Code** | Développement principal, intégration Unity et tests, avec les MCP Unity et Blender. |
| **Codex** | Concepts et assets, notamment 3D avec Blender MCP ; questions-réponses de formation en temps réel dans une conversation dédiée. |
| **Blender** | Modélisation, matériaux et rendus 3D ; export des assets vers Unity. |
| **MCP Unity / Blender** | Donner aux assistants des outils pour inspecter et piloter les éditeurs ouverts. |
| **Gemini / audio local** | Produire les fichiers audio selon le besoin et les modèles accessibles ; voir AUDIO.md. |
| **PowerShell** | Exécuter les commandes Git et les outils en ligne de commande sur Windows. |
| **Outil de dessin ou papier** | Concevoir les personnages, le décor et l’écran de jeu avant la planification du sprint. |

Les documents du dépôt sont en Markdown (`.md`), lisible dans VS Code et sur GitHub. Le tableau suit les tickets ; le carnet conserve les apprentissages et les décisions.

## Repères Unity

Unity Hub gère les versions et les projets ; Unity Editor constitue l’environnement de création et d’exécution. La version exacte de l’éditeur sera confirmée lundi et consignée dans le README.

| Notion | Rôle |
|---|---|
| **Scene** | Ensemble d’objets et de paramètres qui composent un espace du jeu. |
| **GameObject** | Objet d’une scène, configuré par ses composants. |
| **Component** | Propriétés ou comportement attachés à un GameObject. Un script peut définir un composant. |
| **Asset** | Ressource du projet : image, son, scène ou script, par exemple. |
| **Hierarchy / Inspector** | Organisation des objets de la scène et configuration de l’objet sélectionné. |
| **Project** | Ressources disponibles dans le projet. |
| **Scene / Game** | Vue d’édition et rendu du jeu pendant l’exécution. |
| **Console** | Messages, avertissements et erreurs de compilation ou d’exécution. |

Le mode **Play** permet de vérifier rapidement un comportement. Les modifications apportées aux objets de la scène pendant ce mode sont généralement temporaires : arrête l’exécution avant de reprendre les changements à conserver. Sauvegarde scènes et ressources avant de créer un commit.

Après une modification C#, laisse Unity terminer la compilation. En cas d’erreur, commence par la première erreur de Console et relève le fichier, la ligne et le contexte. Un lancement réussi ne valide pas à lui seul une fonctionnalité : il faut exécuter le scénario prévu dans la story.

Les ressources et leurs fichiers **`.meta`** doivent être versionnés ensemble : ces fichiers portent les identifiants utilisés par Unity. Les caches générés, notamment `Library`, seront exclus avec un `.gitignore` adapté avant le premier commit du projet Unity.

## Git : du fichier modifié au dépôt distant

Enregistrer un fichier écrit son contenu sur le disque. Un **commit** conserve une version des fichiers sélectionnés dans l’historique local. Un **push** envoie les commits au dépôt distant sur GitHub. Git peut fonctionner hors connexion ; les échanges avec GitHub nécessitent le réseau.

Les commandes principales :

| Commande | Utilisation |
|---|---|
| `git status` | État du dépôt : fichiers modifiés, nouveaux ou préparés pour le commit. |
| `git diff` | Différences des fichiers suivis qui ne sont pas encore préparées pour le commit. |
| `git add` | Sélection des modifications à inclure dans le prochain commit. |
| `git diff --cached` | Relecture des modifications sélectionnées. |
| `git commit` | Création d’une étape de l’historique avec un message explicite. |
| `git push` | Envoi des commits au dépôt distant. |
| `git log -3 --oneline` | Résumé des trois derniers commits. |

Un nouveau fichier apparaît dans `status` ; son contenu peut être relu après `git add` avec `git diff --cached`. Un commit doit correspondre à une avancée cohérente et expliquer le changement. Les commandes et les règles de suivi sont dans [GITHUB.md](GITHUB.md).

## Claude Code pour le développement, Codex pour les assets et la formation

**Codex** est l’assistant de programmation d’OpenAI ; **Claude Code** est celui d’Anthropic. Le développement se déroule principalement dans Claude Code avec Unity MCP et Blender MCP. Les concepts et assets sont produits avec Codex, connecté à Blender pour la 3D. Voir [MCP.md](MCP.md) et [ASSETS.md](ASSETS.md). Tous deux peuvent travailler sur les fichiers et lancer des commandes selon leur configuration. Ils ne remplacent ni les décisions de conception ni la validation du résultat dans Unity.

Une [conversation de formation à l’oral](FORMATION.md) peut rester ouverte dans Codex pendant que le développement se poursuit dans Claude Code. Elle sert à expliquer et discuter, sans modifier le projet. Fournis le contexte utile : l’historique de Claude n’est pas automatiquement partagé avec Codex.

Utilise un seul assistant à la fois pour modifier les mêmes fichiers. Donne-lui le contexte de la story, l’objectif précis et les contraintes. Avant une modification, vérifie l’état Git pour pouvoir distinguer ton travail de ses changements. Après son intervention, inspecte le diff et teste le comportement obtenu.

Exemples de demandes :

> Analyse la structure du dépôt et les outils utilisés. Identifie les fichiers utiles pour la story #… et explique leur rôle. Ne modifie rien.

> Voici le comportement attendu, le résultat observé et les essais déjà effectués : … Propose une hypothèse et un test permettant de la confirmer avant de modifier le code.

> Pour cette étape de la story #…, propose une modification ciblée. Explique les fichiers concernés, les choix techniques et les vérifications à effectuer dans Unity.

Si une solution est difficile à comprendre, demande une explication ou une alternative plus simple avant de l’intégrer. Tu dois pouvoir justifier le changement et son effet. Quand un assistant annonce avoir testé, vérifie le test exécuté et le résultat observé ; un test de code ne prouve pas nécessairement que l’expérience de jeu fonctionne.

Les croquis et la direction artistique seront définis lundi après-midi, puis serviront de référence à la production avec Codex. L’audio suit [AUDIO.md](AUDIO.md). L’usage des assistants doit servir le développement et l’apprentissage, en conservant la maîtrise des choix et du code livré.

## Documentation officielle

Les détails d’interface dépendent des versions : consulte la documentation correspondant à l’installation retenue.

- [Unity Hub](https://docs.unity.com/en-us/hub) et [Unity Learn : éditeur et mode Play](https://learn.unity.com/tutorial/unity-editor-tips-and-tricks?version=6.3).
- [Git et GitHub](https://docs.github.com/en/get-started/using-git/about-git).
- [Codex dans l’application](https://developers.openai.com/codex/app) et [en terminal](https://developers.openai.com/codex/cli).
- [Claude Code](https://code.claude.com/docs/en/overview).
