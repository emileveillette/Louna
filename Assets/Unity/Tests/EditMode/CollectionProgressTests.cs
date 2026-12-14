using System;
using Louna.Gameplay.Collectibles;
using NUnit.Framework;

namespace Louna.Gameplay.Tests
{
    public class CollectionProgressTests
    {
        [Test]
        public void StartsEmpty()
        {
            var progress = new CollectionProgress(50);

            Assert.AreEqual(0, progress.Count);
            Assert.AreEqual(0f, progress.Normalized);
            Assert.IsFalse(progress.IsComplete);
        }

        [Test]
        public void EachAdd_FillsOneFiftieth()
        {
            var progress = new CollectionProgress(50);

            Assert.IsTrue(progress.Add());
            Assert.AreEqual(1, progress.Count);
            Assert.AreEqual(0.02f, progress.Normalized, 1e-6f);
        }

        [Test]
        public void FiftyAdds_Completes()
        {
            var progress = new CollectionProgress(50);
            for (int i = 0; i < 50; i++)
            {
                progress.Add();
            }

            Assert.IsTrue(progress.IsComplete);
            Assert.AreEqual(1f, progress.Normalized);
        }

        [Test]
        public void AddAfterComplete_IsRefused_AndNeverOverfills()
        {
            var progress = new CollectionProgress(2);
            progress.Add();
            progress.Add();

            Assert.IsFalse(progress.Add());
            Assert.AreEqual(2, progress.Count);
            Assert.AreEqual(1f, progress.Normalized);
        }

        [Test]
        public void GoalBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CollectionProgress(0));
        }
    }
}
