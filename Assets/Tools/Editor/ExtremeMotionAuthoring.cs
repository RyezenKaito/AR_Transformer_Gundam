using System;
using System.IO;
using System.Linq;
using GundamGame.CombatDemo;
using GundamLobby;
using UnityEditor;
using UnityEngine;

namespace GundamGame.EditorValidation
{
    internal static class ExtremeMotionAuthoring
    {
        [Serializable] class Bake { public int fps; public string[] bones; public Clip[] clips; }
        [Serializable] class Clip { public string name; public float duration; public Frame[] frames; }
        [Serializable] class Frame { public float[] rotations; public float[] rootOffset; }
        const string Folder="Assets/Game/Features/Characters/Extreme/Animations";
        [InitializeOnLoadMethod]
        static void ResumeBuild()
        {
            if(!SessionState.GetBool("EXA.RebuildMotionAndTest",false))return;
            SessionState.EraseBool("EXA.RebuildMotionAndTest");
            EditorApplication.delayCall+=()=>
            {
                Build();
                EditorApplication.ExecuteMenuItem("Gundam/Combat/Rebuild Extreme HUD Art");
                EditorApplication.delayCall+=()=>EditorApplication.ExecuteMenuItem("Gundam/Combat/Validate Extreme HUD and Test Tools");
            };
        }

        static AnimationCurve Reduce(AnimationCurve curve)
        {
            var input=curve.keys;
            var retained=new System.Collections.Generic.SortedSet<int>{0,input.Length-1};
            void Split(int first,int last)
            {
                int furthest=-1;float error=.00015f;
                for(int i=first+1;i<last;i++)
                {
                    float value=Mathf.Lerp(input[first].value,input[last].value,
                        Mathf.InverseLerp(input[first].time,input[last].time,input[i].time));
                    float difference=Mathf.Abs(input[i].value-value);
                    if(difference>error){error=difference;furthest=i;}
                }
                if(furthest<0)return;
                retained.Add(furthest);Split(first,furthest);Split(furthest,last);
            }
            Split(0,input.Length-1);
            return new AnimationCurve(retained.Select(i=>input[i]).ToArray());
        }

