using NUnit.Framework;
using NeonArena.AI;

namespace NeonArena.Tests
{
    public class NeuralNetworkTests
    {
        [Test]
        public void Train_ReducesError()
        {
            var net = new NeuralNetwork(new[] { 3, 8, 2 }, 1);
            var x = new[] { 0.2f, -0.5f, 0.7f };
            float first = net.Train(x, 1, 0.8f, 0.01f);
            float last = first;
            for (int i = 0; i < 500; i++) last = net.Train(x, 1, 0.8f, 0.01f);
            Assert.Less(last, first);
            Assert.AreEqual(0.8f, net.Forward(x)[1], 0.05f);
        }

        [Test]
        public void ExportImport_PreservesOutputs()
        {
            var a = new NeuralNetwork(new[] { 4, 6, 3 }, 2);
            var b = new NeuralNetwork(new[] { 4, 6, 3 }, 99);
            var x = new[] { 0.1f, 0.2f, 0.3f, 0.4f };
            var d = new NetworkData();
            a.ExportTo(d);
            Assert.IsTrue(b.ImportFrom(d));
            var ya = a.Forward(x); var yb = b.Forward(x);
            for (int i = 0; i < ya.Length; i++) Assert.AreEqual(ya[i], yb[i], 1e-6f);
        }

        [Test]
        public void Import_RejectsDifferentArchitecture()
        {
            var a = new NeuralNetwork(new[] { 4, 6, 3 }, 2);
            var b = new NeuralNetwork(new[] { 4, 7, 3 }, 2);
            var d = new NetworkData();
            a.ExportTo(d);
            Assert.IsFalse(b.ImportFrom(d));
        }
    }

    public class DQNAgentTests
    {
        static readonly float[] S = { 0.1f, 0.2f, 0.3f };

        [Test]
        public void SelectAction_NeverPicksMaskedAction()
        {
            var agent = new DQNAgent(3, 4, 8, 5) { Epsilon = 1f };
            var mask = new[] { false, true, false, true };
            for (int i = 0; i < 300; i++)
            {
                int a = agent.SelectAction(S, mask);
                Assert.IsTrue(a == 1 || a == 3);
            }
        }

        [Test]
        public void Epsilon_DecaysButStopsAtMinimum()
        {
            var agent = new DQNAgent(3, 4, 8, 5) { Epsilon = 1f, EpsilonDecay = 0.5f, EpsilonMin = 0.1f };
            for (int i = 0; i < 50; i++) agent.DecayEpsilon();
            Assert.AreEqual(0.1f, agent.Epsilon, 1e-6f);
        }

        [Test]
        public void Agent_LearnsToPickRewardedAction()
        {
            var agent = new DQNAgent(3, 4, 16, 7) { LearningRate = 0.01f };
            for (int i = 0; i < 1500; i++)
            {
                int a = agent.SelectAction(S, null);
                float r = a == 2 ? 1f : 0f;
                agent.Remember(S, a, r, S, true);
                agent.Train(1);
                agent.DecayEpsilon();
            }
            agent.Epsilon = 0f;
            Assert.AreEqual(2, agent.SelectAction(S, null));
        }

        [Test]
        public void Agent_ExportImport_RoundTrip()
        {
            var a = new DQNAgent(3, 4, 8, 1) { Epsilon = 0.3f };
            var b = new DQNAgent(3, 4, 8, 2);
            Assert.IsTrue(b.Import(a.Export()));
            Assert.AreEqual(0.3f, b.Epsilon, 1e-6f);
            var ya = a.Online.Forward(S); var yb = b.Online.Forward(S);
            for (int i = 0; i < ya.Length; i++) Assert.AreEqual(ya[i], yb[i], 1e-6f);
        }
    }

    public class ModelStorageTests
    {
        [Test]
        public void UntrainedPath_IsDifferentFromTrainedPath()
        {
            Assert.AreNotEqual(ModelStorage.TrainedPath, ModelStorage.ScratchPath);
        }
    }

    public class PretrainedModelTests
    {
        [Test]
        public void PretrainedResource_ExistsAndMatchesArchitecture()
        {
            var ta = UnityEngine.Resources.Load<UnityEngine.TextAsset>("enemy_pretrained");
            Assert.IsNotNull(ta, "Assets/Resources/enemy_pretrained.json bulunamadı");
            var d = UnityEngine.JsonUtility.FromJson<NetworkData>(ta.text);
            var agent = new DQNAgent(EnemyBrain.StateSize, EnemyBrain.ActionCount, 32, 1);
            Assert.IsTrue(agent.Import(d), "Model mimarisi EnemyBrain ile uyuşmuyor");
            Assert.LessOrEqual(d.epsilon, 0.1f);
        }

        [Test]
        public void PretrainedAgent_ChoosesOnlyUnmaskedActions()
        {
            var ta = UnityEngine.Resources.Load<UnityEngine.TextAsset>("enemy_pretrained");
            var agent = new DQNAgent(EnemyBrain.StateSize, EnemyBrain.ActionCount, 32, 1);
            Assert.IsTrue(agent.Import(UnityEngine.JsonUtility.FromJson<NetworkData>(ta.text)));
            agent.Epsilon = 0f;
            var s = new float[EnemyBrain.StateSize];
            int a = agent.SelectAction(s, new[] { false, false, true, true });
            Assert.IsTrue(a == 2 || a == 3);
        }
    }
}
