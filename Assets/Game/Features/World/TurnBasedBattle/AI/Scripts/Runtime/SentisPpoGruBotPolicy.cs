using System;
using System.Diagnostics;
using Unity.InferenceEngine;
using UnityEngine;

namespace TurnBasedBattle.AI
{
    /// <summary>
    /// Difficulty-Conditioned PPO + Unrolled GRU Opponent Encoder running offline via
    /// Unity Inference Engine (com.unity.ai.inference 2.6.1, BackendType.CPU).
    /// Zero per-turn Tensor allocation; falls back seamlessly to RuleBasedBotPolicy if model is absent.
    /// </summary>
    public sealed class SentisPpoGruBotPolicy : IBotDecisionPolicy
    {
        public const string DefaultResourceName = "GundamBotPolicy";

        readonly RuleBasedBotPolicy fallback = new RuleBasedBotPolicy();
        Worker worker;
        Tensor<float> stateTensor;
        Tensor<float> historyTensor;
        Tensor<float> maskTensor;
        bool disposed;

        public BotPolicyKind Kind => BotPolicyKind.SentisPpoGru;
        public string DisplayName => IsModelLoaded ? "PPO + GRU (ONNX Sentis)" : "PPO + GRU (Fallback)";
        public bool IsModelLoaded => worker != null && !disposed;
        public bool Deterministic { get; set; }

        public SentisPpoGruBotPolicy(ModelAsset modelAsset = null)
        {
            TryInitialize(modelAsset != null ? modelAsset : Resources.Load<ModelAsset>(DefaultResourceName));
        }

        void TryInitialize(ModelAsset asset)
        {
            if (asset == null) return;
            try
            {
                var runtimeModel = ModelLoader.Load(asset);
                worker = new Worker(runtimeModel, BackendType.CPU);
                stateTensor = new Tensor<float>(new TensorShape(1, BotBattleObservation.StateDim), clearOnInit: true);
                historyTensor = new Tensor<float>(new TensorShape(1, BotBattleObservation.HistoryLen, BotBattleObservation.HistoryDim), clearOnInit: true);
                maskTensor = new Tensor<float>(new TensorShape(1, BotBattleObservation.NumActions), clearOnInit: true);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[BotAI] Unable to load GundamBotPolicy.onnx, using RuleBased fallback: " + e.Message);
                Dispose();
            }
        }

        public BotDecisionResult ChooseAction(BotBattleObservation obs)
        {
            if (!IsModelLoaded)
            {
                var fb = fallback.ChooseAction(obs);
                fb.usedFallback = true;
                fb.policyName = DisplayName;
                return fb;
            }

            var sw = Stopwatch.StartNew();
            stateTensor.Upload(obs.state);
            historyTensor.Upload(obs.oppHistory);
            maskTensor.Upload(obs.actionMask);

            worker.SetInput("state", stateTensor);
            worker.SetInput("opp_history", historyTensor);
            worker.SetInput("action_mask", maskTensor);
            worker.Schedule();

            var logitsTensor = worker.PeekOutput("logits") as Tensor<float>;
            var valueTensor = worker.PeekOutput("value") as Tensor<float>;
            float[] logits = logitsTensor.DownloadToArray();
            float[] valArr = valueTensor.DownloadToArray();
            sw.Stop();

            float temp = BattleStateExtractor.TemperatureForLevel(obs.levelGlobal, obs.ddaTempOffset);
            float alpha = BattleStateExtractor.OpponentAwarenessAlpha(obs.levelGlobal);
            var action = BattleStateExtractor.SampleFromLogits(logits, obs.actionMask, temp, Deterministic, out float[] probs);

            return new BotDecisionResult
            {
                action = action,
                probabilities = probs,
                stateValue = valArr != null && valArr.Length > 0 ? valArr[0] : 0f,
                temperature = temp,
                opponentAlpha = alpha,
                mctsSimulations = 0,
                inferenceMs = (float)sw.Elapsed.TotalMilliseconds,
                policyName = DisplayName,
                usedFallback = false
            };
        }

        public void Dispose()
        {
            disposed = true;
            worker?.Dispose();
            stateTensor?.Dispose();
            historyTensor?.Dispose();
            maskTensor?.Dispose();
            worker = null;
            stateTensor = null;
            historyTensor = null;
            maskTensor = null;
        }
    }
}
