# Instructions pour les assistants

## Cadre

Stage de troisième : prototype Unity conçu à partir des croquis du stagiaire. Les supports s’adressent à une personne à l’aise avec l’informatique : ton direct et technique, tutoiement, sans infantilisation. Consulter README.md, doc/SPRINT.md, doc/ASSETS.md et les tickets concernés avant de travailler.

## Répartition

- Claude Code conduit les sessions de développement principales : C#, scènes Unity, intégration et tests, avec Unity MCP et Blender MCP.
- Codex intervient sur les concepts et les assets, notamment via Blender MCP, et sur la formation à l’oral dans une conversation dédiée. Suivre doc/ASSETS.md, doc/AUDIO.md et doc/FORMATION.md.
- Le stagiaire décide du concept, des priorités et des choix artistiques. Partir de ses croquis avant la production des assets du jeu.

## Exécution

- Délimiter les fichiers et la story concernés ; préserver les modifications existantes.
- Vérifier le projet Unity ou le fichier Blender actif avant une opération MCP. Ne pas travailler simultanément avec un autre assistant sur les mêmes scènes ou fichiers.
- Après modification Unity, attendre la compilation, lire la Console et vérifier le comportement pertinent ; distinguer un test exécuté d’une procédure proposée.
- Consigner les essais et les résultats dans les tickets. Ne pas passer une story en Accepté à la place du stagiaire et de David.
- Ne pas exposer ni versionner les clés API. Produire les audios hors du runtime du jeu ; ne livrer aucune clé avec le build.

L’installation sur le PC Windows et les connexions MCP sont à réaliser sur ce PC ; la présence des fichiers de configuration ne prouve pas qu’elles fonctionnent.

## Structure et clean architecture

- La documentation va dans doc/ ; lire doc/ARCHITECTURE.md avant une modification de code ou de structure.
- Le projet Unity sera créé dans game/ ; les sources des assets vont dans art/. Ne pas créer de gameplay avant les croquis et les stories.
- Domain et Application restent en C# pur, sans UnityEngine/UnityEditor. Application dépend de Domain ; les adaptateurs Unity dépendent du cœur.
- Les entrées et vues restent dans Presentation, les accès techniques dans Infrastructure, le câblage dans Bootstrap. Éviter les appels directs entre Presentation et Infrastructure.
- À la création du projet, appliquer les frontières d’assemblies définies dans doc/ARCHITECTURE.md. Tester les règles modifiées et vérifier l’intégration Unity.
- Justifier toute nouvelle dépendance ou abstraction par le besoin de la story. Consigner les décisions structurelles dans doc/ARCHITECTURE.md et le ticket.

## Échanges de formation

Quand l’utilisateur demande une explication ou une discussion de formation, répondre avec un ton technique et direct, sans modifier le projet ni exécuter d’action d’écriture sauf demande explicite. Demander le contexte utile pour une question liée au code ; ne pas supposer que l’historique de Claude Code est partagé. Les échanges de formation peuvent se dérouler en parallèle d’un développement Claude, sans modifications concurrentes. Distinguer une hypothèse discutée, une modification implémentée et un test exécuté.
