# Tes outils pour créer le jeu

Commence par le tableau ci-dessous. Reviens ensuite à la partie dont tu as besoin : tu n’as pas à tout retenir lundi matin.

## Quel outil pour quoi faire ?

| Outil | À quoi il te sert | Quand tu l’ouvres |
|---|---|---|
| **Unity Hub** | Retrouver tes projets et gérer les versions de Unity. | Pour ouvrir le projet avec la version choisie avec ton père. |
| **Unity Editor** | Assembler les scènes, placer les personnages et tester le jeu. | Pour construire le jeu et essayer une partie. |
| **C# et l’éditeur de code** | C# est le langage des scripts ; l’éditeur sert à les écrire et les lire. | Pour donner un comportement à un objet. Vous utiliserez VS Code sur ton ordinateur Windows. |
| **Git** | Garder des étapes de ton travail et comparer les changements. | Pour regarder ce qui a changé et créer une sauvegarde dans l’historique. |
| **GitHub** | Conserver le dépôt en ligne et discuter des stories et des tests avec ton père. | Pour choisir ta story, noter tes essais et partager tes avancées. |
| **Codex** | Un assistant de programmation d’OpenAI qui peut lire les fichiers, expliquer, modifier du code et lancer des commandes selon ses accès. | Pour comprendre un passage, préparer une petite modification ou chercher une erreur. |
| **Claude Code** | Un assistant de programmation d’Anthropic qui peut lui aussi lire et modifier les fichiers et lancer des commandes selon ses accès. | Pour les mêmes types d’aide ; choisissez lequel utiliser pour la tâche. |
| **Terminal** | Donner des instructions écrites à l’ordinateur. | Pour les commandes Git ou lancer un assistant en ligne de commande. |
| **Papier ou outil de dessin** | Inventer tes personnages, ton décor et le croquis d’un écran. | Lundi après-midi, avant de définir les stories du jeu. |
| **Navigateur** | Ouvrir GitHub et la documentation. | Pour ton tableau, les ressources et les explications des outils. |

Tu travailleras sur ton **ordinateur personnel sous Windows**. Commence par la [checklist d’installation Windows](INSTALLATION-WINDOWS.md). Le dossier du projet sera celui où tu auras cloné le dépôt, par exemple `C:\Users\ton-compte\code\stage-troisieme-jeu`. Un fichier **Markdown** (`.md`), comme ce guide, est du texte que tu peux modifier dans l’éditeur de code et lire sur GitHub.

## Unity : construire et essayer

**Unity Hub ouvre le projet ; Unity Editor te permet de travailler dedans.** La version de Unity est à confirmer avec ton père lundi. L’installation se fera sur ton PC ; les outils présents sur le Mac de ton père ne sont pas installés sur ton ordinateur.

Dans Unity, tu rencontreras ces mots :

| Mot ou fenêtre | Ce que cela veut dire |
|---|---|
| **Scene** | Un espace où tu organises les éléments du jeu. |
| **GameObject** | Un objet dans une scène. |
| **Component** | Une partie qui donne des propriétés ou un comportement à un objet. |
| **Script C#** | Un fichier de code qui décrit une logique ou un comportement. |
| **Asset** | Une ressource du projet : image, son, scène ou script, par exemple. |
| **Hierarchy** | La liste des objets de la scène ouverte. |
| **Inspector** | Les propriétés et composants de l’objet sélectionné. |
| **Project** | Les ressources du projet. |
| **Scene / Game** | La vue de travail et la vue du jeu pendant le test. |
| **Console** | Les messages, avertissements et erreurs qui aident à comprendre un problème. |

Ton premier objectif lundi matin : ouvrir un **projet d’essai**, repérer ces fenêtres, démarrer puis arrêter le mode **Play**, et savoir refaire le lancement seul à 11 h 45. Note la procédure exacte dans le [README](README.md). Ton jeu et ses premiers visuels viendront après tes croquis.

Avant un test, sauvegarde ton travail. Le mode Play sert à essayer : les changements faits sur les objets de la scène pendant ce mode sont généralement temporaires. Arrête Play avant de reprendre les modifications que tu veux conserver. Un jeu qui démarre doit encore être testé : réalise les actions prévues et compare le résultat aux critères de ta story.

Quand un script change, Unity doit le compiler : transformer le code en une forme qu’il peut exécuter. Si la Console signale une erreur, lis d’abord la première erreur et relève le fichier et la ligne concernés.

## Git et GitHub : garder et partager ton travail

**Git garde un historique sur le Mac. GitHub héberge une copie du dépôt en ligne et vos échanges.** Un commit peut être créé sans connexion ; il faut ensuite un push pour l’envoyer sur GitHub.

La routine comporte plusieurs gestes :

1. **Sauvegarder le fichier** : ton changement est écrit sur le disque.
2. **Tester** : tu vérifies son effet dans Unity ou tu relis un document.
3. **Regarder les différences** : tu sais quels fichiers ont changé et pourquoi.
4. **Créer un commit** : tu gardes une étape nommée dans l’historique local.
5. **Faire un push** : tu envoies les commits sur GitHub.

Un commit ne prouve pas qu’une story est réussie : pour l’accepter, vous vérifiez ses critères ensemble.

Dans le terminal, ces commandes te permettent d’observer le dépôt sans modifier tes fichiers :

```powershell
Get-Location
git status
git diff
git log -3 --oneline
```

