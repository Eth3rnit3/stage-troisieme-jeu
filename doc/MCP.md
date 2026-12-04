# Unity et Blender via MCP

**Configuration requise pour le stage : Unity MCP et Blender MCP dans Claude Code.** Codex dispose aussi du MCP Blender pour produire les assets 3D. Ces connexions font partie de la validation de l’environnement du lundi.

MCP donne à l’assistant des outils pour inspecter et piloter l’application ouverte. Installer Unity ou Blender ne suffit pas : il faut le connecteur dans l’application, son serveur et la configuration du client IA.

## Préparation commune sur Windows

Installer Git, Claude Code, Codex, Unity et Blender selon [INSTALLATION-WINDOWS.md](INSTALLATION-WINDOWS.md). Installer également **uv**, qui fournit `uvx` pour lancer les serveurs Python isolément :

```powershell
winget install --id=astral-sh.uv -e
```

Rouvrir le terminal, puis vérifier :

```powershell
uv --version
uvx --version
uv python install 3.12
```

La méthode WinGet est documentée par [Astral](https://docs.astral.sh/uv/getting-started/installation/). Si WinGet est indisponible, utiliser l’autre méthode Windows de cette page. Python 3.12 est la base retenue pour cette configuration ; les deux connecteurs demandent au minimum Python 3.10.

## Claude Code : configuration du dépôt

Le fichier [`.mcp.json`](../.mcp.json) fournit deux entrées :

| Nom | Transport | Connexion |
|---|---|---|
| `unity` | HTTP | `http://localhost:8080/mcp`, serveur lancé depuis Unity. |
| `blender` | stdio | `uvx --python 3.12 mcp-for-blender`, lancé par Claude Code ; il communique avec l’add-on Blender. |

Depuis le dépôt, lancer `claude`, accepter la confiance dans le projet et les serveurs après lecture de la configuration, puis vérifier `/mcp` ou :

```powershell
claude mcp list
claude mcp get unity
claude mcp get blender
```

L’approbation locale est normale pour un `.mcp.json` cloné ; elle n’est pas enregistrée à la place de l’utilisateur. Une entrée déclarée n’est pas une preuve de connexion : vérifier ensuite un appel réel. [Documentation Claude Code](https://code.claude.com/docs/en/mcp).

## Unity : installation du connecteur et du serveur

Connecteur retenu : **MCP for Unity de CoplayDev**, un projet communautaire. Dans le projet d’essai, ouvrir **Window → Package Manager → Add package from git URL** et utiliser :

```text
https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main
```

Après import, ouvrir **Window → MCP for Unity**. Vérifier les dépendances avec l’assistant de configuration, sélectionner le transport HTTP et démarrer le serveur local. L’URL doit correspondre à `.mcp.json`. Le configurateur intégré peut aussi connecter Claude Code ; éviter alors une deuxième entrée pour le même serveur.

Conserver l’éditeur ouvert, attendre la fin de compilation et vérifier le statut **Connected**. En cas de port occupé, choisir un autre port dans Unity et reporter la même URL dans `.mcp.json`. Consigner la version installée avant de commencer le sprint. [Installation du projet](https://coplaydev.github.io/unity-mcp/getting-started/install).

## Blender : installation du connecteur et du serveur

Installer [Blender pour Windows](https://www.blender.org/download/), puis installer l’add-on du projet communautaire [MCP for Blender d’ahujasid](https://github.com/ahujasid/mcp-for-blender) :

```powershell
uvx --python 3.12 mcp-for-blender install-addon
```

Dans Blender, activer **Interface: MCP for Blender** dans **Edit → Preferences → Add-ons**. Relancer Blender si l’add-on n’apparaît pas. Dans la barre latérale de la vue 3D (`N`), vérifier le panneau **MCP for Blender** et démarrer le serveur s’il n’est pas déjà actif.

La liaison utilise par défaut `localhost:9876`. L’entrée stdio de Claude est déjà fournie. Si l’installation automatique de l’add-on ne trouve pas Blender, suivre la procédure manuelle du dépôt officiel du connecteur. Consigner les versions du serveur et de l’add-on.

## Codex : accès à Blender pour les assets

Ajouter le serveur sur le PC Windows avec la commande suivante, ou fusionner [l’exemple TOML](../config/codex-mcp.example.toml) avec la configuration existante :

```powershell
codex mcp add blender -- uvx --python 3.12 mcp-for-blender
codex mcp list
```

Redémarrer la session Codex après configuration. Si `uvx` est introuvable depuis une application graphique, récupérer son chemin avec `Get-Command uvx` et utiliser le chemin complet dans la configuration. Les options de la commande sont vérifiables avec `codex mcp add --help`.

Claude pilote le développement Unity ; Codex utilise Blender pour les assets. Les sessions restent successives sur une même scène ou un même fichier. Fermer la session MCP Blender de l’autre assistant avant de basculer, puis vérifier le fichier actif.

## Validation de bout en bout

Effectuer ces essais dans le **projet Unity d’essai** et un **fichier Blender de test**, sans commencer le jeu :

| Liaison | Vérification demandée à l’assistant | Résultat attendu |
|---|---|---|
| Claude → Unity | Lire la scène active, sa hiérarchie et la Console. | Le nom de scène et les objets correspondent à l’éditeur ouvert. |
| Claude → Unity | Créer un objet de test, changer sa position, relire sa transformation puis le supprimer. | Action visible dans l’éditeur, valeur relue correcte, pas d’erreur de compilation. |
| Claude → Blender | Lire les objets du fichier actif ; créer, déplacer puis supprimer un objet de test. | Noms et transformation cohérents avec Blender. |
| Codex → Blender | Après déconnexion de Claude, relire les objets et effectuer le même essai. | La seconde session agit sur le bon fichier, sans conflit. |

Le statut connecté seul ne valide pas ces essais. Noter l’action, le résultat observé et le message exact en cas d’échec. Après une modification C#, attendre la compilation et vérifier la Console ; pour le jeu, vérifier aussi le comportement en Play.

Ces serveurs restent sur **localhost**. Le pont Blender permet l’exécution de Python : ne pas exposer son port au réseau. Aucun appel n’est nécessaire vers le Mac de David. Les connexions et essais sur le PC Windows restent à réaliser lundi.

## Diagnostic rapide

- **Unity non connecté** : vérifier serveur démarré, URL/port, import du package et erreurs de compilation.
- **Blender non connecté** : vérifier add-on activé, serveur démarré, fichier actif et autre session MCP fermée.
- **`uvx` introuvable** : rouvrir le client après installation ou renseigner son chemin complet.
- **Mauvais projet ou fichier** : relire le nom et le chemin avant toute modification.
