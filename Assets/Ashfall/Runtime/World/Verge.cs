using UnityEngine;
using System.Collections.Generic;
namespace AshfallSurvivors
{
    public sealed class Verge : MonoBehaviour
    {
        public static bool Eco {get;private set;}
        const string Dir="Ashfall/Forge/";
        static readonly Dictionary<string,Material> inks=new Dictionary<string,Material>();
        static Mesh tile;
        Transform focus;ParticleSystem ash;
        Light hearth;
        float surgeGlow;
        bool lastSurge;
        readonly List<Transform> flames=new List<Transform>();
        public static void Quality(){
            Eco=PlayerPrefs.GetInt("ashfall_eco",Application.isMobilePlatform?1:0)==1;
            Application.targetFrameRate=Eco?30:60;
            QualitySettings.shadows=Eco?ShadowQuality.Disable:ShadowQuality.HardOnly;
            QualitySettings.shadowDistance=32;QualitySettings.pixelLightCount=1;
#if UNITY_ANDROID && !UNITY_EDITOR
            int w=Mathf.Max(Display.main.systemWidth,Display.main.systemHeight),h=Mathf.Min(Display.main.systemWidth,Display.main.systemHeight);
            if(w>0 && h>0){int height=Mathf.Min(h,Eco?720:1080);Screen.SetResolution(w*height/h,height,true);}
#endif
        }
        public static Material Ink(string shape=""){
            if(inks.TryGetValue(shape,out var existing)&&existing)return existing;
            Material ink=new Material(Resources.Load<Shader>(Dir+"Wisp"));if(shape!="")ink.mainTexture=Resources.Load<Texture2D>(Dir+shape);
            inks[shape]=ink;return ink;
        }
        public static void Paint(GameObject go,string shape,Color color){
            if(!tile){tile=new Mesh {name="Ground projection",vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)},uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},colors=new[]{Color.white,Color.white,Color.white,Color.white},triangles=new[]{0,1,2,0,2,3}};}
            go.GetComponent<MeshFilter>().sharedMesh=tile;var render=go.GetComponent<MeshRenderer>();render.sharedMaterial=Ink(shape);
            var props=new MaterialPropertyBlock();props.SetColor("_Tint",color);render.SetPropertyBlock(props);
        }
        public static GameObject Decal(string shape,Vector3 where,Color color,float width){
            var go=new GameObject(shape,typeof(MeshFilter),typeof(MeshRenderer));go.transform.position=where;go.transform.localScale=Vector3.one*width;Paint(go,shape,color);return go;
        }
        public void Build(GameObject floor,Light sun,Transform player){
            focus=player;var material=floor.GetComponent<Renderer>().material;material.mainTexture=Resources.Load<Texture2D>(Dir+"stone");material.color=Color.white;material.SetFloat("_Glossiness",.08f);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.65f,.71f,.86f);RenderSettings.ambientEquatorColor=new Color(.46f,.43f,.52f);RenderSettings.ambientGroundColor=new Color(.32f,.24f,.23f);
            sun.shadows=LightShadows.Hard;sun.shadowStrength=.53f;RenderSettings.sun=sun;
            var shelf=Instantiate(floor,new Vector3(0,-.12f,0),Quaternion.identity);shelf.name="Distant caldera";shelf.GetComponent<Collider>().enabled=false;shelf.transform.localScale*=2;
            for(int i=0;i<12;i++){
                Quaternion facing=Quaternion.Euler(0,90-i*30,0); Vector3 dir=facing*Vector3.forward;
                Place("gate",dir*(51+i%3),facing,1+i%3*.22f);
                FuneralFire(dir*39);Place("relics",dir*38,facing,.85f);
            }
            foreach(Vector3 site in new[]{new Vector3(-11,0,7),new Vector3(13,0,9),new Vector3(18,0,5),new Vector3(-18,0,-9),new Vector3(9,0,-16),new Vector3(25,0,-13),new Vector3(-28,0,15)}){
                Place("relics",site,Quaternion.Euler(0,site.x*34,0),1.24f);
                if(site.z>0)FuneralFire(site);
            }
            Decal("omen",Vector3.up*.012f,new Color(.95f,.67f,.34f,.47f),18);
            if(!Eco){
                hearth=new GameObject("Pyre bounce").AddComponent<Light>();
                hearth.type=LightType.Point;hearth.range=7.5f;hearth.color=new Color(1,.38f,.11f);
                hearth.shadows=LightShadows.None;hearth.enabled=false;
                QualitySettings.pixelLightCount=2;
            }
            ash=new GameObject("Cinder drift").AddComponent<ParticleSystem>();ash.Stop();
            var m=ash.main;m.maxParticles=Eco?48:125;m.startLifetime=5;m.startSize=new ParticleSystem.MinMaxCurve(.04f,.14f);m.startSpeed=.93f;m.startColor=new Color(1,.59f,.21f);m.simulationSpace=ParticleSystemSimulationSpace.World;
            var s=ash.shape;s.shapeType=ParticleSystemShapeType.Box;s.scale=new Vector3(30,18,3);
            ash.transform.rotation=Quaternion.Euler(-65,50,0);ash.GetComponent<ParticleSystemRenderer>().sharedMaterial=Ink("glow");var e=ash.emission;e.rateOverTime=Eco?9:24;ash.Play();
        }
        void Place(string id,Vector3 at,Quaternion rotation,float size){var obj=EmberRig.Form(id,at);obj.transform.rotation=rotation;obj.transform.localScale=Vector3.one*size;}
        void FuneralFire(Vector3 site){
            Place("pyre",site,Quaternion.identity,.86f);flames.Add(Decal("glow",site+Vector3.up*.04f,new Color(1,.29f,.03f,.82f),6).transform);
            var halo=Decal("glow",site+Vector3.up*1.39f,new Color(1,.48f,.14f,.86f),2.6f);halo.transform.rotation=Quaternion.Euler(-37,0,0);
        }
        void LateUpdate(){
            if(!focus || Time.timeScale<=0)return;
            ash.transform.position=focus.position;
            bool surge=GameBootstrap.Instance.Ashfall.IsSurging;
            if(surge!=lastSurge){
                var main=ash.main;var emission=ash.emission;
                main.startSpeed=surge?2.75f:.93f;
                main.startColor=surge?new Color(1,.23f,.065f):new Color(1,.59f,.21f);
                emission.rateOverTime=surge?(Eco?18:48):(Eco?9:24);
                main.startLifetime=surge?2.5f:5f;
                lastSurge=surge;
            }
            surgeGlow=Mathf.MoveTowards(surgeGlow,surge?1:0,Time.deltaTime*1.5f);
            float closest=100f;Transform nearest=null;
            for(int i=0;i<flames.Count;i++){
                var fire=flames[i];float d=(fire.position-focus.position).sqrMagnitude;
                if(d<closest){closest=d;nearest=fire;}
                if(d>625)continue;
                fire.localScale=Vector3.one*(6+surgeGlow*2.5f+Mathf.Sin(i+Time.time*9)*.47f+Mathf.Sin(i*4+Time.time*19)*.24f);
            }
            if(hearth){
                hearth.enabled=nearest!=null;
                if(nearest){hearth.transform.position=nearest.position+Vector3.up*2;
                    hearth.intensity=(1-closest/100f)*(2.3f+surgeGlow+Mathf.Sin(Time.time*11)*.32f);}
            }
        }
    }
}