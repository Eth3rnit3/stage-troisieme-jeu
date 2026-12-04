# Ton atelier sur GitHub

- [Le dépôt privé : fichiers et historique](https://github.com/Eth3rnit3/stage-troisieme-jeu)
- [Ton tableau : les stories et leur avancement](https://github.com/users/Eth3rnit3/projects/2)
- [Le brief pour votre échange de lundi](https://github.com/Eth3rnit3/stage-troisieme-jeu/issues/1)
- [Créer une user story ou signaler un bug](https://github.com/Eth3rnit3/stage-troisieme-jeu/issues/new/choose)

## Lundi après tes croquis

Présente ton idée à ton père. Il te pose des questions de joueur : qu’est-ce que je peux faire ? Qu’est-ce que je cherche à réussir ? Comment je sais si j’ai réussi ?

Complétez l’objectif dans [SPRINT.md](SPRINT.md), puis écrivez ensemble trois à cinq petites stories à partir de tes réponses. Le formulaire te guide : besoin du joueur, critères d’acceptation, démarche et test. Tu définis toi-même les étapes de réalisation.

Choisis une seule étiquette de priorité avec ton père :

- **indispensable** : nécessaire à votre objectif de vendredi ;
- **utile ensuite** : améliore le jeu après les indispensables ;
- **si temps** : une idée que vous pouvez garder pour plus tard.

## Mettre une story sur le tableau

Après avoir créé le ticket, dans la zone **Projects**, sélectionne **Mon jeu — semaine de stage**, puis le statut **À faire**. Si tu ne vois pas ce choix, ouvre le tableau et utilise **Add item**, puis recherche le ticket du dépôt.

Déplace la carte entre les quatre colonnes selon les règles de [SPRINT.md](SPRINT.md). Passer une carte à « Accepté » et fermer son ticket sont deux gestes distincts : fais les deux après validation avec ton père.

## Garder une trace utile

Dans un commentaire de la story, écris simplement :

> J’ai essayé : …
>
> Je m’attendais à : …
>
> J’ai observé : …
>
> Ma question pour le prochain point : …

Ajoute l’étiquette **bloqué** si tu as besoin d’aide pour continuer ; enlève-la quand le problème est résolu. Si tu découvres un problème distinct, crée un ticket **Bug**, relie-le à la story avec son numéro et ajoute-le au tableau.

Le [carnet](CARNET.md) sert à tes apprentissages et à ton bilan. Tu peux y mettre le lien du ticket plutôt que recopier toute la discussion.

## Sauvegarder ton travail avec Git

Sur ton PC Windows, ouvre PowerShell dans le dossier où tu as cloné le projet (voir la [checklist d’installation](INSTALLATION-WINDOWS.md)). Avec ton père la première fois, regarde les fichiers modifiés :

```sh
git status
git diff
```

Ajoute seulement les fichiers que tu veux sauvegarder, en remplaçant les noms ci-dessous par les tiens :

```sh
git add chemin/du/fichier autre/fichier
git commit -m "Décris clairement ton avancée (#numéro-de-story)"
git push
```

Fais une sauvegarde après une avancée que tu peux expliquer. Le numéro de story permet de retrouver son contexte. Utilise une simple référence comme `#3` ; garde la fermeture du ticket pour votre validation ensemble.

Pour cette semaine, vous pouvez travailler sur **main**. Ton père pourra te montrer les branches et les demandes de relecture plus tard, selon ton aisance.

## Accès avec ton compte

Le dépôt et le tableau sont privés. Ton père doit inviter ton compte GitHub comme collaborateur du dépôt avec accès en écriture et t’ajouter au Project avec le rôle **Write**. Ce sont deux accès distincts. Il te montrera ensuite comment connecter les outils à ton compte sur ton PC Windows.
