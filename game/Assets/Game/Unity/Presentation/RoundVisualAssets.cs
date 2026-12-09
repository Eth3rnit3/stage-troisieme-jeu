using System;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Visuels remplaçables depuis l'Inspecteur. Un champ vide = forme simple provisoire.
    /// Conventions des prefabs : voir doc/ASSETS.md (pivot aux pieds, regard vers la droite, enfants « MainMicro » et « Pied »).
    /// </summary>
    [Serializable]
    public sealed class RoundVisualAssets
    {
        [Tooltip("Terrain complet. Le sol (ligne des pieds) doit être à y = 0 dans le prefab.")]
        public GameObject pitchPrefab;

        [Tooltip("Footballeur du joueur. Pivot aux pieds, regarde vers la droite. Enfants optionnels « MainMicro » et « Pied ».")]
        public GameObject playerPrefab;

        [Tooltip("Footballeur de l'ordinateur. Même convention : il est retourné automatiquement pour regarder vers la gauche.")]
        public GameObject cpuPrefab;

        [Tooltip("Micro, placé dans la main (« MainMicro ») de chaque footballeur.")]
        public GameObject micPrefab;

        [Tooltip("Ballon, pivot au centre, environ 0,7 unité de diamètre.")]
        public GameObject ballPrefab;

        [Tooltip("But vu de côté, ligne de but à x = 0 et filet vers la gauche. Enfant optionnel « Cible » : point visé par le tir.")]
        public GameObject goalPrefab;

        [Tooltip("Police de l'interface. Vide = police intégrée d'Unity.")]
        public Font uiFont;

        public Color playerColor = new Color(0.15f, 0.45f, 1f);
        public Color cpuColor = new Color(0.95f, 0.25f, 0.25f);

        [Tooltip("Effet de but : gerbe de particules dans la cage, aux couleurs du buteur. Voir doc/ASSETS.md, « Effet de but ».")]
        public GoalEffectSettings goalEffect = new GoalEffectSettings();
    }
}
