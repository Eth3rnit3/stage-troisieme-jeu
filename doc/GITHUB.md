# Workflow Git et GitHub

[Dépôt privé](https://github.com/Eth3rnit3/stage-troisieme-jeu) · [Tableau du projet](https://github.com/users/Eth3rnit3/projects/2) · [Brief de conception](https://github.com/Eth3rnit3/stage-troisieme-jeu/issues/1) · [Créer un ticket](https://github.com/Eth3rnit3/stage-troisieme-jeu/issues/new/choose)

## Définir les stories

Lundi après les croquis, présente le concept et l’expérience visée. L’échange avec David sert à préciser le besoin du joueur, le périmètre réaliste et les critères de réussite.

Consignez l’objectif dans [SPRINT.md](SPRINT.md), puis rédigez trois à cinq stories. Le formulaire distingue le besoin, les critères d’acceptation, la démarche technique et le scénario de test.

Chaque story reçoit une seule priorité :

- **indispensable** : nécessaire à l’objectif du sprint ;
- **utile ensuite** : amélioration à prendre après les indispensables ;
- **si temps** : fonctionnalité optionnelle, reportable après le stage.

Dans le ticket, associe le Project **Stage — prototype Unity** et le statut **À faire**. Tu peux aussi ajouter le ticket depuis le tableau avec **Add item**. Les règles de passage entre les colonnes sont dans [SPRINT.md](SPRINT.md).

## Documenter le développement

Les commentaires servent à conserver les informations utiles à la reprise et au diagnostic :

> Contexte / story : …
>
> Modification ou hypothèse testée : …
>
> Résultat attendu / observé : …
>
> Question ou prochaine action : …

L’étiquette **bloqué** signale un problème à traiter au point technique. Retire-la une fois le problème résolu. Un bug distinct fait l’objet d’un ticket avec les étapes de reproduction et une référence à la story concernée (`#numéro`). Ajoute-le au tableau et convenez de sa priorité.

Après les tests de développement, la story passe en **À valider**. La démonstration et la vérification des critères permettent de la passer en **Accepté**, puis de fermer le ticket. Ces deux opérations restent manuelles.

## Qualité et architecture

Chaque story respecte les [critères communs de livraison](ARCHITECTURE.md#critères-communs-de-livraison). Dans la démarche technique, préciser les couches concernées et la vérification prévue. Les décisions structurelles sont consignées avec le lien du ticket dans le document d’architecture.

## Commits et synchronisation

Depuis PowerShell, dans le dossier du dépôt sur ton PC Windows :

```powershell
git status
git diff
```

Sélectionne les fichiers concernés par une avancée cohérente, puis crée un commit et envoie-le sur GitHub. Adapte les chemins et le numéro de story :

```powershell
git add chemin/du/fichier autre/fichier
git diff --cached
git commit -m "Décrire la modification (#numéro-de-story)"
git push
```

Le commit conserve une étape dans l’historique ; le push la synchronise avec GitHub. Référence la story sans fermeture automatique : sa validation intervient pendant le point technique. Pour cette semaine, le travail peut se faire sur **main** ; l’usage de branches et de pull requests pourra être introduit selon les besoins.

## Accès

Le dépôt et le Project sont privés. Ton compte doit disposer d’un accès en écriture au dépôt et du rôle **Write** sur le Project. Les deux autorisations se configurent séparément. Les connexions Git et les assistants IA seront configurés sur ton PC Windows (voir [INSTALLATION-WINDOWS.md](INSTALLATION-WINDOWS.md)).
