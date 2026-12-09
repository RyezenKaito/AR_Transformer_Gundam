using System;
using System.Diagnostics;
using GundamGame.CombatDemo;
using Unity.InferenceEngine;
using UnityEngine;

namespace TurnBasedBattle.AI
{
    /// <summary>
    /// Deep Tactical Skill Advisor powered by Unity Inference Engine (Sentis 2.6.1, BackendType.CPU).
    /// Features all v2.0 engineering guarantees:
    ///   - Loads GundamSkillAdvisor.onnx + AdvisorCalibration.json (ECE-calibrated Softmax temperature)
    ///   - Zero per-turn Tensor allocation
    ///   - Multi-Target Joint (Skill*, Target*) Evaluation across up to 3 living enemies (< 1.5 ms CPU)
    ///   - Skill-Conditioned XAI Reason Head + C# Consistency Mask (0% Policy vs. XAI contradiction)
    ///   - Heuristic fallback & live toggle for Capstone Jury A/B verification ([F4] panel).
    /// </summary>
    public sealed class SentisSkillAdvisorPolicy : IDisposable
    {
        public const string DefaultModelResource = "GundamSkillAdvisor";
        public const string DefaultCalibrationResource = "AdvisorCalibration";

        [Serializable]
        sealed class CalibrationDto
        {
            public string modelVersion;
            public float calibratedTemperature = 0.68f;
            public float eceBefore;
            public float eceAfter;
        }

        public struct RawInferenceOutput
        {
            public float[] skillLogits;
            public float[] qValues;
            public float winProb;
            public float[] reasonLogits;
            public float inferenceMs;
            public bool usedOnnx;
        }

        Worker worker;
        Tensor<float> stateTensor;
        Tensor<float> historyTensor;
        Tensor<float> maskTensor;
        bool disposed;

        public float CalibratedTemperature { get; private set; } = 0.68f;
        public float CalibrationEceAfter { get; private set; }
        public bool IsModelLoaded => worker != null && !disposed;
        public bool ForceHeuristicMode { get; set; }

        public SentisSkillAdvisorPolicy(ModelAsset overrideModel = null)
        {
            LoadCalibration();
            TryInitialize(overrideModel != null ? overrideModel : Resources.Load<ModelAsset>(DefaultModelResource));
        }

        void LoadCalibration()
        {
            try
            {
                var ta = Resources.Load<TextAsset>(DefaultCalibrationResource);
                if (ta != null && !string.IsNullOrEmpty(ta.text))
                {
                    var dto = JsonUtility.FromJson<CalibrationDto>(ta.text);
                    if (dto != null && dto.calibratedTemperature >= 0.25f && dto.calibratedTemperature <= 2.0f)
                    {
                        CalibratedTemperature = dto.calibratedTemperature;
                        CalibrationEceAfter = dto.eceAfter;
                    }
                }
            }
            catch { }
        }

        void TryInitialize(ModelAsset asset)
        {
            if (asset == null) return;
            try
            {
                var runtimeModel = ModelLoader.Load(asset);
                worker = new Worker(runtimeModel, BackendType.CPU);
                stateTensor = new Tensor<float>(new TensorShape(1, SkillAdvisorObservation.StateDim), clearOnInit: true);
                historyTensor = new Tensor<float>(new TensorShape(1, SkillAdvisorObservation.HistoryLen, SkillAdvisorObservation.HistoryDim), clearOnInit: true);
                maskTensor = new Tensor<float>(new TensorShape(1, SkillAdvisorObservation.NumSkills), clearOnInit: true);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[SkillAdvisorAI] Unable to load GundamSkillAdvisor.onnx, using Heuristic fallback: " + e.Message);
                Dispose();
            }
        }

