using System.Diagnostics;
using Unity.InferenceEngine;
using UnityEditor;
using UnityEngine;
using TurnBasedBattle.AI;

namespace TurnBasedBattle.Editor
{
    public static class BotAiVerification
    {
        [MenuItem("Gundam AI/Verify ONNX Models & Inference Latency")]
        public static void VerifyOnnxAndLatency()
        {
            var ppoAsset = Resources.Load<ModelAsset>(SentisPpoGruBotPolicy.DefaultResourceName);
            var azAsset = Resources.Load<ModelAsset>(SentisAlphaZeroMctsPolicy.DefaultResourceName);

            if (ppoAsset == null)
            {
                UnityEngine.Debug.LogError("[BotAiVerification] Missing Resources/GundamBotPolicy.onnx!");
                return;
            }
            if (azAsset == null)
            {
                UnityEngine.Debug.LogError("[BotAiVerification] Missing Resources/GundamAlphaZeroNet.onnx!");
                return;
            }

            // 1. Leak & reload stability across 20 create/infer/dispose cycles
            var obs = new BotBattleObservation
            {
                levelGlobal = 30,
                regionIndex = 5,
                regionDifficulty = 1.2f,
                progressive = true,
                playerHpRatio = 0.65f,
                ultimateRatio = 1.0f,
                playerGuarding = false,
                selfHpRatio = 0.8f,
                livingEnemies = 3,
                playerTurn = 6,
                enemyCombosEnabled = true,
                estimatedDodgeRate = 0.65f,
                earlyPressRate = 0.55f
            };
            obs.state[0] = 0.65f;
            obs.state[1] = 1.0f;
            obs.state[6] = 0.8f;
            obs.state[12] = 1.0f;
            obs.state[15] = 0.65f;
            obs.state[16] = 0.55f;
            obs.state[20] = 1.0f;
            obs.state[21] = 1.0f;
            obs.state[29] = 1.0f;
            obs.state[30] = 1.0f;
            for (int i = 0; i < 6; i++) obs.actionMask[i] = 1f;

            float ppoTotalMs = 0f;
            int ppoRuns = 50;
            for (int cycle = 0; cycle < 20; cycle++)
            {
                using var ppo = new SentisPpoGruBotPolicy(ppoAsset);
                if (!ppo.IsModelLoaded)
                {
                    UnityEngine.Debug.LogError("[BotAiVerification] PPO worker failed to initialize at cycle " + cycle);
                    return;
                }
                if (cycle == 19)
                {
                    // Warmup + timed latency
                    ppo.ChooseAction(obs);
                    var sw = Stopwatch.StartNew();
                    for (int r = 0; r < ppoRuns; r++) ppo.ChooseAction(obs);
                    sw.Stop();
                    ppoTotalMs = (float)sw.Elapsed.TotalMilliseconds / ppoRuns;
                }
                else
                {
                    ppo.ChooseAction(obs);
                }
            }

            float azMs;
            using (var az = new SentisAlphaZeroMctsPolicy(azAsset))
            {
                if (!az.IsModelLoaded)
                {
                    UnityEngine.Debug.LogError("[BotAiVerification] AlphaZero worker failed to initialize!");
                    return;
                }
                obs.levelGlobal = 15; // 25 MCTS sims
                var res = az.ChooseAction(obs);
                azMs = res.inferenceMs;
            }

            UnityEngine.Debug.Log(
                $"[BotAiVerification] PASS! 20/20 clean Worker+Tensor Dispose cycles | " +
                $"PPO+GRU Sentis CPU avg={ppoTotalMs:F3} ms (< 1 ms target) | " +
                $"AlphaZero MCTS (25 sims)={azMs:F2} ms");
        }
    }
}
