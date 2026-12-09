#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace TurnBasedBattle.AI.EditorTools
{
    /// <summary>
    /// Sim-to-Real Golden Parity Verification Suite:
    /// Loads all 32 reference vectors exported by Python onnxruntime (AdvisorParityVectors.json),
    /// runs GundamSkillAdvisor.onnx through Unity Inference Engine (Sentis CPU),
    /// and asserts max|Sentis - ONNXRuntime| < 1e-4 across all 4 outputs!
    /// </summary>
    public static class SkillAdvisorVerification
    {
        [Serializable]
        sealed class ParityVectorDto
        {
#pragma warning disable 0649
            public int id;
            public float[] state;
            public float[] bossHistory;
            public float[] actionMask;
            public float[] expectedSkillLogits;
            public float[] expectedQValues;
            public float expectedWinProb;
            public float[] expectedReasonLogits;
#pragma warning restore 0649
        }

        [Serializable]
        sealed class ParitySuiteDto
        {
#pragma warning disable 0649
            public int count;
            public ParityVectorDto[] vectors;
#pragma warning restore 0649
        }

        [MenuItem("Tools/Gundam AI/Verify Skill Advisor ONNX Parity")]
        public static void VerifyOnnxParity()
        {
            var ta = Resources.Load<TextAsset>("AdvisorParityVectors");
            if (ta == null)
            {
                Debug.LogError("[SkillAdvisorParity] Missing Assets/TurnBasedBattle/AI/Resources/AdvisorParityVectors.json!");
                return;
            }

            var suite = JsonUtility.FromJson<ParitySuiteDto>(ta.text);
            if (suite == null || suite.vectors == null || suite.vectors.Length == 0)
            {
                Debug.LogError("[SkillAdvisorParity] Failed to parse AdvisorParityVectors.json!");
                return;
            }

            using var policy = new SentisSkillAdvisorPolicy();
            if (!policy.IsModelLoaded)
            {
                Debug.LogError("[SkillAdvisorParity] GundamSkillAdvisor.onnx failed to load in Unity Inference Engine!");
                return;
            }

            float maxSkillErr = 0f, maxQErr = 0f, maxWinErr = 0f, maxReasonErr = 0f;
            float totalMs = 0f;

            for (int i = 0; i < suite.vectors.Length; i++)
            {
                var v = suite.vectors[i];
                var res = policy.RunRawOnnx(v.state, v.bossHistory, v.actionMask);
                totalMs += res.inferenceMs;

                maxSkillErr = Mathf.Max(maxSkillErr, MaxAbsDiff(res.skillLogits, v.expectedSkillLogits));
                maxQErr = Mathf.Max(maxQErr, MaxAbsDiff(res.qValues, v.expectedQValues));
                maxWinErr = Mathf.Max(maxWinErr, Mathf.Abs(res.winProb - v.expectedWinProb));
                maxReasonErr = Mathf.Max(maxReasonErr, MaxAbsDiff(res.reasonLogits, v.expectedReasonLogits));
            }

            float overallMax = Mathf.Max(Mathf.Max(maxSkillErr, maxQErr), Mathf.Max(maxWinErr, maxReasonErr));
            float avgMs = totalMs / suite.vectors.Length;
            string report =
                $"[SkillAdvisorParity] {suite.vectors.Length} Golden Vectors | Avg Sentis CPU={avgMs:F3} ms | " +
                $"maxErr(skill={maxSkillErr:E2}, q={maxQErr:E2}, win={maxWinErr:E2}, reason={maxReasonErr:E2})";

            if (overallMax < 1e-4f)
                Debug.Log("[PASS] " + report);
            else
                Debug.LogError("[FAIL > 1e-4] " + report);
        }

        static float MaxAbsDiff(float[] a, float[] b)
        {
            if (a == null || b == null) return 999f;
            int n = Mathf.Min(a.Length, b.Length);
            float m = 0f;
            for (int i = 0; i < n; i++) m = Mathf.Max(m, Mathf.Abs(a[i] - b[i]));
            return m;
        }
    }
}
#endif