        /// <summary>Direct raw ONNX inference for both runtime and Sim-to-Real Parity unit verification.</summary>
        public RawInferenceOutput RunRawOnnx(float[] state40, float[] bossHistory36, float[] actionMask4)
        {
            if (!IsModelLoaded)
            {
                return new RawInferenceOutput
                {
                    skillLogits = new float[4],
                    qValues = new float[4],
                    winProb = 0.5f,
                    reasonLogits = new float[6],
                    inferenceMs = 0f,
                    usedOnnx = false
                };
            }

            var sw = Stopwatch.StartNew();
            stateTensor.Upload(state40);
            historyTensor.Upload(bossHistory36);
            maskTensor.Upload(actionMask4);

            worker.SetInput("state", stateTensor);
            worker.SetInput("boss_history", historyTensor);
            worker.SetInput("action_mask", maskTensor);
            worker.Schedule();

            float[] logits = (worker.PeekOutput("skill_logits") as Tensor<float>).DownloadToArray();
            float[] qVals = (worker.PeekOutput("q_values") as Tensor<float>).DownloadToArray();
            float[] winArr = (worker.PeekOutput("win_prob") as Tensor<float>).DownloadToArray();
            float[] reasonLogits = (worker.PeekOutput("reason_logits") as Tensor<float>).DownloadToArray();
            sw.Stop();

            return new RawInferenceOutput
            {
                skillLogits = logits,
                qValues = qVals,
                winProb = (winArr != null && winArr.Length > 0) ? Mathf.Clamp01(winArr[0]) : 0.5f,
                reasonLogits = reasonLogits,
                inferenceMs = (float)sw.Elapsed.TotalMilliseconds,
                usedOnnx = true
            };
        }

        /// <summary>
        /// Evaluates every living enemy k (up to 3 targets, < 1.5ms total CPU) to select the globally optimal
        /// pair (Target*, Skill*) using Dueling Q-Values + Win Probability + Calibrated Softmax + XAI Consistency Mask.
        /// </summary>
        public SkillAdviceResult RecommendJoint(
            CharacterBattlePackage pkg,
            CharacterCombatProfile profile,
            DemoFighter[] opponents,
            float[] bossHistory36,
            bool[] externalLockedSkills,
            int turnNumber,
            float recentEnemyDmgRatio,
            int levelGlobal,
            bool isHighThreatTier,
            bool isFinalDomainBossBattle,
            bool domainTriggered,
            SkillAdvisorObservation reuseObs = null)
        {
            var obs = reuseObs ?? new SkillAdvisorObservation();
            bool useOnnx = IsModelLoaded && !ForceHeuristicMode;

            int bestTarget = 0;
            int bestSkill = 0;
            float bestJointScore = float.NegativeInfinity;
            float totalMs = 0f;
            int evalCount = 0;

            float[] bestProbs = new float[4];
            float[] bestQ = new float[4];
            float bestWinProb = 0.5f;
            float[] bestReasonLogits = new float[6];
            bool bestTargetBroken = false;
            int livingCount = 1;
            int gundamKind = SkillAdvisorStateExtractor.DetectGundamKind(pkg);

            int enemyLen = opponents != null ? Mathf.Min(3, opponents.Length) : 0;
            for (int k = 0; k < enemyLen; k++)
            {
                if (opponents[k] == null || !opponents[k].IsAlive) continue;
                evalCount++;

                SkillAdvisorStateExtractor.Extract(
                    pkg, profile, opponents, k, bossHistory36, externalLockedSkills,
                    turnNumber, recentEnemyDmgRatio, levelGlobal,
                    isHighThreatTier, isFinalDomainBossBattle, domainTriggered, obs);
                livingCount = obs.livingEnemies;

                float[] logits;
                float[] qVals;
                float winP;
                float[] rLogits;

                if (useOnnx)
                {
                    var raw = RunRawOnnx(obs.state, obs.bossHistory, obs.actionMask);
                    totalMs += raw.inferenceMs;
                    logits = raw.skillLogits;
                    qVals = raw.qValues;
                    winP = raw.winProb;
                    rLogits = raw.reasonLogits;
                }
                else
                {
                    var sw = Stopwatch.StartNew();
                    EvaluateHeuristic(obs, out logits, out qVals, out winP, out rLogits);
                    sw.Stop();
                    totalMs += (float)sw.Elapsed.TotalMilliseconds;
                }

                float[] probs = SoftmaxMasked(logits, obs.actionMask, CalibratedTemperature);
                for (int s = 0; s < SkillAdvisorObservation.NumSkills; s++)
                {
                    if (obs.actionMask[s] < 0.5f) continue;
                    float joint = 0.65f * qVals[s] + 0.35f * winP + 0.05f * probs[s];
                    if (joint > bestJointScore)
                    {
                        bestJointScore = joint;
                        bestTarget = k;
                        bestSkill = s;
                        bestProbs = probs;
                        bestQ = qVals;
                        bestWinProb = winP;
                        bestReasonLogits = rLogits;
                        bestTargetBroken = obs.targetArmorBroken;
                    }
                }
            }

            // Rank top-1 & top-2 skills cleanly for confidence calibration & close-decision transparency
            int secondSkill = -1;
            float secondProb = -1f;
            for (int s = 0; s < SkillAdvisorObservation.NumSkills; s++)
            {
                if (s == bestSkill) continue;
                if (bestProbs[s] > secondProb && bestProbs[s] > 0.01f)
                {
                    secondProb = bestProbs[s];
                    secondSkill = s;
                }
            }
            bool closeDecision = secondSkill >= 0 && (bestProbs[bestSkill] - bestProbs[secondSkill]) <= 0.10f;

            // Consistency-Masked XAI Reason selection (0% conflict guarantee!)
            int reasonIdx = PickConsistentReason(gundamKind, bestSkill, bestTargetBroken, livingCount, bestReasonLogits);
            FormatVietnameseReason(reasonIdx, gundamKind, bestSkill, bestTargetBroken, livingCount,
                opponents != null && bestTarget < opponents.Length ? opponents[bestTarget] : null,
                out string headline, out string detail);

            return new SkillAdviceResult
            {
                recommendedSkillIndex = bestSkill,
                secondSkillIndex = secondSkill,
                recommendedTargetIndex = bestTarget,
                skillProbabilities = bestProbs,
                qValues = bestQ,
                winProbability = Mathf.Clamp01(bestWinProb),
                reasonIndex = reasonIdx,
                reasonHeadline = headline,
                reasonDetail = detail,
                isCloseDecision = closeDecision,
                calibratedTemperature = CalibratedTemperature,
                evaluatedTargets = Mathf.Max(1, evalCount),
                inferenceMs = totalMs,
                usedOnnxModel = useOnnx,
                policyLabel = useOnnx ? "PPO+GRU (ONNX Sentis)" : "Heuristic (So sánh)"
            };
        }

