# Installer ton atelier sur ton PC Windows

Tu travailleras sur **ton ordinateur personnel sous Windows**. Les supports ont été préparés sur le Mac de ton père, puis envoyés sur GitHub : tu dois récupérer ta propre copie sur ton PC.

Fais les choix de version et de comptes avec ton père au point de **8 h 30–8 h 45 lundi**. Ensuite, avance dans cette checklist pendant qu’il travaille. Note les blocages dans ton carnet pour le point de **11 h 45**. Les téléchargements peuvent prendre du temps ; pendant l’attente, lis le [guide des outils](OUTILS.md).

## 1. Vérifier les accès ensemble

- [ ] Tu peux ouvrir ta session Windows et tu as une connexion Internet.
- [ ] Ton père peut t’aider si Windows demande une autorisation d’installation.
- [ ] Tu te connectes à **ton compte GitHub existant**, si tu en as déjà un.
- [ ] Tu acceptes l’invitation au [dépôt privé du stage](https://github.com/Eth3rnit3/stage-troisieme-jeu).
- [ ] Tu peux aussi ouvrir le [tableau privé](https://github.com/users/Eth3rnit3/projects/2). L’accès au dépôt et l’accès au tableau se règlent séparément.
- [ ] Vous choisissez le compte Unity et vérifiez l’activation de la licence dans le Hub.
- [ ] Vous vérifiez les accès autorisés à Codex et Claude Code et choisissez lequel essayer en premier.

Si GitHub affiche une page introuvable, vérifie d’abord le compte connecté et l’invitation avec ton père. Ne crée pas une copie publique du dépôt pour contourner ce problème.

## 2. Installer Git et VS Code

- [ ] Installe **Git for Windows** depuis le [site officiel Git](https://git-scm.com/downloads/win).
- [ ] Installe **Visual Studio Code** depuis le [site officiel VS Code](https://code.visualstudio.com/download).
- [ ] Ouvre VS Code et son terminal intégré avec le menu **Terminal → New Terminal**. Choisis **PowerShell** pour les commandes de cette fiche.
- [ ] Si Git vient d’être installé, ferme puis rouvre VS Code et son terminal avant de le vérifier.

Dans PowerShell :

```powershell
git --version
Get-Location
```

La première commande doit afficher une version de Git ; la seconde montre le dossier courant. Si `git` n’est pas reconnu, note le message exact et vérifie l’installation avec ton père.

## 3. Récupérer le dépôt sur ton PC

**Cloner** veut dire récupérer les fichiers et leur historique depuis GitHub. Tu ne fais cela qu’une fois pour ce dossier.

Les commandes ci-dessous créent un dossier `code` dans ton profil Windows, puis récupèrent le dépôt dedans. Exécute-les une ligne à la fois. Si tu as déjà cloné le projet à cet endroit, ouvre son dossier existant au lieu de recommencer.

```powershell
New-Item -ItemType Directory -Force -Path "$env:USERPROFILE\code"
Set-Location "$env:USERPROFILE\code"
git clone https://github.com/Eth3rnit3/stage-troisieme-jeu.git
Set-Location stage-troisieme-jeu
git status
```

Si une connexion GitHub est demandée, utilise ton compte invité et suis la connexion dans le navigateur. Ne saisis pas le mot de passe GitHub comme mot de passe Git dans le terminal ; demande de l’aide si la connexion ne va pas au bout.

- [ ] Le dossier contient `README.md`, `AGENDA.md`, `OUTILS.md` et les autres supports.
- [ ] `git status` reconnaît le dépôt et indique la branche `main`.
- [ ] Dans VS Code, utilise **File → Open Folder** pour ouvrir `stage-troisieme-jeu`.
- [ ] Tu sais retrouver ce dossier dans l’Explorateur Windows.

Tu peux rouvrir ce dossier plus tard avec :

```powershell
Set-Location "$env:USERPROFILE\code\stage-troisieme-jeu"
```

Avec ton père, configure le nom et l’adresse utilisés pour tes commits. Dans ce dépôt, il peut utiliser `git config --local user.name` et `git config --local user.email` avec tes informations ; vous pouvez choisir l’adresse privée fournie par GitHub dans tes paramètres de messagerie. Vérifiez ensuite :

```powershell
git config --get user.name
git config --get user.email
```

## 4. Installer Unity Hub puis Unity Editor

- [ ] Télécharge **Unity Hub pour Windows** depuis le [site officiel Unity](https://unity.com/download).
- [ ] Installe et ouvre le Hub, puis connecte le compte convenu avec ton père.
- [ ] Dans le Hub, installe la **version exacte de Unity Editor choisie ensemble**. Note-la dans le README. Les exigences de Unity Editor se vérifient aussi : installer le Hub seul ne suffit pas pour créer un jeu.
- [ ] Installe uniquement les modules convenus pour le projet d’essai ; les autres peuvent attendre votre choix de plateforme de démo.
- [ ] Avec ton père, choisis et crée un projet d’essai Unity sur ton PC, distinct de la future création du jeu.
- [ ] Ouvre ce projet depuis le Hub, repère les fenêtres principales et démarre puis arrête **Play**.
- [ ] Ferme puis rouvre le projet pour vérifier que tu sais refaire le lancement.

La version de Windows, la place disponible et les caractéristiques du PC restent à vérifier sur ta machine. Si l’installation n’est pas possible, note le message exact pour le point avec ton père ; continue avec la lecture du guide et les repères GitHub.

## 5. Relier Unity à l’éditeur de code

Vous utiliserez **VS Code** pour lire et écrire le C#. Le langage C# n’est pas une application à télécharger toute seule.

- [ ] Dans VS Code, installe l’extension **Unity publiée par Microsoft**, qui apporte les extensions C# associées. Suis les éventuelles demandes de dépendances indiquées par la [documentation Microsoft](https://code.visualstudio.com/docs/other/unity), notamment le SDK .NET.
- [ ] Dans Unity, choisis VS Code comme éditeur externe dans les préférences **External Tools**.
- [ ] Si l’intégration ne fonctionne pas, vérifiez ensemble les paquets d’intégration de l’éditeur selon la documentation Microsoft.
- [ ] Vérifie qu’un script d’essai ouvert depuis Unity s’affiche dans VS Code et que l’aide C# fonctionne. Le code du vrai jeu viendra après les croquis et les stories.

## 6. Installer les assistants IA

Vous pouvez préparer les deux outils, puis faire une première demande avec un seul assistant à la fois.

- [ ] **Codex** : avec ton père, suis le [guide officiel Windows](https://developers.openai.com/codex/windows) pour installer l’application ou la version en terminal et connecter le compte convenu. Ouvre le dossier local du dépôt comme espace de travail.
- [ ] **Claude Code** : suis le [guide officiel](https://code.claude.com/docs/en/overview), onglet Windows PowerShell, puis connecte le compte convenu. Git for Windows a été installé à l’étape 2.
- [ ] Si vous utilisez les versions en terminal, rouvre PowerShell après installation puis vérifie `codex --version` et `claude --version`. La présence d’un numéro de version ne vérifie pas encore la connexion au compte.
- [ ] Depuis le dossier du dépôt, lance l’assistant choisi et demande-lui d’expliquer les supports **sans modifier les fichiers**. Le [guide des outils](OUTILS.md) propose des demandes de départ.

Les téléchargements et les connexions se feront sur ton PC. Aucun de ces outils n’a été installé ni testé sur ton ordinateur pendant la préparation de cette fiche.

## À montrer à 11 h 45

- [ ] Tu ouvres le dépôt et le tableau avec ton compte GitHub.
- [ ] Tu retrouves le dossier local et sais expliquer `git status`.
- [ ] Ton père vérifie avec toi un petit commit de document et son envoi avec `git push` : la modification est visible sur GitHub.
- [ ] Tu relances le projet d’essai Unity, puis démarres et arrêtes Play.
- [ ] Tu sais demander une explication à un assistant et tu distingues ce qu’il a expliqué de ce qu’il a réellement testé.
- [ ] Vous complétez la procédure exacte de lancement dans le README et notez ce qui reste à débloquer.

## Tes informations de configuration

| Élément | À compléter sur ton PC |
|---|---|
| Version de Windows | … |
| Identifiant GitHub | … |
| Chemin local du dépôt | … |
| Version exacte de Unity Editor | … |
| Chemin du projet d’essai | … |
| Assistant essayé et connexion vérifiée | … |
| Prochaine question pour ton père | … |