`Get-Location` montre le dossier courant, `status` l’état des fichiers, `diff` les changements des fichiers déjà suivis qui ne sont pas encore ajoutés au prochain commit, et `log` les derniers commits. Un nouveau fichier apparaît dans `status` ; ouvre-le pour le relire.

Le [mode d’emploi GitHub](GITHUB.md) explique ensuite `git add`, `git commit` et `git push`. Pour la première sauvegarde, fais ces gestes avec ton père. Une **branche** est une ligne de travail dans l’historique ; vous commencez sur celle nommée `main`.

Quand le projet Unity sera créé, les fichiers de travail et leurs fichiers `.meta` devront être suivis ensemble : Unity utilise ces derniers pour identifier les ressources. Les caches générés, comme `Library`, seront exclus avec un `.gitignore` adapté avant le premier commit du projet Unity. Ton père t’aidera à vérifier cette configuration.

## GitHub : savoir quoi faire ensuite

- Une **user story** décrit un besoin du joueur : « En tant que…, je veux…, pour… ».
- Les **critères d’acceptation** disent ce que vous pourrez observer pour considérer ce besoin satisfait.
- Le **Project** est le tableau où tu déplaces la story selon son avancement.
- Un **bug** est un écart entre le résultat attendu et le résultat observé.

Commence ta journée par le point de **8 h 30 à 8 h 45**. Choisis une seule story avec ton père, puis avance et garde tes essais en commentaire. Les règles des colonnes sont dans [SPRINT.md](SPRINT.md).

[Lien vers ton tableau](https://github.com/users/Eth3rnit3/projects/2) · [Créer une story ou un bug](https://github.com/Eth3rnit3/stage-troisieme-jeu/issues/new/choose)

## Codex et Claude Code : apprendre avec un assistant

Ces outils peuvent agir sur les fichiers du projet. Ils peuvent aussi se tromper ou proposer une solution trop compliquée. **Tu choisis ce que tu veux obtenir et tu vérifies ce qu’ils ont fait.**

Pour démarrer, utilise un seul assistant à la fois sur les mêmes fichiers. Choisissez avec ton père l’outil et ses accès. Codex peut s’utiliser dans l’application ou en ligne de commande ; Claude Code peut aussi être utilisé depuis le terminal. Sur ton PC, il faudra les installer et vérifier les connexions avec ton père. Pour un assistant en terminal, place-toi dans le dossier du projet avant de le lancer. La [checklist Windows](INSTALLATION-WINDOWS.md) te guide.

Pour une première demande, essaie :

> Je découvre ce projet pendant mon stage de troisième. Explique-moi les fichiers présents et leur rôle. Ne modifie rien. Pose-moi ensuite deux questions pour vérifier que j’ai compris.

Quand tu bloques sur du code :

> Je travaille sur la story #… Je cherche à obtenir… Voici ce que j’ai essayé et le message exact… Explique-moi une cause possible et propose un petit test pour la vérifier. Commence par un indice ; laisse-moi essayer.

Pour une modification précise :

> Je veux réaliser cette petite étape de la story #… Propose d’abord les fichiers à changer et explique pourquoi. Après la modification, explique les différences et comment je peux les tester dans Unity.

Avant de demander une modification, vérifie que tu sais retrouver ton dernier commit et les changements encore en cours. Après l’aide de l’assistant :

1. Lis les fichiers changés et demande une explication des passages que tu ne comprends pas.
2. Reformule avec tes mots ce que la modification doit faire.
3. Fais toi-même le test dans Unity et note le résultat dans la story.
4. Crée un commit lorsque tu peux expliquer ton avancée.

Si l’assistant annonce « testé », demande **quel test il a exécuté et quel résultat il a observé**. S’il n’a pas lancé Unity, vérifie le comportement du jeu toi-même. Tes personnages, tes croquis et les décisions sur ton jeu restent tes créations.

## Ta première prise en main lundi

À faire après le point du matin, au début du créneau autonome. Prends environ 15 minutes pour ces repères, puis passe à l’installation ou au projet d’essai avec les outils convenus.

- [ ] Ouvre ce guide et retrouve le dossier du projet dans l’éditeur.
- [ ] Ouvre le dépôt et le tableau GitHub ; retrouve le brief de lundi.
- [ ] Dans le terminal, lance `Get-Location` et `git status` ; explique ce que tu vois.
- [ ] Demande à un assistant d’expliquer les fichiers, sans les modifier.
- [ ] Note dans ton carnet un outil que tu comprends mieux et une question pour 11 h 45.

À la fin de la matinée, tu dois pouvoir expliquer la différence entre Unity Hub et Unity Editor, entre sauvegarder / commit / push, et montrer comment lancer puis arrêter ton projet d’essai.

## Pour retrouver une explication officielle

Lis la page correspondant à ta version de Unity quand un menu ou une fonction diffère.

- [Unity Hub : ouvrir et gérer les projets](https://docs.unity.com/en-us/hub).
- [Unity Learn : se repérer dans l’éditeur et le mode Play](https://learn.unity.com/tutorial/unity-editor-tips-and-tricks?version=6.3).
- [Git et GitHub : comprendre l’historique](https://docs.github.com/en/get-started/using-git/about-git).
- [Codex dans l’application](https://developers.openai.com/codex/app) et [Codex en terminal](https://developers.openai.com/codex/cli).
- [Claude Code : présentation et points d’entrée](https://code.claude.com/docs/en/overview).
