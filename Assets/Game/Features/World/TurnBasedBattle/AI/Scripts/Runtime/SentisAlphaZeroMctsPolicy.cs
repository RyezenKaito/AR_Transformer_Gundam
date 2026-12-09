using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.InferenceEngine;
using UnityEngine;

namespace TurnBasedBattle.AI
{
    /// <summary>
    /// Expectimax-AlphaZero-lite: Dual-Head Policy-Value ONNX Network + PUCT MCTS with Chance Nodes
    /// using the live player's estimated dodge & early-press rates.
    /// Scales simulation budget N_sim(L) from 0 (Level 1-5) up to 160 (Level 26-30 Boss),
    /// and supports Coroutine frame-batching (16 sims/frame) for smooth 60 FPS on PC & Android.
    /// </summary>
    public sealed class SentisAlphaZeroMctsPolicy : IBotDecisionPolicy
    {
        public const string DefaultResourceName = "GundamAlphaZeroNet";
        const float CPuct = 1.6f;

        readonly RuleBasedBotPolicy fallback = new RuleBasedBotPolicy();
        Worker worker;
        Tensor<float> stateTensor;
        Tensor<float> historyTensor;
        Tensor<float> maskTensor;
        bool disposed;

        public BotPolicyKind Kind => BotPolicyKind.SentisAlphaZeroMcts;
        public string DisplayName => IsModelLoaded ? "Expectimax-AlphaZero (ONNX)" : "AlphaZero (Fallback)";
        public bool IsModelLoaded => worker != null && !disposed;
        public bool Deterministic { get; set; }

