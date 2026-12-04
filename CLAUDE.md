# Sessions de développement avec Claude Code

Lire AGENTS.md, README.md et doc/SPRINT.md, puis le ticket en cours.

Claude Code est l’assistant principal pour l’implémentation, l’intégration Unity et les tests. Les connexions `unity` et `blender` sont définies dans .mcp.json et expliquées dans doc/MCP.md. Vérifier leur état et l’application ciblée avant une modification. Utiliser les MCP pour inspecter et piloter les éditeurs ouverts.

Codex assure la production des concepts et des assets selon doc/ASSETS.md, ainsi que les échanges de formation à l’oral selon doc/FORMATION.md. Une conversation explicative sans écriture peut rester ouverte en parallèle du développement Claude. Conserver une frontière de travail claire et éviter les modifications concurrentes d’une même scène ou d’un même fichier Blender.

Travailler sur une étape vérifiable de la story. Expliquer les choix, inspecter les différences, attendre la compilation Unity et contrôler la Console. Ne pas annoncer un test Play ou GPU qui n’a pas été exécuté. La validation finale d’une story appartient au stagiaire et à David.

doc/AUDIO.md définit la production audio, la protection de la clé Gemini et le protocole d’évaluation locale sur Radeon RX 7700 XT. Ne pas intégrer une clé API au jeu ou aux fichiers versionnés.

Le cadre de développement est défini dans doc/ARCHITECTURE.md : projet Unity dans game/, règles et cas d’usage en C# pur, adaptateurs Unity aux frontières, câblage explicite. Avant chaque modification, identifier les couches touchées ; vérifier les dépendances et les tests pertinents avant la démonstration. La documentation technique reste dans doc/.