        static void SolveArm(Transform shoulder,Transform elbow,Transform wrist,Vector3 goal,Vector3 pole)
        {
            Vector3 start=shoulder.position;
            float upperLength=Vector3.Distance(start,elbow.position);
            float lowerLength=Vector3.Distance(elbow.position,wrist.position);
            Vector3 direction=(goal-start).normalized;
            float distance=Mathf.Clamp(Vector3.Distance(start,goal),Mathf.Abs(upperLength-lowerLength)+.001f,upperLength+lowerLength-.001f);
            goal=start+direction*distance;
            pole=Vector3.ProjectOnPlane(pole,direction).normalized;
            float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
            float outward=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
            Vector3 bend=start+direction*along+pole*outward;
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-start,bend-start)*shoulder.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,goal-elbow.position)*elbow.rotation;
        }

        static void ApplyPalmThrust(Transform[] bones,Transform basis,float time,float duration)
        {
            Vector3 center=(bones[14].position+bones[36].position)*.5f;
            float reach=Vector3.Distance(bones[14].position,bones[15].position)+
                Vector3.Distance(bones[15].position,bones[16].position);
            float push=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.08f,1.5f,time));
            float fade=Mathf.SmoothStep(0,1,time/.22f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(duration-.45f,duration,time)));
            Vector3 middle=center+basis.forward*reach*Mathf.Lerp(.18f,.86f,push)-
                basis.up*reach*Mathf.Lerp(.32f,.07f,push);
            Vector3 left=middle-basis.right*reach*.15f;
            Vector3 right=middle+basis.right*reach*.15f;
            left=Vector3.Lerp(bones[16].position,left,fade);
            right=Vector3.Lerp(bones[38].position,right,fade);
            SolveArm(bones[14],bones[15],bones[16],left,-basis.right-basis.up*.45f);
            SolveArm(bones[36],bones[37],bones[38],right,basis.right-basis.up*.45f);
            if(fade>.001f)
            {
                bones[16].rotation=Quaternion.Slerp(bones[16].rotation,
                    Quaternion.FromToRotation(bones[19].position-bones[17].position,basis.up)*bones[16].rotation,fade);
                bones[38].rotation=Quaternion.Slerp(bones[38].rotation,
                    Quaternion.FromToRotation(bones[41].position-bones[39].position,basis.up)*bones[38].rotation,fade);
            }
        }
        [MenuItem("Gundam/Combat/Import Extreme Blender Motions")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
            var bake=JsonUtility.FromJson<Bake>(File.ReadAllText("SourceArt/Blender/Extreme/Extreme_MotionBake.json"));
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Features/MainMenu/Presentation/Prefabs/Extreme_AnimatedPreview.prefab");
            var model=UnityEngine.Object.Instantiate(source);
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            try
            {
                var motion=model.GetComponent<LobbyPreviewAnimation>();
                motion.PlayCombatClip(motion.clip,true);motion.SampleCombatClip(0);
                motion.enabled=false;
                var bones=model.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                if(bones.Length!=bake.bones.Length)throw new InvalidOperationException("Skeleton differs from Blender bake.");
                var localPositions=bones.Select(b=>b.localPosition).ToArray();
                var localScales=bones.Select(b=>b.localScale).ToArray();
                var localRotations=bones.Select(b=>b.localRotation).ToArray();
                var worldRotations=bones.Select(b=>b.rotation).ToArray();
                var rootPosition=bones[0].position;
                var basis=model.transform.Find("Source rig and geometry");
                var profile=Resources.Load<CharacterCombatProfile>("CombatProfiles/Extreme/Profile");
                for(int index=0;index<Mathf.Min(2,bake.clips.Length);index++)
                {
                    var input=bake.clips[index];
                    string path=Folder+"/"+input.name+".anim";
                    var output=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    if(!output){output=new AnimationClip();AssetDatabase.CreateAsset(output,path);}
                    output.ClearCurves();output.name=input.name;output.frameRate=bake.fps;
                    var curves=new AnimationCurve[bones.Length,10];
                    for(int b=0;b<bones.Length;b++)for(int c=0;c<10;c++)curves[b,c]=new AnimationCurve();
                    for(int f=0;f<input.frames.Length;f++)
                    {
                        for(int b=0;b<bones.Length;b++)
                        {
                            bones[b].localPosition=localPositions[b];bones[b].localScale=localScales[b];bones[b].localRotation=localRotations[b];
                        }
                        var data=input.frames[f];
                        var offset=data.rootOffset;
                        bones[0].position=rootPosition+basis.TransformVector(new Vector3(-offset[0],offset[2],-offset[1]));
                        if(index==1)ApplyPalmThrust(bones,basis,f/(float)bake.fps,input.duration);
                        else for(int b=0;b<bones.Length;b++)
                        {
                            var q=data.rotations;
                            int at=b*4;
                            var delta=new Quaternion(q[at],-q[at+2],q[at+1],q[at+3]);
                            bones[b].rotation=basis.rotation*delta*Quaternion.Inverse(basis.rotation)*worldRotations[b];
                        }
                        for(int b=0;b<bones.Length;b++)
                        {
                            var p=bones[b].localPosition;var q=bones[b].localRotation;var scale=bones[b].localScale;
                            float[] values={p.x,p.y,p.z,q.x,q.y,q.z,q.w,scale.x,scale.y,scale.z};
                            for(int c=0;c<10;c++)curves[b,c].AddKey(f/(float)bake.fps,values[c]);
                        }
                    }
                    string[] fields={"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w","m_LocalScale.x","m_LocalScale.y","m_LocalScale.z"};
                    for(int b=0;b<bones.Length;b++)
                    {
                        string binding=AnimationUtility.CalculateTransformPath(bones[b],motion.rig.transform);
                        for(int c=0;c<10;c++)
                        {
                            var curve=Reduce(curves[b,c]);
                            for(int k=0;k<curve.length;k++)
                            {
                                AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.Linear);
                                AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.Linear);
                            }
                            AnimationUtility.SetEditorCurve(output,EditorCurveBinding.FloatCurve(binding,typeof(Transform),fields[c]),curve);
                        }
                    }
                    output.EnsureQuaternionContinuity();
                    AnimationEvent Cue(float time,int id)=>new(){time=time,functionName="OnExtremeCue",intParameter=id};
                    AnimationEvent[] events=index==0?new[]{Cue(28/30f,10)}:
                        index==1?new[]{Cue(48/30f,20)}:
                        new[]{Cue(30/30f,30),Cue(47/30f,31),Cue(64/30f,32),Cue(80/30f,40),Cue(88/30f,41),Cue(96/30f,42),Cue(108/30f,43),Cue(129/30f,50)};
                    AnimationUtility.SetAnimationEvents(output,events);
                    EditorUtility.SetDirty(output);
                    var skill=profile.skills[index+1];
                    skill.animation=output;skill.duration=input.duration;
                    profile.skills[index+1]=skill;
                }
                var ultimate=profile.skills[3];
                ultimate.displayName="EXA Full Burst";
                ultimate.animation=AssetDatabase.LoadAllAssetsAtPath("Assets/Models/EXtreme-Application-ONEXtreme-GUNDAM/source/extreme-application_onextreme_gundam.glb")
                    .OfType<AnimationClip>().Single(c=>c.name=="Action2");
                ultimate.duration=3.8f;
                profile.skills[3]=ultimate;
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
                Debug.Log("Imported Guard and Crossfire with neutral torso; original Full Burst animation and duration restored.");
            }
            finally{UnityEngine.Object.DestroyImmediate(model);}
        }
    }
}
