using System;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class TimingWindowsTests
    {
        [TestCase(0.0, Judgement.Perfect)]
        [TestCase(-0.05, Judgement.Perfect)]
        [TestCase(0.05, Judgement.Perfect)]
        [TestCase(0.08, Judgement.Ok)]
        [TestCase(-0.12, Judgement.Ok)]
        [TestCase(0.13, Judgement.Miss)]
        [TestCase(-0.5, Judgement.Miss)]
        public void Judge_ClassesOffsetByWindow(double offset, Judgement expected)
        {
            var windows = new TimingWindows(0.05, 0.12);
            Assert.AreEqual(expected, windows.Judge(offset));
        }

        [Test]
        public void Constructor_RejectsOkWindowSmallerThanPerfect()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TimingWindows(0.1, 0.05));
        }
    }
}
