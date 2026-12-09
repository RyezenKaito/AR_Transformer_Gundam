using GundamGame.CombatDemo;
using UnityEngine;
namespace GundamGame
{
    public sealed class GameplayPreferences : MonoBehaviour
    {
        CharacterBattlePackage package;TurnBasedBattle.TurnBattleManager turns;
        float nextLookup;bool ownedScale;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap(){if(FindAnyObjectByType<GameplayPreferences>())return;var go=new GameObject("Gameplay Preferences");DontDestroyOnLoad(go);go.AddComponent<GameplayPreferences>();}
        void Update()
        {
            if(Time.unscaledTime>=nextLookup){nextLookup=Time.unscaledTime+.5f;package=FindFirstObjectByType<CharacterBattlePackage>();turns=FindFirstObjectByType<TurnBasedBattle.TurnBattleManager>();}
            if(BattlePauseOverlay.IsPaused||package&&(package.IsPaused||package.ExecutionActive))return;
            if(package||turns)
            {
                float speed=GameSettingsManager.Current.battleSpeed;Time.timeScale=speed;ownedScale=true;
                if(turns&&!Mathf.Approximately(turns.PlaybackSpeed,speed))turns.SetPlaybackSpeed(speed);
            }
            else if(ownedScale){Time.timeScale=1;ownedScale=false;}
        }
        void OnDestroy(){if(ownedScale)Time.timeScale=1;}
    }
}
