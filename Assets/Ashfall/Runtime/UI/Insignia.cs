using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
namespace AshfallSurvivors
{
    public sealed class Insignia : MonoBehaviour
    {
        const string Root="Ashfall/Forge/";
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        static Font title;
        CanvasGroup group;float age;
        public static Sprite Art(string id,int edge=0){
            if(sprites.TryGetValue(id,out var saved)&&saved)return saved;
            var texture=Resources.Load<Texture2D>(Root+id);
            if(!texture){Debug.LogWarning("Missing Ashfall artwork: "+id);if(id!="omen")return Art("omen");return null;}
            Sprite sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*edge);
            sprites[id]=sprite;return sprite;
        }
        public static void Frame(Image image,string id){image.sprite=Art(id,20);image.type=Image.Type.Sliced;image.color=Color.white;}
        public static void Style(Image image,string name){
            if(name.Contains("Joystick")){image.sprite=Art(name.Contains("Knob")?"glow":"omen");image.color=new Color(1,.81f,.55f,.8f);return;}
            if(name=="Main Menu"||name.Contains("Flash")||name.Contains("Viewport")||name.Contains("Background"))return;
            Frame(image,name=="Button"?"brass":"vellum");
            if(name!="Button" && !name.Contains("Boss") && !name.Contains("Card"))image.gameObject.AddComponent<Insignia>();
        }
        public static void Type(Text t,bool display){
            t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Min(14,t.fontSize);t.resizeTextMaxSize=t.fontSize;
            t.color=display?new Color(1,.865f,.64f):new Color(.985f,.946f,.87f);
            if(display){if(!title)title=Resources.Load<Font>(Root+"Cinzel");if(title){t.font=title;t.fontStyle=FontStyle.Normal;}}
            var shadow=t.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.93f);shadow.effectDistance=new Vector2(1,-2);
        }
        public static Image Plate(Transform parent,string id,Vector2 min,Vector2 max,float alpha){
            var obj=new GameObject(id,typeof(RectTransform),typeof(Image));obj.transform.SetParent(parent,false);
            var img=obj.GetComponent<Image>();img.raycastTarget=false;img.sprite=Art(id);img.color=new Color(1,1,1,alpha);
            var rt=img.rectTransform;rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;return img;
        }
        void OnEnable(){group=GetComponent<CanvasGroup>()??gameObject.AddComponent<CanvasGroup>();age=0;group.alpha=0;enabled=true;}
        void Update(){if(age>=.2f)return;age+=Time.unscaledDeltaTime;group.alpha=Mathf.Clamp01(age*5);transform.localScale=Vector3.one*Mathf.Lerp(.965f,1,group.alpha);}
    }
}
