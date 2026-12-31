using System.Collections.Generic;
using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Tests
{
    /// <summary>可重播的假隨機。佇列為空時用預設值：Value01 回傳 DefaultValue01，Int 回傳下界（或 DefaultIntMax 時上界）。</summary>
    public sealed class SequenceRandom : IRandomSource
    {
        public readonly Queue<float> Values = new Queue<float>();
        public readonly Queue<int> Ints = new Queue<int>();
        public float DefaultValue01;
        public bool DefaultIntMax;

        public float Value01()
        {
            return Values.Count > 0 ? Values.Dequeue() : DefaultValue01;
        }

        public int Int(int minInclusive, int maxExclusive)
        {
            if (Ints.Count > 0)
            {
                return Mathf.Clamp(Ints.Dequeue(), minInclusive, maxExclusive - 1);
            }

            return DefaultIntMax ? maxExclusive - 1 : minInclusive;
        }
    }

    public sealed class MemoryHighScoreRepository : IHighScoreRepository
    {
        public int Stored;
        public int SaveCalls;

        public int Load()
        {
            return Stored;
        }

        public void SaveIfHigher(int score)
        {
            SaveCalls++;
            if (score > Stored)
            {
                Stored = score;
            }
        }
    }

    public static class SimFactory
    {
        public static PlayfieldLayout Layout()
        {
            return ScriptableObject.CreateInstance<PlayfieldLayout>();
        }

        /// <summary>預設讓敵人都抽到 High 跑道，主角在 Low，長時間步進不會被扣命。</summary>
        public static GameSimulation NewSim(out SequenceRandom rng, out MemoryHighScoreRepository repo, bool enemiesHighLane = true)
        {
            rng = new SequenceRandom { DefaultIntMax = enemiesHighLane };
            repo = new MemoryHighScoreRepository();
            var sim = new GameSimulation(Layout(), rng, repo);
            sim.StartNew();
            return sim;
        }

        public static int StepUntil(GameSimulation sim, System.Func<bool> done, int maxSteps)
        {
            int steps = 0;
            while (!done() && steps < maxSteps)
            {
                sim.Step();
                steps++;
            }

            return steps;
        }

        public static MobState PlaceMob(GameSimulation sim, Lane lane, LightColor color, float x, MobHeading heading = MobHeading.Left)
        {
            return sim.Spawner.SpawnDefined(new MobState { Lane = lane, Color = color, X = x, Heading = heading, Hp = GameBalance.MobHp });
        }
    }

    /// <summary>每張圖都有名字的主角，測試只看換上哪一張。</summary>
    public static class PlayerFactory
    {
        public struct Renderers
        {
            public SpriteRenderer Body;
            public SpriteRenderer Slash;
            public SpriteRenderer Ghost;
            public SpriteRenderer Flash;
            public SpriteRenderer Heal;
        }

        public static PlayerMotor New(out Renderers views)
        {
            var root = new GameObject("Player");
            views = new Renderers
            {
                Body = Child(root, "Body"),
                Slash = Child(root, "Slash"),
                Ghost = Child(root, "Ghost"),
                Flash = Child(root, "Flash"),
                Heal = Child(root, "Heal")
            };
            var swing = new List<Sprite>();
            var slash = new List<Sprite>();
            foreach (string color in new[] { "Red", "Green" })
            {
                foreach (string motion in new[] { "Down", "Up", "Side" })
                {
                    swing.AddRange(Frames("swing_" + color + "_" + motion, 2));
                    slash.AddRange(Frames("slash_" + color + "_" + motion, 5));
                }
            }

            var motor = root.AddComponent<PlayerMotor>();
            motor.Configure(views.Body, views.Slash, views.Ghost, views.Flash, views.Heal, new PlayerArt
            {
                idle = Frames("idle", 4),
                air = Frames("air", 4),
                swing = swing.ToArray(),
                slash = slash.ToArray(),
                fall = Frames("fall", 8),
                ghost = Frames("ghost", 3),
                flash = Frames("flash", 3),
                heal = Frames("heal", 7)
            });
            return motor;
        }

        public static Sprite[] Frames(string name, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
                frames[i].name = name + "_" + i;
            }

            return frames;
        }

        private static SpriteRenderer Child(GameObject root, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform, false);
            return child.AddComponent<SpriteRenderer>();
        }
    }
}
