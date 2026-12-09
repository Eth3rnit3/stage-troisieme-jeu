namespace Game.Application
{
    /// <summary>Mémorise le réglage du volume d'un lancement à l'autre.</summary>
    public interface IVolumeStore
    {
        /// <summary>Réglage enregistré, ou <see cref="VolumeSetting.Default"/> s'il n'y en a pas.</summary>
        VolumeSetting Load();

        void Save(VolumeSetting setting);
    }
}
