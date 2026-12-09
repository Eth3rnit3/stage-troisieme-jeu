using Game.Application;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>Réglage du volume : pourcentage borné, conversion en volume 0–1 et muet qui garde le pourcentage.</summary>
    public class VolumeSettingTests
    {
        [Test]
        public void Default_Is80Percent_WithSound()
        {
            VolumeSetting setting = VolumeSetting.Default;
            Assert.AreEqual(80, setting.Percent);
            Assert.IsFalse(setting.Muted);
            Assert.AreEqual(0.8f, setting.Volume, 1e-6f);
            Assert.AreEqual("80 %", setting.Label);
        }

        [TestCase(0, 0f)]
        [TestCase(35, 0.35f)]
        [TestCase(100, 1f)]
        [TestCase(-20, 0f)]
        [TestCase(250, 1f)]
        public void Percent_IsClampedAndConvertedToVolume(int percent, float expectedVolume)
        {
            var setting = new VolumeSetting(percent, false);
            Assert.That(setting.Percent, Is.InRange(0, 100));
            Assert.AreEqual(expectedVolume, setting.Volume, 1e-6f);
        }

        [TestCase(0f, 0)]
        [TestCase(0.004f, 0)]
        [TestCase(0.006f, 1)]
        [TestCase(0.8f, 80)]
        [TestCase(1f, 100)]
        [TestCase(1.7f, 100)]
        [TestCase(-0.3f, 0)]
        [TestCase(float.NaN, 0)]
        public void PercentFromVolume_RoundsAndClamps(float volume, int expectedPercent)
        {
            Assert.AreEqual(expectedPercent, VolumeSetting.PercentFromVolume(volume));
        }

        [Test]
        public void ToggleMute_SilencesThenRestoresSamePercent()
        {
            VolumeSetting muted = new VolumeSetting(60, false).ToggleMute();
            Assert.IsTrue(muted.Muted);
            Assert.AreEqual(0f, muted.Volume);
            Assert.AreEqual(60, muted.Percent, "Le pourcentage est conservé pendant le muet.");
            Assert.AreEqual("Muet", muted.Label);

            VolumeSetting restored = muted.ToggleMute();
            Assert.IsFalse(restored.Muted);
            Assert.AreEqual(0.6f, restored.Volume, 1e-6f);
            Assert.AreEqual(new VolumeSetting(60, false), restored);
        }

        [Test]
        public void WithPercent_UnmutesAndClamps()
        {
            VolumeSetting setting = new VolumeSetting(60, true).WithPercent(130);
            Assert.IsFalse(setting.Muted, "Bouger le curseur rétablit le son.");
            Assert.AreEqual(100, setting.Percent);
            Assert.AreEqual(1f, setting.Volume, 1e-6f);
        }

        [Test]
        public void Equality_ComparesPercentAndMute()
        {
            Assert.AreEqual(new VolumeSetting(40, true), new VolumeSetting(40, true));
            Assert.AreNotEqual(new VolumeSetting(40, true), new VolumeSetting(40, false));
            Assert.AreNotEqual(new VolumeSetting(40, false), new VolumeSetting(41, false));
        }
    }
}
