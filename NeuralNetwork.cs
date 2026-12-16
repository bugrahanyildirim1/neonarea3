using System;
using System.Collections.Generic;

namespace NeonArena.AI
{
    /// <summary>Kaydedilebilir model verisi (JSON'a çevrilir).</summary>
    [Serializable]
    public class NetworkData
    {
        public int[] sizes;
        public float[] weights;
        public float[] biases;
        public float epsilon;
        public int steps;
    }

    /// <summary>
    /// Sıfırdan yazılmış, bağımlılıksız çok katmanlı algılayıcı (MLP).
    /// Gizli katmanlar tanh, çıkış katmanı lineer. Tamamen lokal çalışır.
    /// </summary>
    public class NeuralNetwork
    {
        public int[] Sizes { get; private set; }
        readonly float[][,] w;   // w[l][çıkış, giriş]
        readonly float[][] b;
        readonly float[][] a;    // aktivasyonlar (a[0] = girdi)

        int LayerCount { get { return Sizes.Length - 1; } }

        public NeuralNetwork(int[] sizes, int seed)
        {
            Sizes = (int[])sizes.Clone();
            int L = sizes.Length - 1;
            w = new float[L][,];
            b = new float[L][];
            a = new float[sizes.Length][];
            var rng = new Random(seed);
            for (int l = 0; l < L; l++)
            {
                w[l] = new float[sizes[l + 1], sizes[l]];
                b[l] = new float[sizes[l + 1]];
                float limit = (float)Math.Sqrt(6.0 / (sizes[l] + sizes[l + 1])); // Xavier
                for (int i = 0; i < sizes[l + 1]; i++)
                    for (int j = 0; j < sizes[l]; j++)
                        w[l][i, j] = (float)(rng.NextDouble() * 2 - 1) * limit;
            }
            for (int i = 0; i < sizes.Length; i++) a[i] = new float[sizes[i]];
        }

        float[] Run(float[] x)
        {
            Array.Copy(x, a[0], x.Length);
            int L = LayerCount;
            for (int l = 0; l < L; l++)
            {
                for (int i = 0; i < Sizes[l + 1]; i++)
                {
                    float s = b[l][i];
                    for (int j = 0; j < Sizes[l]; j++) s += w[l][i, j] * a[l][j];
                    a[l + 1][i] = (l == L - 1) ? s : (float)Math.Tanh(s);
                }
            }
            return a[L];
        }

        /// <summary>İleri yayılım. Çıkışın kopyasını döndürür.</summary>
        public float[] Forward(float[] x)
        {
            return (float[])Run(x).Clone();
        }

        /// <summary>
        /// Tek örnek için geri yayılım: yalnızca seçilen aksiyonun Q değerini
        /// hedefe yaklaştırır (DQN). Huber benzeri hata kırpma uygular.
        /// Karesel hatayı döndürür.
        /// </summary>
        public float Train(float[] x, int actionIndex, float target, float lr)
        {
            int L = LayerCount;
            float[] outp = Run(x);
            float err = outp[actionIndex] - target;
            var delta = new float[Sizes[L]];
            delta[actionIndex] = Math.Max(-1f, Math.Min(1f, err));

            for (int l = L - 1; l >= 0; l--)
            {
                float[] newDelta = l > 0 ? new float[Sizes[l]] : null;
                for (int i = 0; i < Sizes[l + 1]; i++)
                {
                    float d = delta[i];
                    if (d == 0f) continue;
                    for (int j = 0; j < Sizes[l]; j++)
                    {
                        if (newDelta != null) newDelta[j] += w[l][i, j] * d;
                        w[l][i, j] -= lr * d * a[l][j];
                    }
                    b[l][i] -= lr * d;
                }
                if (newDelta != null)
                {
                    for (int j = 0; j < Sizes[l]; j++)
                        newDelta[j] *= (1f - a[l][j] * a[l][j]); // tanh türevi
                    delta = newDelta;
                }
            }
            return err * err;
        }

        public void CopyFrom(NeuralNetwork other)
        {
            for (int l = 0; l < LayerCount; l++)
            {
                Array.Copy(other.w[l], w[l], w[l].Length);
                Array.Copy(other.b[l], b[l], b[l].Length);
            }
        }

        public void ExportTo(NetworkData d)
        {
            var ws = new List<float>();
            var bs = new List<float>();
            for (int l = 0; l < LayerCount; l++)
            {
                for (int i = 0; i < Sizes[l + 1]; i++)
                {
                    for (int j = 0; j < Sizes[l]; j++) ws.Add(w[l][i, j]);
                    bs.Add(b[l][i]);
                }
            }
            d.sizes = (int[])Sizes.Clone();
            d.weights = ws.ToArray();
            d.biases = bs.ToArray();
        }

        /// <summary>Mimari uyuşuyorsa ağırlıkları yükler.</summary>
        public bool ImportFrom(NetworkData d)
        {
            if (d == null || d.sizes == null || d.weights == null || d.biases == null) return false;
            if (d.sizes.Length != Sizes.Length) return false;
            for (int i = 0; i < Sizes.Length; i++) if (d.sizes[i] != Sizes[i]) return false;
            int wc = 0, bc = 0;
            for (int l = 0; l < LayerCount; l++) { wc += Sizes[l] * Sizes[l + 1]; bc += Sizes[l + 1]; }
            if (d.weights.Length != wc || d.biases.Length != bc) return false;

            int wi = 0, bi = 0;
            for (int l = 0; l < LayerCount; l++)
                for (int i = 0; i < Sizes[l + 1]; i++)
                {
                    for (int j = 0; j < Sizes[l]; j++) w[l][i, j] = d.weights[wi++];
                    b[l][i] = d.biases[bi++];
                }
            return true;
        }
    }
}
