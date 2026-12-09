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
        void LateUpdate()
        {
            LocalizationManager.FlushPendingText();
            // Runs after every gameplay/HUD script (order 31000) and before the Canvas
            // rebuild, so a label rewritten with source text this frame is translated
            // before it is ever drawn.
            LocalizationManager.RebindChangedLabels();
        }
        void OnDestroy(){if(instance==this)instance=null;}
    }
}
