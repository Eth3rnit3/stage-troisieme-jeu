using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Ce que <see cref="StageView"/> met en scène pour un match : les deux combattants (prefab de la tenue et sens du
    /// regard natif) et la map (décor et but). Un champ vide = forme provisoire dessinée par code.
    /// </summary>
    public sealed class StageCast
    {
        public GameObject PlayerPrefab;
        /// <summary>+1 si le prefab du joueur regarde vers la droite tel qu'il s'affiche, -1 vers la gauche.</summary>
        public int PlayerNativeFacing = 1;
        public GameObject CpuPrefab;
        public int CpuNativeFacing = 1;
        public GameObject DecorPrefab;
        public GameObject GoalPrefab;
        /// <summary>
        /// Cinématique de but final de la tenue du joueur contre le personnage de l'ordi (fichier de StreamingAssets,
        /// null = aucune) ; et inversement pour l'ordi.
        /// </summary>
        public string PlayerFinalGoalCinematic;
        public string CpuFinalGoalCinematic;
        /// <summary>Instants (s) de la frappe (x) et du filet (y) dans la cinématique de la tenue du joueur ; idem pour l'ordi.</summary>
        public Vector2 PlayerFinalGoalSoundTimes = DefaultSoundTimes;
        public Vector2 CpuFinalGoalSoundTimes = DefaultSoundTimes;

        static Vector2 DefaultSoundTimes => new Vector2((float)FinalGoalCinematic.KickSeconds, (float)FinalGoalCinematic.ImpactSeconds);
        static Vector2 SoundTimes(OutfitAsset outfit) => outfit != null
            ? new Vector2(outfit.finalGoalKickSeconds, outfit.finalGoalImpactSeconds) : DefaultSoundTimes;

        /// <summary>
        /// Mise en scène des combattants <paramref name="player"/> et <paramref name="cpu"/> (tenues des personnages
        /// <paramref name="playerCharacterId"/> et <paramref name="cpuCharacterId"/>) sur la map <paramref name="map"/>.
        /// </summary>
        public static StageCast For(OutfitAsset player, string playerCharacterId, OutfitAsset cpu, string cpuCharacterId,
            MapAsset map, RoundVisualAssets visuals) => new StageCast
        {
            PlayerPrefab = player?.prefab,
            PlayerNativeFacing = player != null ? player.NativeFacingSign : 1,
            CpuPrefab = cpu?.prefab,
            CpuNativeFacing = cpu != null ? cpu.NativeFacingSign : 1,
            PlayerFinalGoalCinematic = player?.FinalGoalCinematicAgainst(cpuCharacterId),
            CpuFinalGoalCinematic = cpu?.FinalGoalCinematicAgainst(playerCharacterId),
            PlayerFinalGoalSoundTimes = SoundTimes(player),
            CpuFinalGoalSoundTimes = SoundTimes(cpu),
            DecorPrefab = map != null ? map.decorPrefab : visuals.pitchPrefab,
            GoalPrefab = map != null && map.goalPrefab != null ? map.goalPrefab : visuals.goalPrefab,
        };
    }
}
