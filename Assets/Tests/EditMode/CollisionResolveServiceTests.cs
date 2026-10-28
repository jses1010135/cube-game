using CubeRhythm.Application;
using CubeRhythm.Contracts;
using NUnit.Framework;

namespace CubeRhythm.Tests
{
    public class CollisionResolveServiceTests
    {
        private PlayfieldLayout _layout;
        private EnemySpawnService _spawner;
        private BossEncounterController _boss;
        private CollisionResolveService _collision;
        private SequenceRandom _rng;

        private float PlayerX => _layout.playerX;

        [SetUp]
        public void SetUp()
        {
            _layout = SimFactory.Layout();
            _spawner = new EnemySpawnService();
            _spawner.Reset();
            _boss = new BossEncounterController();
            _boss.Reset();
            _collision = new CollisionResolveService();
            _rng = new SequenceRandom();
        }

        private ContactOutcome Resolve(Lane playerLane, LightColor light)
        {
            return _collision.Resolve(PlayerX, _layout.PlayerHalfWidth, playerLane, light, _spawner, _boss, _layout, _rng);
        }

        private MobState Mob(Lane lane, LightColor color, float x)
        {
            return _spawner.SpawnDefined(new MobState { Lane = lane, Color = color, X = x, Heading = MobHeading.Left });
        }

        [Test]
        public void AT_A50_DifferentLane_Dodge_DoesNotReverse()
        {
            MobState mob = Mob(Lane.High, LightColor.Red, PlayerX);
            ContactOutcome o = Resolve(Lane.Low, LightColor.None);
            Assert.IsFalse(o.PlayerHit);
            Assert.IsFalse(o.MobKilled);
            Assert.AreEqual(1, _spawner.Alive.Count);
            Assert.IsFalse(mob.PendingReverse);
            Assert.AreEqual(MobHeading.Left, mob.Heading);

            mob.X = PlayerX - 200f;
            Resolve(Lane.Low, LightColor.None);
            Assert.AreEqual(MobHeading.Left, mob.Heading);
            Assert.IsFalse(mob.PendingReverse);
        }

        [Test]
        public void AT_A50c_DodgeWhileHeadingRight_StaysRight()
        {
            MobState mob = Mob(Lane.High, LightColor.Red, PlayerX);
            mob.Heading = MobHeading.Right;
            ContactOutcome o = Resolve(Lane.Low, LightColor.None);
            Assert.IsFalse(o.PlayerHit);

            mob.X = PlayerX + 200f;
            Resolve(Lane.Low, LightColor.None);
            Assert.AreEqual(MobHeading.Right, mob.Heading);
            Assert.IsFalse(mob.PendingReverse);
        }

        [Test]
        public void AT_A55c_DodgeTwice_NoHitsThenLeavesRight()
        {
            MobState mob = Mob(Lane.High, LightColor.Red, PlayerX);
            int hits = Resolve(Lane.Low, LightColor.None).PlayerHits;
            mob.X = PlayerX - 300f;
            Resolve(Lane.Low, LightColor.None);
            Assert.AreEqual(MobHeading.Left, mob.Heading);
            mob.X = PlayerX;
            hits += Resolve(Lane.Low, LightColor.None).PlayerHits;
            mob.X = PlayerX + 300f;
            Resolve(Lane.Low, LightColor.None);
            Assert.AreEqual(0, hits);
            Assert.AreEqual(MobHeading.Left, mob.Heading);
            Assert.IsFalse(mob.PendingReverse);
            Assert.AreEqual(1, _spawner.Alive.Count);
        }

        [Test]
        public void AT_A51_SameLaneNoLight_PlayerHitAndMobConsumed()
        {
            Mob(Lane.Low, LightColor.Red, PlayerX);
            ContactOutcome o = Resolve(Lane.Low, LightColor.None);
            Assert.AreEqual(1, o.PlayerHits);
            Assert.AreEqual(1, o.MobsConsumed);
            Assert.IsFalse(o.MobKilled);
            Assert.AreEqual(0, _spawner.Alive.Count);
        }

        [Test]
        public void AT_A52_SameLaneWrongColor_PlayerHitAndMobConsumed()
        {
            Mob(Lane.Low, LightColor.Red, PlayerX);
            ContactOutcome o = Resolve(Lane.Low, LightColor.Green);
            Assert.AreEqual(1, o.PlayerHits);
            Assert.AreEqual(1, o.MobsConsumed);
            Assert.IsFalse(o.MobKilled);
            Assert.AreEqual(0, _spawner.Alive.Count);
        }

        [Test]
        public void AT_A53_SameLaneMatchingColor_Kill()
        {
            Mob(Lane.Low, LightColor.Red, PlayerX);
            ContactOutcome o = Resolve(Lane.Low, LightColor.Red);
            Assert.IsTrue(o.MobKilled);
            Assert.AreEqual(1, o.MobsKilled);
            Assert.IsFalse(o.PlayerHit);
            Assert.AreEqual(0, _spawner.Alive.Count);
        }

