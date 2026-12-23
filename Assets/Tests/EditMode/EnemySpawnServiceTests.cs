using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class EnemySpawnServiceTests
    {
        private const float SpawnX = 503f; // 480 + 22 + 1

        [Test]
        public void AT_A40_NoAliveCap_ThirdSpawnSucceeds()
        {
            var s = new EnemySpawnService();
            s.Reset();
            var rng = new SequenceRandom();
            Assert.IsTrue(s.TrySpawn(0f, false, SpawnX, rng));
            s.MoveAll(300f);
            Assert.IsTrue(s.TrySpawn(0f, false, SpawnX, rng));
            s.MoveAll(300f);
            Assert.IsTrue(s.TrySpawn(0f, false, SpawnX, rng));
            Assert.AreEqual(3, s.Alive.Count);
        }

        [Test]
        public void AT_A41_TooClose_Rejected()
        {
            var s = new EnemySpawnService();
            s.Reset();
            s.SpawnDefined(new MobState { Lane = Lane.High, Color = LightColor.Red, X = SpawnX - 100f });
            Assert.IsFalse(s.TrySpawn(0f, false, SpawnX, new SequenceRandom()));
            Assert.AreEqual(1, s.Alive.Count);
        }

        [Test]
        public void AT_A42_GapExactly280_Accepted()
        {
            var s = new EnemySpawnService();
            s.Reset();
            s.SpawnDefined(new MobState { Lane = Lane.Low, Color = LightColor.Red, X = SpawnX - 280f });
            Assert.IsTrue(s.TrySpawn(0f, false, SpawnX, new SequenceRandom()));
            Assert.AreEqual(2, s.Alive.Count);
        }

        [Test]
        public void AT_A42b_ExtraGapFromRandom_IsAdded()
        {
            var s = new EnemySpawnService();
            s.Reset();
            s.SpawnDefined(new MobState { Lane = Lane.Low, Color = LightColor.Red, X = SpawnX - 280f });
            var rng = new SequenceRandom();
            rng.Values.Enqueue(1f); // 280 + 320 = 600
            Assert.IsFalse(s.TrySpawn(0f, false, SpawnX, rng));
        }

        [Test]
        public void AT_A43_BossActive_NoSpawn()
        {
            var s = new EnemySpawnService();
            s.Reset();
            Assert.IsFalse(s.TrySpawn(0f, true, SpawnX, new SequenceRandom()));
            Assert.AreEqual(0, s.Alive.Count);
        }

        [Test]
        public void AT_A44_ResumeDistance_Gates()
        {
            var s = new EnemySpawnService();
            s.Reset();
            s.SetResumeAt(1000f);
            Assert.IsFalse(s.TrySpawn(999f, false, SpawnX, new SequenceRandom()));
            Assert.IsTrue(s.TrySpawn(1000f, false, SpawnX, new SequenceRandom()));
        }

        [Test]
        public void AT_A45_ClearWithoutScore_LeavesKillScoreAlone()
        {
            var s = new EnemySpawnService();
            s.Reset();
            var score = new ScoreService();
            score.Reset();
            score.AddKill(3);
            s.TrySpawn(0f, false, SpawnX, new SequenceRandom());
            s.ClearWithoutScore();
            Assert.AreEqual(0, s.Alive.Count);
            Assert.AreEqual(3, score.KillScore);
        }

        [Test]
        public void AT_A46_MoveLeft_DecreasesX()
        {
            var m = new MobState { X = 100f, Heading = MobHeading.Left };
            m.Move(6f);
            Assert.AreEqual(94f, m.X);
        }

        [Test]
        public void AT_A47_MoveRight_IncreasesX()
        {
            var m = new MobState { X = 100f, Heading = MobHeading.Right };
            m.Move(6f);
            Assert.AreEqual(106f, m.X);
        }

        [Test]
        public void AT_A48_RemovePastLeftEdge_OnlyFullyOffscreen()
        {
            var s = new EnemySpawnService();
            s.Reset();
            const float cameraLeft = -480f;
            const float half = 22f;
            s.SpawnDefined(new MobState { X = cameraLeft - half });
            MobState touching = s.SpawnDefined(new MobState { X = cameraLeft - half + 1f });
            MobState entering = s.SpawnDefined(new MobState { X = SpawnX });

            Assert.AreEqual(1, s.RemovePastLeftEdge(cameraLeft, half));
            CollectionAssert.AreEqual(new[] { touching, entering }, s.Alive);
            Assert.AreEqual(MobHeading.Left, touching.Heading);
        }

        [Test]
        public void SpawnUsesRandomLaneShapeColor()
        {
            var s = new EnemySpawnService();
            s.Reset();
            var rng = new SequenceRandom();
            rng.Values.Enqueue(0f);
            rng.Ints.Enqueue(1); // lane High
            rng.Ints.Enqueue(2); // Rect
            rng.Ints.Enqueue(1); // Green
            Assert.IsTrue(s.TrySpawn(0f, false, SpawnX, rng));
            MobState m = s.Alive[0];
            Assert.AreEqual(Lane.High, m.Lane);
            Assert.AreEqual(EnemyShape.Rect, m.Shape);
            Assert.AreEqual(LightColor.Green, m.Color);
            Assert.AreEqual(1, m.Hp);
            Assert.AreEqual(MobHeading.Left, m.Heading);
            Assert.AreEqual(SpawnX, m.X);
        }
    }
}
