# Configuration du poste Windows

Cette procédure concerne ton PC personnel. Le dépôt préparé sur le Mac de David est disponible sur GitHub ; tu travailleras sur un clone local sous Windows.

Les versions et les comptes sont confirmés au point de **8 h 30–8 h 45 lundi**. La matinée est consacrée à l’installation et à la validation de l’environnement, avec un point technique à **11 h 45**. Pendant les téléchargements, consulte le [guide des outils](OUTILS.md) et prépare les questions bloquantes.

## Accès et choix de configuration

- [ ] Accès aux installations Windows disponible si une élévation de droits est demandée.
- [ ] Compte GitHub existant identifié ; invitation au [dépôt privé](https://github.com/Eth3rnit3/stage-troisieme-jeu) acceptée.
- [ ] Accès au [Project privé](https://github.com/users/Eth3rnit3/projects/2) vérifié séparément.
- [ ] Version exacte de Unity Editor retenue ; compte et licence Unity vérifiés dans le Hub.
- [ ] Comptes et accès Codex / Claude Code définis ; premier assistant choisi.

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

Les versions, le chemin du projet d’essai et sa procédure de lancement sont à consigner dans le README. Le jeu et ses visuels seront conçus après cette phase de configuration.

## Assistants de développement

- [ ] Installer et connecter **Codex** en suivant la [documentation Windows](https://developers.openai.com/codex/windows), dans l’application ou en terminal.
- [ ] Installer et connecter **Claude Code** selon la [documentation officielle](https://code.claude.com/docs/en/overview), avec les instructions Windows PowerShell.
- [ ] Pour les versions en terminal, vérifier `codex --version` et `claude --version` après réouverture du terminal.
- [ ] Ouvrir le dépôt comme espace de travail et vérifier l’accès aux fichiers avec une demande d’analyse sans modification.

Un numéro de version confirme la présence de la commande, pas l’authentification ni l’accès au projet. Utilise un seul assistant à la fois sur les mêmes fichiers.

## Validation à 11 h 45

- [ ] Dépôt et Project accessibles avec ton compte.
- [ ] Clone local reconnu sur la branche `main` ; identité Git correcte.
- [ ] Commit de document et push vérifiés ensemble ; modification visible sur GitHub.
- [ ] Projet d’essai Unity exécutable et procédure de lancement documentée.
- [ ] Intégration C# fonctionnelle ; premier échange avec un assistant effectué.
- [ ] Blocages restants identifiés avec le message exact et les tentatives de résolution.

L’installation et ces vérifications restent à effectuer sur ton PC ; elles n’ont pas été exécutées pendant la préparation des supports.

## Configuration retenue

| Élément | Valeur |
|---|---|
| Version de Windows | … |
| Identifiant GitHub | … |
| Chemin local du dépôt | … |
| Version de Unity Editor | … |
| Chemin du projet d’essai | … |
| Assistant et connexion vérifiée | … |
| Blocages restants | … |