        [Test]
        public void AT_A54_SameOverlap_NotResolvedTwice()
        {
            // 失敗接觸的小怪會當下消滅，所以用閃躲驗證「同一次重疊只結算一次」。
            MobState mob = Mob(Lane.High, LightColor.Red, PlayerX);
            Resolve(Lane.Low, LightColor.None);
            Assert.AreEqual(MobHeading.Left, mob.Heading);
            Assert.AreEqual(1, _collision.Contacts.Count);

            // 重疊中切到同跑道、無燈：不是新的一次接觸，不扣命、不消滅。
            ContactOutcome again = Resolve(Lane.High, LightColor.None);
            Assert.AreEqual(0, again.PlayerHits);
            Assert.AreEqual(0, again.MobsConsumed);
            Assert.AreEqual(1, _spawner.Alive.Count);
            Assert.AreEqual(1, _collision.Contacts.Count);
        }

        [Test]
        public void AT_A55_SeparateThenOverlap_ResolvesAgain()
        {
            MobState mob = Mob(Lane.High, LightColor.Red, PlayerX);
            Resolve(Lane.Low, LightColor.None);                          // 閃躲
            mob.X = PlayerX - 300f;
            Resolve(Lane.Low, LightColor.None);                          // 分開並反轉
            mob.X = PlayerX;
            ContactOutcome o = Resolve(Lane.High, LightColor.None);      // 回來時主角已在同跑道、無燈
            Assert.AreEqual(1, o.PlayerHits);
            Assert.AreEqual(1, o.MobsConsumed);
            Assert.AreEqual(0, _spawner.Alive.Count);
        }

        [Test]
        public void AT_A55b_EdgeTouch_CountsAsContact()
        {
            float edge = PlayerX - _layout.PlayerHalfWidth - _layout.MobHalfWidth;
            Mob(Lane.Low, LightColor.Red, edge);
            Assert.AreEqual(1, Resolve(Lane.Low, LightColor.None).PlayerHits);
        }

        private BossRuntime SpawnBossAtPlayer(Lane lane, LightColor color, int hp)
        {
            _boss.SpawnNext(_layout.bossAnchorX, _rng);
            BossRuntime b = _boss.Runtime;
            b.Lane = lane;
            b.TelegraphColor = color;
            b.Hp = hp;
            b.Motion = BossMotion.Dash;
            b.X = PlayerX;
            return b;
        }

        [Test]
        public void AT_A56_BossBlocked_LosesOneAndReturns()
        {
            BossRuntime b = SpawnBossAtPlayer(Lane.Low, LightColor.Red, 5);
            ContactOutcome o = Resolve(Lane.Low, LightColor.Red);
            Assert.AreEqual(4, b.Hp);
            Assert.IsTrue(o.BossDamaged);
            Assert.IsFalse(o.BossDefeated);
            Assert.IsFalse(o.PlayerHit);
            Assert.IsFalse(o.MobKilled);
            Assert.AreEqual(BossMotion.Return, b.Motion);
            Assert.IsTrue(_boss.IsActive);
        }

        [Test]
        public void AT_A57_BossWrongLight_PlayerHitAndReturns()
        {
            BossRuntime b = SpawnBossAtPlayer(Lane.Low, LightColor.Red, 5);
            ContactOutcome o = Resolve(Lane.Low, LightColor.Green);
            Assert.AreEqual(1, o.PlayerHits);
            Assert.AreEqual(5, b.Hp);
            Assert.AreEqual(BossMotion.Return, b.Motion);
        }

        [Test]
        public void AT_A58_BossDifferentLane_NobodyHurt()
        {
            BossRuntime b = SpawnBossAtPlayer(Lane.High, LightColor.Red, 5);
            ContactOutcome o = Resolve(Lane.Low, LightColor.Red);
            Assert.AreEqual(0, o.PlayerHits);
            Assert.AreEqual(5, b.Hp);
            Assert.AreEqual(BossMotion.Return, b.Motion);
        }

        [Test]
        public void AT_A59_BossLastHp_Defeated()
        {
            SpawnBossAtPlayer(Lane.Low, LightColor.Green, 1);
            ContactOutcome o = Resolve(Lane.Low, LightColor.Green);
            Assert.IsTrue(o.BossDefeated);
            Assert.IsFalse(_boss.IsActive);
        }

        [Test]
        public void AT_A59b_BossStillOverlapping_NotResolvedTwice()
        {
            BossRuntime b = SpawnBossAtPlayer(Lane.Low, LightColor.Red, 5);
            Resolve(Lane.Low, LightColor.Green);
            b.X += 12f; // 回程中仍重疊
            ContactOutcome o = Resolve(Lane.Low, LightColor.Green);
            Assert.AreEqual(0, o.PlayerHits);
        }
    }
}
