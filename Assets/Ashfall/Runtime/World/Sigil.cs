using UnityEngine;
namespace AshfallSurvivors
{
    public sealed class Sigil : MonoBehaviour
    {
        static readonly Sigil[] pool=new Sigil[24];static int cursor;
        LineRenderer line;float age,life,width;bool grow,realTime;
        static Sigil Rent(Color color,float duration,float thickness){
            int i=cursor++%(Verge.Eco?14:pool.Length);
            if(!pool[i]){
                var slot=pool[i]=new GameObject("Sigil ribbon").AddComponent<Sigil>();
                slot.line=slot.gameObject.AddComponent<LineRenderer>();slot.line.sharedMaterial=Verge.Ink();slot.line.useWorldSpace=false;
            }
            var fx=pool[i];fx.gameObject.SetActive(true);fx.age=0;fx.life=duration;fx.width=thickness;fx.line.widthMultiplier=thickness;
            fx.line.startColor=color;fx.line.endColor=Color.Lerp(color,Color.white,.51f);fx.transform.localScale=Vector3.one;fx.grow=fx.realTime=false;return fx;
        }
        public static void Arc(Vector3 at,float radius,Color color,float extent=180,float yaw=0,bool real=false){
            var fx=Rent(color,real?.82f:.33f,real?.21f:.132f);fx.realTime=real;fx.grow=true;
            at.y=extent<179?.91f:.115f;fx.transform.position=at;fx.line.positionCount=41;
            for(int j=0;j<=40;j++){float a=Mathf.Deg2Rad*(yaw+extent*(j/20f-1));fx.line.SetPosition(j,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*radius);}
        }
        public static void Bolt(Vector3 from,Vector3 to){
            var fx=Rent(new Color(.46f,.83f,1),.22f,.11f);fx.transform.position=from;fx.line.positionCount=11;
            for(int i=0;i<=10;i++)fx.line.SetPosition(i,(to-from)*(i*.1f)+Vector3.up*(i==0||i==10?0:Mathf.Sin(i*39+Time.time)*.28f));
        }
        public static void Trail(GameObject obj,Color color){
            var ribbon=obj.GetComponent<TrailRenderer>()??obj.AddComponent<TrailRenderer>();ribbon.sharedMaterial=Verge.Ink();ribbon.time=.146f;ribbon.minVertexDistance=.13f;
            ribbon.startWidth=.225f;ribbon.endWidth=0;ribbon.startColor=Color.Lerp(color,Color.white,.49f);ribbon.endColor=color;ribbon.Clear();
        }
        void Update(){age+=realTime?Time.unscaledDeltaTime:Time.deltaTime;float t=Mathf.Clamp01(age/life);if(grow)transform.localScale=Vector3.one*(1-.66f*(1-t)*(1-t));line.widthMultiplier=width*(1-t*t);if(t>=1)gameObject.SetActive(false);}
    }
}