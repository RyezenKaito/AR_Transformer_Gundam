using System;using System.IO;using UnityEngine;using UnityEditor;
[InitializeOnLoad]
public static class ChallengeRegressionSuite
{
 const string Key="Challenge.Remaining.Regression";
 static ChallengeRegressionSuite(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Mode;}
 public static void Run(){SessionState.SetInt(Key,0);MercuryChallengeValidation.Start("Unicorn",false,true);}
 static string Report(int step)=>step==0?"Docs/Reports/ChallengeMercury/Unicorn_Win.txt":step==1?"Docs/Reports/ChallengeVenus/Unicorn_Win.txt":step==2?"Docs/Reports/Stage13/Validation.txt":"Docs/Reports/ChallengeJupiter/Unicorn_Win.txt";
 static void Mode(PlayModeStateChange mode){int step=SessionState.GetInt(Key,-1);if(step<0||mode!=PlayModeStateChange.EnteredEditMode)return;if(File.Exists(Report(step))&&File.ReadAllText(Report(step)).Contains("RESULT: PASS"))SessionState.SetInt(Key+"pending",step+1);else{SessionState.SetInt(Key,-1);File.WriteAllText("Docs/Reports/ChallengeRemaining/Regression.txt","FAIL at "+Report(step));}}
 static void Tick(){if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;int next=SessionState.GetInt(Key+"pending",-1);if(next<0)return;SessionState.SetInt(Key+"pending",-1);SessionState.SetInt(Key,next);if(next==1){SessionState.SetInt("ChallengeVenus.QAsuite",-1);VenusChallengeValidation.Start("Unicorn",false,false);}else if(next==2)SkyDefenderStageValidation.Run();else if(next==3){SessionState.SetInt("ChallengePlanets.QAsuite",-1);PlanetChallengeValidation.Start(3,"Unicorn",false,true);}else{SessionState.SetInt(Key,-1);File.WriteAllText("Docs/Reports/ChallengeRemaining/Regression.txt","PASS: Mercury, Venus, Story 1-3 and updated Jupiter muzzle regression suites.\n");}}
}
