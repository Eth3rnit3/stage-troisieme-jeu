# Configuration du poste Windows

Cette procédure concerne ton PC personnel. Le dépôt préparé sur le Mac de David est disponible sur GitHub ; tu travailleras sur un clone local sous Windows.

Les versions et les comptes sont confirmés au point de **8 h 30–8 h 45 lundi**. La matinée est consacrée à l’installation et à la validation de l’environnement, avec un point technique à **11 h 45**. Pendant les téléchargements, consulte le [guide des outils](OUTILS.md) et prépare les questions bloquantes.

## Accès et choix de configuration

- [ ] Accès aux installations Windows disponible si une élévation de droits est demandée.
- [ ] Compte GitHub existant identifié ; invitation au [dépôt privé](https://github.com/Eth3rnit3/stage-troisieme-jeu) acceptée.
- [ ] Accès au [Project privé](https://github.com/users/Eth3rnit3/projects/2) vérifié séparément.
- [ ] Version exacte de Unity Editor retenue ; compte et licence Unity vérifiés dans le Hub.
- [ ] Comptes et accès vérifiés : Claude Code pour le développement, Codex pour les concepts, les assets et la formation à l’oral.

Une erreur 404 sur un dépôt privé peut signaler un problème de compte ou d’autorisation. Vérifie ces accès avant de diagnostiquer Git.

## Git et VS Code

Installe [Git for Windows](https://git-scm.com/downloads/win) et [VS Code](https://code.visualstudio.com/download). Les commandes de cette fiche utilisent **PowerShell**, notamment dans le terminal intégré de VS Code. Après installation de Git, rouvre le terminal pour actualiser le PATH.

```powershell
git --version
Get-Location
```

Si Git n’est pas reconnu, vérifie son installation et le PATH.

## Clone et identité Git

Pour un premier clone dans le dossier `code` de ton profil Windows :

```powershell
New-Item -ItemType Directory -Force -Path "$env:USERPROFILE\code"
Set-Location "$env:USERPROFILE\code"
git clone https://github.com/Eth3rnit3/stage-troisieme-jeu.git
Set-Location stage-troisieme-jeu
git status
```

Si le clone existe déjà, utilise ce dossier. Pour l’authentification HTTPS, connecte le compte invité via le navigateur lorsque Git le demande ; le mot de passe GitHub n’est pas utilisé comme mot de passe Git.

Ouvre le dépôt dans VS Code. Configure l’identité des commits pour ce dépôt avec `git config --local user.name` et `git config --local user.email`, suivis des valeurs retenues. L’adresse privée fournie par GitHub peut être utilisée. Vérification :

```powershell
git config --get user.name
git config --get user.email
```

Pour revenir dans le dépôt depuis un autre terminal :

```powershell
Set-Location "$env:USERPROFILE\code\stage-troisieme-jeu"
```

## Unity et intégration C#

- [ ] Installer [Unity Hub pour Windows](https://unity.com/download), puis la version exacte de Unity Editor retenue.
- [ ] Vérifier la compatibilité du PC, l’espace disponible et l’activation de la licence. Installer les modules nécessaires à la plateforme choisie.
- [ ] Créer un projet d’essai distinct du futur jeu et vérifier son ouverture, son exécution en Play et sa réouverture.
- [ ] Installer l’extension **Unity de Microsoft** dans VS Code et les dépendances demandées, notamment le SDK .NET, selon la [documentation Microsoft](https://code.visualstudio.com/docs/other/unity).
- [ ] Sélectionner VS Code dans les préférences Unity **External Tools** et vérifier les paquets d’intégration de l’éditeur si nécessaire.
- [ ] Vérifier l’ouverture d’un script d’essai depuis Unity, l’assistance C# et la compilation.

Les versions, le chemin du projet d’essai et sa procédure de lancement sont à consigner dans le README. Le jeu et ses visuels seront conçus après cette phase de configuration. Le futur projet Unity sera créé dans `game/`, en suivant [ARCHITECTURE.md](ARCHITECTURE.md) pour les dossiers et les assemblies.

## Blender, assistants et connexions MCP obligatoires

- [ ] Installer [Blender pour Windows](https://www.blender.org/download/) et vérifier son lancement.
- [ ] Installer **uv / Python**, le package **MCP for Unity** et l’add-on **MCP for Blender** selon [MCP.md](MCP.md).
- [ ] Installer et connecter **Codex** en suivant la [documentation Windows](https://developers.openai.com/codex/windows), dans l’application ou en terminal.
- [ ] Installer et connecter **Claude Code** selon la [documentation officielle](https://code.claude.com/docs/en/overview), avec les instructions Windows PowerShell.
- [ ] Pour les versions en terminal, vérifier `codex --version` et `claude --version` après réouverture du terminal.
- [ ] Ouvrir le dépôt comme espace de travail et vérifier l’accès aux fichiers avec une demande d’analyse sans modification.
- [ ] Dans **Claude Code**, charger le `.mcp.json` du dépôt et vérifier les connexions Unity et Blender.
- [ ] Dans **Codex**, configurer Blender MCP pour la production des assets.
- [ ] Effectuer les essais de lecture et de modification dans les fichiers de test décrits dans [MCP.md](MCP.md).

Un numéro de version ou une entrée MCP ne prouve pas une connexion fonctionnelle. Les sessions Claude et Codex restent successives sur une même scène ou un même fichier.

## Formation à l’oral

- [ ] Vérifier la disponibilité de la conversation vocale temps réel de Codex sur ce compte et ce PC Windows.
- [ ] Tester le micro et la sortie audio avec une question sur Git, sans modification du projet.
- [ ] Garder une conversation de formation dédiée selon [FORMATION.md](FORMATION.md). Si le mode vocal est indisponible, utiliser la même conversation à l’écrit.

## Audio

- [ ] Récupérer la clé Gemini auprès de David et la configurer localement selon [AUDIO.md](AUDIO.md).
- [ ] Vérifier l’accès au modèle audio retenu avec un extrait court, sans intégrer la clé au jeu.
- [ ] Relever Windows et le pilote de la RX 7700 XT 12 Go. L’essai de musique locale est séparé du socle Unity/Blender/MCP et ne doit pas bloquer le démarrage du développement.

## Validation à 11 h 45

- [ ] Dépôt et Project accessibles avec ton compte.
- [ ] Clone local reconnu sur la branche `main` ; identité Git correcte.
- [ ] Commit de document et push vérifiés ensemble ; modification visible sur GitHub.
- [ ] Projet d’essai Unity exécutable et procédure de lancement documentée.
- [ ] Intégration C# fonctionnelle ; Unity MCP et Blender MCP validés dans Claude Code par des appels réels.
- [ ] Blender MCP validé dans Codex pour la production des assets.
- [ ] Accès audio Gemini vérifié ou blocage identifié ; essai local Radeon planifié séparément.
- [ ] Blocages restants identifiés avec le message exact et les tentatives de résolution.

L’installation et ces vérifications restent à effectuer sur ton PC ; elles n’ont pas été exécutées pendant la préparation des supports.

## Configuration retenue

| Élément | Valeur |
|---|---|
| Version de Windows | … |
| Identifiant GitHub | … |
| Chemin local du dépôt | … |
| Version de Unity Editor | … |
| Version de Blender | … |
| Versions des connecteurs MCP / tests de connexion | … |
| GPU et RAM | Radeon RX 7700 XT 12 Go ; 32 Go DDR4 |
| CPU | Ryzen 7 5800X |
| Chemin du projet d’essai | … |
| Claude Code : Unity MCP et Blender MCP | … |
| Codex : Blender MCP et génération d’images | … |
| Codex : conversation vocale de formation | … |
| Modèle audio et essai réalisé (aucune clé) | … |
| Blocages restants | … |
