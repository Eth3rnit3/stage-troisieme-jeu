# Formation avec Codex à l’oral

Utilise une conversation Codex dédiée aux questions de formation, que tu peux garder ouverte pendant la semaine. Le temps réel permet un échange oral sur Git, C#, Unity, les MCP ou l’architecture, sans interrompre le fil de développement dans Claude Code. La disponibilité du mode vocal sur ton compte et ton PC Windows sera vérifiée lundi ; les mêmes échanges restent possibles à l’écrit.

## Deux usages distincts

- **Claude Code** : implémentation de la story, intégration et tests.
- **Codex — formation** : explications, questions-réponses, analyse d’un raisonnement ou d’une erreur, sans modification du projet.
- **Codex — production** : concepts et assets, dans une session de travail identifiée, selon [ASSETS.md](ASSETS.md).

La conversation de formation peut rester ouverte pendant une session de développement Claude. Les changements sur un même fichier ou une même scène restent réservés à un seul assistant à la fois.

## Contexte de départ

> Tu m’accompagnes pendant un stage de développement Unity. Je suis à l’aise avec l’informatique. Réponds directement, avec les termes techniques utiles et des exemples concrets. Pour cet échange, explique et discute sans modifier les fichiers ni exécuter d’action d’écriture. Si je fais référence au code, demande le contexte nécessaire avant de conclure.

Claude Code et Codex n’ont pas automatiquement le même historique de conversation. Fournis le numéro de story, l’extrait pertinent ou le message d’erreur pour une question liée au projet. Un conseil discuté à l’oral n’est pas encore un changement implémenté ou testé.

## Exemples de questions

- « J’ai enregistré le fichier mais GitHub ne montre pas la modification. Où intervient le commit, et où intervient le push ? »
- « Qu’est-ce que `git add` sélectionne exactement ? Qu’est-ce qui se passe si je modifie encore le fichier après ? »
- « Pourquoi cette règle appartient-elle au domaine plutôt qu’à un MonoBehaviour ? »
- « Voici mon hypothèse sur cette erreur de compilation. Est-ce qu’elle tient, et quel test permettrait de la vérifier ? »
- « Compare ces deux façons de faire et explique le compromis pour ce prototype. »

Tu peux approfondir ou demander un autre exemple dans la même conversation. Si une décision influe sur le développement, reporte la conclusion utile dans le ticket ou dans [ARCHITECTURE.md](ARCHITECTURE.md), puis reprends son implémentation avec Claude Code. Les questions qui restent bloquantes sont traitées avec David au point technique.

## Vérification du poste

- [ ] Conversation vocale temps réel disponible dans Codex sur le compte et le PC Windows.
- [ ] Micro et sortie audio opérationnels, avec une question de test.
- [ ] Demande d’explication sans modification du projet vérifiée.

Cette vérification porte sur le poste du stagiaire ; elle n’a pas été effectuée pendant la préparation des supports.