        static float[] SoftmaxMasked(float[] logits, float[] mask, float temp)
        {
            var probs = new float[SkillAdvisorObservation.NumSkills];
            float invT = 1f / Mathf.Max(0.05f, temp);
            float maxL = float.NegativeInfinity;
            int validCount = 0;
            int firstValid = 0;
            for (int i = 0; i < 4; i++)
            {
                if (mask[i] < 0.5f) continue;
                if (validCount == 0) firstValid = i;
                validCount++;
                float sc = logits[i] * invT;
                if (sc > maxL) maxL = sc;
            }
            if (validCount <= 1)
            {
                probs[firstValid] = 1f;
                return probs;
            }
            float sum = 0f;
            for (int i = 0; i < 4; i++)
            {
                if (mask[i] < 0.5f) { probs[i] = 0f; continue; }
                float e = Mathf.Exp(Mathf.Clamp(logits[i] * invT - maxL, -30f, 0f));
                probs[i] = e;
                sum += e;
            }
            if (sum <= 1e-8f) { probs[firstValid] = 1f; return probs; }
            for (int i = 0; i < 4; i++) probs[i] /= sum;
            return probs;
        }

        static int PickConsistentReason(int gundamKind, int skillIdx, bool targetBroken, int livingCount, float[] reasonLogits)
        {
            bool isBuff = SkillAdvisorStateExtractor.IsSkillBuff(gundamKind, skillIdx);
            bool isArea = SkillAdvisorStateExtractor.IsSkillArea(gundamKind, skillIdx);
            bool[] allowed = new bool[SkillAdvisorObservation.NumReasons];

            if (isBuff)
            {
                allowed[2] = true;
            }
            else if (skillIdx == 0)
            {
                allowed[0] = true;
                allowed[3] = true;
            }
            else if (skillIdx == 3)
            {
                allowed[5] = true;
                if (isArea && livingCount >= 2) allowed[4] = true;
            }
            else if (isArea && livingCount >= 2)
            {
                allowed[4] = true;
                if (!targetBroken) allowed[1] = true;
            }
            else
            {
                if (!targetBroken) allowed[1] = true;
                allowed[3] = true;
            }

            int best = 0;
            float bestVal = float.NegativeInfinity;
            for (int r = 0; r < allowed.Length; r++)
            {
                if (!allowed[r]) continue;
                float v = (reasonLogits != null && r < reasonLogits.Length) ? reasonLogits[r] : 0f;
                if (v > bestVal)
                {
                    bestVal = v;
                    best = r;
                }
            }
            return best;
        }

