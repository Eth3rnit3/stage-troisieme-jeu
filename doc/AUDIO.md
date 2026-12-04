# Production audio — API Gemini et option locale

Les sons sont générés pendant la production, puis importés comme fichiers dans Unity. Le jeu livré n’a pas besoin de la clé API. La clé Gemini sera transmise par David ; le choix du modèle dépend du type d’audio et des accès disponibles sur le compte.

## Choisir selon le besoin

| Besoin | Voie proposée | Ce qu’il faut vérifier |
|---|---|---|
| Répliques et voix | Gemini TTS. | Texte, voix, langue et style ; accès au modèle sur le compte. |
| Musique et ambiance musicale | Lyria via la Gemini API, ou ACE-Step en local. | Modèle disponible, durée, instrumentation et aptitude à boucler. |
| Bruitages ponctuels | Outil adapté à choisir selon le son recherché, ou création/enregistrement. | Ne pas assimiler un modèle de parole ou de musique à un générateur de bruitages. |

La documentation Google distingue [la synthèse vocale Gemini](https://ai.google.dev/gemini-api/docs/speech-generation) et [la musique avec Lyria](https://ai.google.dev/gemini-api/docs/music-generation). Un accès à un modèle ne garantit pas l’accès à tous les autres. Vérifier le modèle autorisé et le coût avec David avant une série de générations.

## Clé API sur le poste

Copier [`.env.example`](../.env.example) vers `.env`, puis renseigner la clé **localement**. `.env` est exclu de Git. Les scripts devront charger ce fichier explicitement ou lire `GEMINI_API_KEY` dans l’environnement ; il n’est pas chargé automatiquement par tous les clients.

Ne pas placer la clé dans un script C#, une scène, un asset Unity, un ticket ou une configuration MCP versionnée. Seuls les fichiers audio et leurs paramètres de production rejoignent le projet.

Premier essai : générer un extrait court adapté au besoin, l’écouter et vérifier son import dans Unity. Consigner le modèle réellement utilisé et le résultat. Aucun appel payant ni génération n’a été effectué pendant la préparation des supports.

## Poste disponible

| Composant | Configuration communiquée |
|---|---|
| CPU | AMD Ryzen 7 5800X |
| Carte mère | ASRock B550M Phantom Gaming 4 |
| GPU | ASRock Radeon RX 7700 XT Challenger OC, **12 Go de VRAM** |
| RAM | Corsair Vengeance LPX, **32 Go DDR4 3200 MHz** |
| Windows et pilote Radeon | Versions à relever sur le PC |

## Musique locale : piste retenue pour un essai

**Premier candidat : [acestep.cpp](https://github.com/ServeurpersoCom/acestep.cpp), avec son backend Vulkan.** C’est une implémentation indépendante d’ACE-Step 1.5. Le projet fournit une voie Windows AMD/Intel via Vulkan, sans dépendance à CUDA. Sa [documentation technique](https://github.com/ServeurpersoCom/acestep.cpp/blob/master/docs/ARCHITECTURE.md) décrit la compilation Windows et les backends.

Avec 12 Go de VRAM et 32 Go de RAM, cette voie est une candidate raisonnable à tester sur ce PC ; ce n’est pas encore un résultat mesuré. Commencer avec le modèle turbo quantifié et le petit modèle de langage 0,6B, un seul extrait instrumental court à la fois. Les modèles et binaires restent dans un dossier d’outils séparé du dépôt du jeu.

Alternative : [ACE-Step 1.5 en Python](https://github.com/ACE-Music/ACE-Step-1.5). Son [guide d’installation](https://github.com/ACE-Music/ACE-Step-1.5/blob/main/docs/en/INSTALL.md) et son [lanceur ROCm Windows](https://github.com/ACE-Music/ACE-Step-1.5/blob/main/start_gradio_ui_rocm.bat) mentionnent explicitement la RX 7700 XT (`gfx1101`). Cette voie demande un environnement ROCm/PyTorch cohérent ; la prise en charge annoncée par le projet ne vaut pas validation sur cette machine. Vérifier également la [matrice AMD actuelle](https://rocm.docs.amd.com/en/latest/compatibility/compatibility-matrix.html) pour les versions retenues.

## Protocole d’essai sur le PC

1. Relever Windows, le pilote AMD, la VRAM disponible et l’espace disque.
2. Suivre la distribution Windows ou la compilation Vulkan documentée par `acestep.cpp` ; consigner la version et les modèles téléchargés. Une compilation nécessite les outils C++ et le SDK Vulkan indiqués dans cette documentation.
3. Vérifier dans les logs que le backend utilise la Radeon, et ne fonctionne pas uniquement sur CPU.
4. Générer un extrait instrumental court, puis relever temps de génération, mémoire utilisée, stabilité et qualité sonore.
5. Exporter le fichier et vérifier sa lecture et son import Unity. Tester les raccords si une boucle est nécessaire.

Limiter ce diagnostic local à environ 30 minutes après les installations, hors temps de téléchargement. S’il exige des correctifs ou une configuration disproportionnée pour la semaine, conserver la voie API et reporter l’expérimentation locale. La production audio démarre après définition du besoin ; elle n’est pas un préalable au premier gameplay jouable.

Le succès attendu est un fichier exploitable produit sur cette configuration, pas seulement une interface démarrée. Aucun débit de génération ni fonctionnement GPU n’est garanti avant cet essai.
