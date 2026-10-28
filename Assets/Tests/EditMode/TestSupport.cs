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
}
