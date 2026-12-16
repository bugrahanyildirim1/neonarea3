using System;
using System.Collections.Generic;

namespace NeonArena.AI
{
    public class Transition
    {
        public float[] S; public int A; public float R; public float[] S2; public bool Done;
    }

    /// <summary>
    /// Deep Q-Network ajanı: epsilon-greedy seçim, deneyim tekrarı (replay buffer),
    /// hedef ağ (target network). Oyun oynandıkça çevrimiçi (online) öğrenir.
    /// Kural tabanlı karar YOKTUR; aksiyonu Q değerleri belirler.
    /// </summary>
    public class DQNAgent
    {
        public NeuralNetwork Online { get; private set; }
        public NeuralNetwork Target { get; private set; }
        public int ActionCount { get; private set; }

        public float Epsilon = 1f;
        public float EpsilonMin = 0.05f;
        public float EpsilonDecay = 0.9992f;   // her karar adımında
        public float Gamma = 0.95f;
        public float LearningRate = 0.003f;
        public int TrainSteps { get; private set; }

        const int Capacity = 6000;
        const int TargetSync = 150;

        readonly List<Transition> buffer = new List<Transition>();
        int writeIndex;
        readonly Random rng;

        public int BufferCount { get { return buffer.Count; } }

        public DQNAgent(int stateSize, int actionCount, int hidden, int seed)
        {
            ActionCount = actionCount;
            var sizes = new[] { stateSize, hidden, hidden, actionCount };
            Online = new NeuralNetwork(sizes, seed);
            Target = new NeuralNetwork(sizes, seed);
            Target.CopyFrom(Online);
            rng = new Random(seed + 1000);
        }

        /// <summary>mask[i] = false ise aksiyon o an kullanılamaz (ör. bekleme süresinde).</summary>
        public int SelectAction(float[] state, bool[] mask)
        {
            int valid = 0;
            for (int i = 0; i < ActionCount; i++) if (mask == null || mask[i]) valid++;
            if (valid == 0) return 0;

            if (rng.NextDouble() < Epsilon)
            {
                int pick = rng.Next(valid);
                for (int i = 0; i < ActionCount; i++)
                {
                    if (mask != null && !mask[i]) continue;
                    if (pick-- == 0) return i;
                }
            }

            float[] q = Online.Forward(state);
            int best = -1;
            for (int i = 0; i < ActionCount; i++)
            {
                if (mask != null && !mask[i]) continue;
                if (best < 0 || q[i] > q[best]) best = i;
            }
            return best;
        }

        public void Remember(float[] s, int a, float r, float[] s2, bool done)
        {
            var t = new Transition { S = (float[])s.Clone(), A = a, R = r, S2 = (float[])s2.Clone(), Done = done };
            if (buffer.Count < Capacity) buffer.Add(t);
            else { buffer[writeIndex] = t; writeIndex = (writeIndex + 1) % Capacity; }
        }

        public void Train(int updates)
        {
            if (buffer.Count < 16) return;
            for (int u = 0; u < updates; u++)
            {
                var t = buffer[rng.Next(buffer.Count)];
                float target = t.R;
                if (!t.Done)
                {
                    float[] q2 = Target.Forward(t.S2);
                    float max = q2[0];
                    for (int i = 1; i < q2.Length; i++) if (q2[i] > max) max = q2[i];
                    target += Gamma * max;
                }
                Online.Train(t.S, t.A, target, LearningRate);
                TrainSteps++;
                if (TrainSteps % TargetSync == 0) Target.CopyFrom(Online);
            }
        }

        public void DecayEpsilon()
        {
            Epsilon = Math.Max(EpsilonMin, Epsilon * EpsilonDecay);
        }

        public NetworkData Export()
        {
            var d = new NetworkData { epsilon = Epsilon, steps = TrainSteps };
            Online.ExportTo(d);
            return d;
        }

        public bool Import(NetworkData d)
        {
            if (!Online.ImportFrom(d)) return false;
            Target.CopyFrom(Online);
            Epsilon = d.epsilon;
            TrainSteps = d.steps;
            return true;
        }
    }
}
