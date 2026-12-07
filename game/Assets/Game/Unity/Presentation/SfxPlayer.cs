using UnityEngine;

namespace Game.Unity.Presentation
{
    public sealed class SfxPlayer
    {
        readonly AudioSource source;

        public SfxPlayer(AudioSource source)
        {
            this.source = source;
        }

        public void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null && source != null) source.PlayOneShot(clip, volume);
        }
    }
}
