using UnityEngine;

namespace GundamCampaign
{
    public static class CampaignUI
    {
        public static readonly Color Ink=new Color(.025f,.06f,.08f,.94f), Cyan=new Color(.35f,.93f,.91f), Muted=new Color(.62f,.74f,.76f), Gold=new Color(1,.77f,.37f);
        static GUIStyle label,button;
        public static void Rect(Rect rect,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
        public static void Text(Rect rect,string text,int size=16,Color? color=null,TextAnchor alignment=TextAnchor.UpperLeft)
        {
            if(label==null)label=new GUIStyle(GUI.skin.label){wordWrap=true,richText=false};
            label.fontSize=size;label.fontStyle=size>=22?FontStyle.Bold:FontStyle.Normal;label.alignment=alignment;label.normal.textColor=color??Color.white;
            GUI.Label(rect,text,label);
        }
        public static bool Button(Rect rect,string text,bool enabled=true)
        {
            if(button==null){button=new GUIStyle(GUI.skin.button){fontSize=15,fontStyle=FontStyle.Bold};button.normal.textColor=Cyan;button.hover.textColor=Color.white;}
            bool old=GUI.enabled;GUI.enabled=enabled;bool pressed=GUI.Button(rect,text,button);GUI.enabled=old;return pressed;
        }
        public static Matrix4x4 Begin()
        {
            var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1280f,Screen.height/720f,1));return old;
        }
    }
}