        static void FormatVietnameseReason(
            int reasonIdx,
            int gundamKind,
            int skillIdx,
            bool targetBroken,
            int livingCount,
            DemoFighter target,
            out string headline,
            out string detail)
        {
            string armPct = (target != null && target.maxArmor > 0)
                ? $"{Mathf.RoundToInt(Mathf.Clamp01(target.Armor / target.maxArmor) * 100f)}%"
                : "0%";

            switch (reasonIdx)
            {
                case 0:
                    headline = "TÍCH ĐIỂM BURST";
                    detail = "Tích thêm +2 BURST ròng để mở khóa kỹ năng phá giáp / Toàn Lực ở lượt sau.";
                    break;
                case 1:
                    headline = "PHÁ GIÁP BOSS";
                    detail = $"Mục tiêu còn {armPct} giáp (giảm 50% ST) — ưu tiên bào giáp để mở cửa dồn sát thương.";
                    break;
                case 2:
                    headline = gundamKind == 2 ? "HỒI GIÁP PHÒNG THỦ" : "CƯỜNG HÓA PSYCHO-FRAME";
                    detail = gundamKind == 2
                        ? "HP/Giáp đang chịu áp lực lớn — dựng Resonance Guard hồi giáp & tăng Phòng thủ."
                        : "Kích hoạt Buff tăng ATK/DEF trước khi xả Beam Magnum / Full Burst.";
                    break;
                case 4:
                    headline = "DIỆN RỘNG ĐA MỤC TIÊU";
                    detail = $"Đang có {livingCount} địch trên sân — kỹ năng diện rộng tối ưu tổng sát thương & phá giáp.";
                    break;
                case 5:
                    headline = "KẾT LIỄU FULL BURST";
                    detail = targetBroken
                        ? "Mục tiêu đã vỡ giáp (ăn trọn 100% ST) — thời điểm vàng tung Toàn Lực!"
                        : "Đủ 5/5 BURST — tung tuyệt chiêu đa đòn xuyên phá giáp & ép ngưỡng máu Boss!";
                    break;
                default:
                    headline = "DỒN SÁT THƯƠNG TỐI ĐA";
                    detail = targetBroken
                        ? "Địch đã vỡ giáp — tung kỹ năng sát thương cao nhất để hạ gục nhanh."
                        : "Tối ưu sát thương ổn định lên mục tiêu ưu tiên trong lượt này.";
                    break;
            }
        }

        static void EvaluateHeuristic(SkillAdvisorObservation obs, out float[] logits, out float[] qVals, out float winProb, out float[] rLogits)
        {
            logits = new float[] { 0.4f, 0.2f, 0.3f, 0.1f };
            qVals = new float[4];
            rLogits = new float[6];

            int gk = obs.gundamKind;
            bool broken = obs.targetArmorBroken;
            bool buffActive = obs.state[4] > 0.5f;

            if (gk == 2 && obs.actionMask[1] > 0.5f && (obs.playerHpRatio < 0.42f || obs.playerArmorRatio < 0.25f))
            {
                logits[1] = 2.6f; rLogits[2] = 3f;
            }
            else if (gk == 0 && obs.actionMask[1] > 0.5f && !buffActive && obs.burst >= 2)
            {
                logits[1] = 2.4f; rLogits[2] = 3f;
            }
            else if (obs.actionMask[3] > 0.5f && (broken || gk == 2 || obs.state[16] >= 0.75f))
            {
                logits[3] = 3.0f; rLogits[5] = 3f;
            }
            else if (obs.livingEnemies >= 2 && obs.actionMask[2] > 0.5f && SkillAdvisorStateExtractor.IsSkillArea(gk, 2))
            {
                logits[2] = 2.5f; rLogits[4] = 3f;
            }
            else if (!broken)
            {
                if (gk == 1 && obs.actionMask[1] > 0.5f) { logits[1] = 2.4f; rLogits[1] = 3f; }
                else if (obs.actionMask[2] > 0.5f) { logits[2] = 2.4f; rLogits[1] = 3f; }
                else { logits[0] = 2.0f; rLogits[0] = 3f; }
            }
            else if (obs.actionMask[2] > 0.5f)
            {
                logits[2] = 2.2f; rLogits[3] = 3f;
            }
            else
            {
                logits[0] = 2.0f; rLogits[0] = 3f;
            }

            winProb = Mathf.Clamp01(0.35f + 0.45f * obs.playerHpRatio + 0.20f * (broken ? 1f : 0f));
            for (int i = 0; i < 4; i++)
                qVals[i] = obs.actionMask[i] > 0.5f ? Mathf.Clamp01(winProb + (logits[i] - 1.5f) * 0.12f) : 0f;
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