        public SentisAlphaZeroMctsPolicy(ModelAsset modelAsset = null)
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
                UnityEngine.Debug.LogWarning("[BotAI] Unable to load GundamAlphaZeroNet.onnx, using RuleBased fallback: " + e.Message);
                Dispose();
            }
        }

        void EvaluateNet(float[] state, float[] history, float[] mask, out float[] priors, out float value)
        {
            stateTensor.Upload(state);
            historyTensor.Upload(history);
            maskTensor.Upload(mask);
            worker.SetInput("state", stateTensor);
            worker.SetInput("opp_history", historyTensor);
            worker.SetInput("action_mask", maskTensor);
            worker.Schedule();

            var logits = (worker.PeekOutput("logits") as Tensor<float>).DownloadToArray();
            var valArr = (worker.PeekOutput("value") as Tensor<float>).DownloadToArray();
            BattleStateExtractor.SampleFromLogits(logits, mask, 1.0f, true, out priors);
            value = valArr != null && valArr.Length > 0 ? valArr[0] : 0f;
        }

        struct SimState
        {
            public float playerHp;
            public float ultimate;
            public bool playerGuarding;
            public bool skillReady;
            public float selfHp;
            public float allyHpSum;
            public int livingEnemies;
            public bool tacticalGuard;
            public bool overdriveReady;
            public float dmgMult;
            public float dodgeRate;
            public float earlyRate;
            public int levelGlobal;
            public int regionIndex;
            public bool isBoss;
            public float[] baseState;
            public float[] baseHistory;
            public float[] mask;

            public void BuildStateVector(float[] dst)
            {
                Array.Copy(baseState, dst, dst.Length);
                dst[0] = Mathf.Clamp01(playerHp / 1000f);
                dst[1] = Mathf.Clamp01(ultimate / 100f);
                dst[2] = playerGuarding ? 1f : 0f;
                dst[3] = skillReady ? 1f : 0f;
                dst[6] = Mathf.Clamp01(selfHp / 600f);
                dst[12] = Mathf.Clamp01(livingEnemies / 3f);
                dst[20] = ultimate >= 100f ? 1f : Mathf.Clamp01((ultimate - 70f) / 30f);
            }
        }

        sealed class Node
        {
            public float prior;
            public int visits;
            public float valueSum;
            public Dictionary<int, Node> children;
            public float Q => visits > 0 ? valueSum / visits : 0f;
        }

        static SimState FromObservation(BotBattleObservation obs)
        {
            return new SimState
            {
                playerHp = obs.playerHpRatio * 1000f,
                ultimate = obs.ultimateRatio * 100f,
                playerGuarding = obs.playerGuarding,
                skillReady = obs.skillReady,
                selfHp = obs.selfHpRatio * 600f,
                allyHpSum = (obs.state[10] + obs.state[11]) * 600f,
                livingEnemies = obs.livingEnemies,
                tacticalGuard = false,
                overdriveReady = false,
                dmgMult = obs.regionDifficulty,
                dodgeRate = Mathf.Clamp(obs.estimatedDodgeRate > 0.01f ? obs.estimatedDodgeRate : 0.35f, 0.05f, 0.85f),
                earlyRate = Mathf.Clamp(obs.earlyPressRate, 0f, 0.90f),
                levelGlobal = obs.levelGlobal,
                regionIndex = obs.regionIndex,
                isBoss = obs.isBoss,
                baseState = obs.state,
                baseHistory = obs.oppHistory,
                mask = obs.actionMask
            };
        }

        // Expectimax Chance-Node expected transition (deterministic expected value over dodge probability)
        static float StepExpectimax(ref SimState st, int action, out bool terminal, out bool botWon)
        {
            terminal = false;
            botWon = false;
            float reward = 0f;
            float buff = st.overdriveReady ? 1.25f : 1f;
            st.overdriveReady = false;
            float mult = st.dmgMult * buff;
            float gMult = st.playerGuarding ? 0.5f : 1f;
            bool ultThreat = st.ultimate >= 85f;

            float expDmg = 0f;
            float expDodge = 0f;

            switch ((BotTacticalAction)action)
            {
                case BotTacticalAction.QuickStrike:
                    expDodge = st.dodgeRate;
                    expDmg = 80f * mult * gMult * (1f - expDodge);
                    break;
                case BotTacticalAction.HeavyCombo:
                    expDodge = Mathf.Max(0.05f, st.dodgeRate - 0.08f);
                    expDmg = 110f * mult * gMult * (1f - expDodge);
                    break;
                case BotTacticalAction.DelayedFeint:
                    // Punishes early-pressing players!
                    expDodge = Mathf.Max(0.05f, st.dodgeRate * (1f - 0.72f * st.earlyRate));
                    expDmg = 88f * mult * gMult * (1f - expDodge);
                    reward += 0.22f * (1f - expDodge);
                    break;
                case BotTacticalAction.GuardBreakShot:
                    expDodge = Mathf.Max(0.05f, st.dodgeRate - 0.04f);
                    float raw = st.playerGuarding ? 120f : 52f;
                    expDmg = raw * mult * (1f - expDodge);
                    reward += st.playerGuarding ? 0.28f * (1f - expDodge) : -0.06f;
                    break;
                case BotTacticalAction.TacticalGuard:
                    st.tacticalGuard = true;
                    reward += ultThreat ? 0.30f : (st.skillReady ? 0.10f : -0.06f);
                    break;
                case BotTacticalAction.SquadOverdrive:
                    st.overdriveReady = true;
                    if (st.livingEnemies >= 2) reward += 0.14f * (st.livingEnemies - 1);
                    expDodge = st.dodgeRate;
                    expDmg = 45f * mult * gMult * (1f - expDodge);
                    break;
            }

            st.playerHp = Mathf.Max(0f, st.playerHp - expDmg);
            st.ultimate = Mathf.Min(100f, st.ultimate + expDodge * 15f + (1f - expDodge) * (expDmg > 0f ? 10f : 0f));
            reward += 1.15f * (expDmg / 1000f) - 0.15f * expDodge;

            if (st.playerHp <= 0f)
            {
                terminal = true;
                botWon = true;
                return reward + 2.0f;
            }

            // Expected player counter-turn
            st.playerGuarding = false;
            float defMult = st.tacticalGuard ? 0.5f : 1f;
            float incoming = 0f;
            if (st.ultimate >= 100f)
            {
                st.ultimate = 0f;
                incoming = 360f * defMult;
                st.allyHpSum = Mathf.Max(0f, st.allyHpSum - 360f * Mathf.Max(0, st.livingEnemies - 1));
            }
            else if (st.skillReady)
            {
                st.skillReady = false;
                incoming = 180f * defMult;
                st.ultimate = Mathf.Min(100f, st.ultimate + 20f);
            }
            else
            {
                st.skillReady = true;
                incoming = 100f * defMult;
                st.ultimate = Mathf.Min(100f, st.ultimate + 25f);
            }
            st.tacticalGuard = false;
            st.selfHp = Mathf.Max(0f, st.selfHp - incoming);
            reward -= 0.65f * (incoming / Mathf.Max(600f, 600f * st.livingEnemies));

            if (st.selfHp <= 0f && st.allyHpSum <= 0f)
            {
                terminal = true;
                botWon = false;
                return reward - 2.0f;
            }
            return reward;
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
            BotDecisionResult result = default;
            var e = SearchCoroutine(obs, simsPerFrame: int.MaxValue, onDone: r => result = r);
            while (e.MoveNext()) { }
            return result;
        }

        public IEnumerator SearchCoroutine(BotBattleObservation obs, int simsPerFrame, Action<BotDecisionResult> onDone)
        {
            if (!IsModelLoaded)
            {
                var fb = fallback.ChooseAction(obs);
                fb.usedFallback = true;
                fb.policyName = DisplayName;
                onDone?.Invoke(fb);
                yield break;
            }

            var sw = Stopwatch.StartNew();
            int totalSims = BattleStateExtractor.MctsSimulationsForLevel(obs.levelGlobal);
            float temp = BattleStateExtractor.TemperatureForLevel(obs.levelGlobal, obs.ddaTempOffset);
            float alpha = BattleStateExtractor.OpponentAwarenessAlpha(obs.levelGlobal);

            EvaluateNet(obs.state, obs.oppHistory, obs.actionMask, out float[] rootPriors, out float rootVal);

            // Level 1-5: 0 simulations, use raw policy prior with temperature softening
            if (totalSims <= 0)
            {
                sw.Stop();
                var logitsApprox = new float[BotBattleObservation.NumActions];
                for (int i = 0; i < logitsApprox.Length; i++)
                    logitsApprox[i] = obs.actionMask[i] >= 0.5f ? Mathf.Log(Mathf.Max(1e-6f, rootPriors[i])) : -1e4f;
                var chosen = BattleStateExtractor.SampleFromLogits(logitsApprox, obs.actionMask, temp, Deterministic, out float[] probs);
                onDone?.Invoke(new BotDecisionResult
                {
                    action = chosen,
                    probabilities = probs,
                    stateValue = rootVal,
                    temperature = temp,
                    opponentAlpha = alpha,
                    mctsSimulations = 0,
                    inferenceMs = (float)sw.Elapsed.TotalMilliseconds,
                    policyName = DisplayName,
                    usedFallback = false
                });
                yield break;
            }

            var root = new Node { prior = 1f, children = new Dictionary<int, Node>(6) };
            for (int a = 0; a < BotBattleObservation.NumActions; a++)
                if (obs.actionMask[a] >= 0.5f)
                    root.children[a] = new Node { prior = rootPriors[a] };

            var tempStateBuf = new float[BotBattleObservation.StateDim];
            var path = new List<Node>(8);
            int batch = Math.Max(1, simsPerFrame);

            for (int s = 0; s < totalSims; s++)
            {
                var sim = FromObservation(obs);
                var node = root;
                path.Clear();
                path.Add(node);
                float accReward = 0f;
                int depth = 0;
                bool terminal = false;
                bool botWon = false;

                while (node.children != null && node.children.Count > 0 && !terminal && depth < 4)
                {
                    float sqrtN = Mathf.Sqrt(Mathf.Max(1, node.visits));
                    int bestA = -1;
                    float bestUcb = float.NegativeInfinity;
                    foreach (var kv in node.children)
                    {
                        float ucb = kv.Value.Q + CPuct * kv.Value.prior * sqrtN / (1f + kv.Value.visits);
                        if (ucb > bestUcb) { bestUcb = ucb; bestA = kv.Key; }
                    }
                    float r = StepExpectimax(ref sim, bestA, out terminal, out botWon);
                    accReward += Mathf.Pow(0.95f, depth) * r;
                    node = node.children[bestA];
                    path.Add(node);
                    depth++;
                }

                float leafVal;
                if (terminal)
                {
                    leafVal = botWon ? 1f : -1f;
                }
                else
                {
                    sim.BuildStateVector(tempStateBuf);
                    EvaluateNet(tempStateBuf, obs.oppHistory, obs.actionMask, out float[] childPriors, out float netVal);
                    if (node.children == null)
                    {
                        node.children = new Dictionary<int, Node>(6);
                        for (int a = 0; a < BotBattleObservation.NumActions; a++)
                            if (obs.actionMask[a] >= 0.5f)
                                node.children[a] = new Node { prior = childPriors[a] };
                    }
                    leafVal = Mathf.Clamp(0.55f * netVal + 0.45f * (float)Math.Tanh(accReward), -1f, 1f);
                }

                for (int i = 0; i < path.Count; i++)
                {
                    path[i].visits++;
                    path[i].valueSum += leafVal;
                }

                if ((s + 1) % batch == 0 && s + 1 < totalSims)
                    yield return null;
            }

            sw.Stop();
            var pi = new float[BotBattleObservation.NumActions];
            int bestAction = 0;
            int bestVisits = -1;
            float sumVisits = 0f;
            foreach (var kv in root.children)
            {
                pi[kv.Key] = kv.Value.visits;
                sumVisits += kv.Value.visits;
                if (kv.Value.visits > bestVisits) { bestVisits = kv.Value.visits; bestAction = kv.Key; }
            }
            if (sumVisits > 0f)
                for (int i = 0; i < pi.Length; i++) pi[i] /= sumVisits;

            onDone?.Invoke(new BotDecisionResult
            {
                action = (BotTacticalAction)bestAction,
                probabilities = pi,
                stateValue = root.Q,
                temperature = temp,
                opponentAlpha = alpha,
                mctsSimulations = totalSims,
                inferenceMs = (float)sw.Elapsed.TotalMilliseconds,
                policyName = DisplayName,
                usedFallback = false
            });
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
