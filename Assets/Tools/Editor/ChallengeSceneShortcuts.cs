using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;
public static class ChallengeSceneShortcuts
{
 static void Open(int p){if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play Mode before opening another Challenge scene.");return;}if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(p==0?MercuryChallengeAuthoring.ScenePath:p==1?VenusChallengeAuthoring.ScenePath:PlanetChallengeAuthoring.ScenePath(p));}
 [MenuItem("Gundam/Challenge/Open/1 - Mercury")]public static void Mercury()=>Open(0);
 [MenuItem("Gundam/Challenge/Open/2 - Venus")]public static void Venus()=>Open(1);
 [MenuItem("Gundam/Challenge/Open/3 - Mars")]public static void Mars()=>Open(2);
 [MenuItem("Gundam/Challenge/Open/4 - Jupiter")]public static void Jupiter()=>Open(3);
 [MenuItem("Gundam/Challenge/Open/5 - Saturn")]public static void Saturn()=>Open(4);
}
