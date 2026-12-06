using System;
using UnityEngine;
using Unity.InferenceEngine;

namespace GundamGame.Challenge
{
    /// <summary>One decision per turn. Masks are applied after logits, so an unaffordable action is never executed.</summary>
    public sealed class DeepBossAIController:MonoBehaviour
    {
        public ModelAsset policy;
        public readonly float[] Observation=new float[14];
        public string Source {get;private set;}="HEURISTIC / NO ONNX";
        public int LastAction {get;private set;}
        Worker worker;
        bool failed;
        public static bool Affordable(int action,int burst)=>action>=0&&action<4&&burst>=new[]{0,1,2,5}[action];
        public static int MaskedArgmax(float[] values,int burst)
        {
            if(values==null||values.Length!=4)return -1;
            int best=-1;float score=float.NegativeInfinity;
            for(int i=0;i<4;i++)if(Affordable(i,burst)&&!float.IsNaN(values[i])&&!float.IsInfinity(values[i])&&values[i]>score){best=i;score=values[i];}
            return best;
        }
        public int Choose(ChallengeBossController boss)
        {
            var p=boss.Package.player;var b=boss.fighter;
            float[] o=Observation;
            o[0]=b.Health/(float)b.maxHealth;o[1]=b.Armor/Mathf.Max(1,b.maxArmor);o[2]=boss.Burst/5f;o[3]=boss.HasCombatBuff?1:0;
            o[4]=p.Health/(float)p.maxHealth;o[5]=p.Armor/Mathf.Max(1,p.maxArmor);o[6]=boss.PlayerBurst/5f;o[7]=boss.LastBurstDrain>0||boss.HeavyActive?1:0;
            // Signed advantage is remapped [-40,40] -> [0,1]; planet ID is divided by four.
            o[8]=Mathf.Clamp01(.5f+(b.speed-p.speed)/80f);o[9]=o[0]<.5f&&boss.PlayerBurst>=4?1:0;
            o[10]=boss.DodgeRate;o[11]=boss.ParryRate;o[12]=boss.definition.planetId/4f;o[13]=Mathf.Clamp01(boss.CompletedTurns/25f);
            for(int i=0;i<14;i++)o[i]=Mathf.Clamp01(o[i]);
            if(policy&&!failed)
            {
                try
                {
                    if(worker==null)
                    {
                        var model=ModelLoader.Load(policy);
                        if(model.inputs.Count!=1)throw new InvalidOperationException("Expected one observations input.");
                        worker=new Worker(model,BackendType.CPU);
                    }
                    using var input=new Tensor<float>(new TensorShape(1,14),o);
                    worker.Schedule(input);
                    if(worker.PeekOutput() is not Tensor<float> output)throw new InvalidOperationException("Expected float logits output.");
                    using var read=output.ReadbackAndClone();
                    int selected=MaskedArgmax(read.DownloadToArray(),boss.Burst);
                    if(selected<0)throw new InvalidOperationException("Expected four finite action logits.");
                    Source="ONNX / MASKED POLICY";return LastAction=selected;
                }
                catch(Exception e){failed=true;worker?.Dispose();worker=null;Debug.LogWarning("Challenge policy rejected; using legal heuristic actions. "+e.Message,this);}
            }
            Source=failed?"HEURISTIC / POLICY REJECTED":"HEURISTIC / NO ONNX";
            // Mercury pressures charge-up players, varies range, and saves Burst for a vulnerable target.
            float[] score={.45f,.43f,.38f,.1f};
            // Reserve charge-up turns so repeated affordable skills cannot starve the Ultimate forever.
            if(boss.CompletedTurns%4<2||boss.Burst==4)score[0]+=1;
            score[1]+=o[10]*.8f+(boss.HasSpeedBuff?-.3f:.1f);
            score[2]+=o[6]*.7f+o[9]*.6f;
            score[3]+=boss.Burst==5?1.5f+(1-o[5])*.7f:0;
            if(boss.LastAction==1)score[1]-=.25f;
            if(boss.LastAction==2)score[2]-=.3f;
            if(boss.definition.visualStyle==ChallengeVisualStyle.GoldenLotus)
            {
                // Repair only real deficits; Heavy is useful against a fast target. Reserve charge turns for the storm.
                score[1]=.35f+(1-o[1])*1.6f+o[9]*.35f;
                score[2]=.4f+(p.speed>=b.speed?.65f:.1f)+(boss.HeavyActive?-.5f:0);
                if(boss.Burst==4)score[0]+=1.6f;
                if(boss.LastAction==1){score[1]-=.45f;score[0]+=1;}
                if(boss.Burst==5)score[3]+=1+(1-o[1])*.6f;
            }
            if(boss.definition.visualStyle==ChallengeVisualStyle.BurningMartial){score[1]+=(o[5]>.2f?.35f:0);score[2]+=(o[5]<.2f?.4f:0);}
            if(boss.definition.visualStyle==ChallengeVisualStyle.JusticeAssault)score[2]+=(o[5]>.01f&&o[5]<.5f)?.55f:0;
            if(boss.definition.visualStyle==ChallengeVisualStyle.FullArmorSalvo){score[2]=.35f+(1-o[1])*1.2f+o[9]*.4f;if(boss.LastAction==2)score[0]+=.8f;}
            return LastAction=MaskedArgmax(score,boss.Burst);
        }
        void OnDestroy(){worker?.Dispose();}
    }
}
