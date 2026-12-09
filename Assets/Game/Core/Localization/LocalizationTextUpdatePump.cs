using UnityEngine;

namespace GundamGame
{
    // Process only labels reported by TMP; never scan the scene every frame.
    [DefaultExecutionOrder(31000)]
    public sealed class LocalizationTextUpdatePump : MonoBehaviour
    {
        static LocalizationTextUpdatePump instance;
        internal static void EnsureExists()
        {
            if(instance)return;
            var root=new GameObject("Localization Text Updates");
            DontDestroyOnLoad(root);instance=root.AddComponent<LocalizationTextUpdatePump>();
        }
        void LateUpdate()=>LocalizationManager.FlushPendingText();
        void OnDestroy(){if(instance==this)instance=null;}
    }
}
