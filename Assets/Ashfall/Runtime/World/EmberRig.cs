using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace AshfallSurvivors
{
    public sealed class EmberRig : MonoBehaviour
    {
        const string Path = "Ashfall/Forge/";
        static readonly Dictionary<string,Mesh> library = new Dictionary<string,Mesh>();
        static Material alloy;
        public static Material Alloy => alloy ? alloy : (alloy = new Material(Resources.Load<Shader>(Path+"Ember")));
        public static Mesh Read(string name)
        {
            if(library.TryGetValue(name,out Mesh saved) && saved) return saved;
            var asset=Resources.Load<TextAsset>(Path+name); if(!asset) return null;
            using(var stream=new BinaryReader(new MemoryStream(asset.bytes)))
            {
                int count=(int)stream.BaseStream.Length/24;
                Vector3[] pos=new Vector3[count]; Color32[] colors=new Color32[count]; Vector2[] joints=new Vector2[count]; int[] indices=new int[count];
                for(int i=0;i<count;i++){
                    pos[i]=new Vector3(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
                    colors[i]=new Color32(stream.ReadByte(),stream.ReadByte(),stream.ReadByte(),stream.ReadByte());
                    joints[i]=new Vector2(stream.ReadSingle(),stream.ReadSingle());indices[i]=i;
                }
                Mesh mesh=new Mesh {name=name,vertices=pos,colors32=colors,uv=joints,triangles=indices};mesh.RecalculateNormals();
                Bounds bounds=mesh.bounds;bounds.Expand(1.5f);mesh.bounds=bounds;mesh.UploadMeshData(true);library[name]=mesh;return mesh;
            }
        }
        public static GameObject Form(string id,Vector3 at){
            GameObject go=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer));go.transform.position=at;
            go.GetComponent<MeshFilter>().sharedMesh=Read(id);go.GetComponent<MeshRenderer>().sharedMaterial=Alloy;return go;
        }
        MeshFilter skin; Mesh near,far; MeshRenderer surface; Transform shadow;
        MaterialPropertyBlock props;
        void Awake(){props=new MaterialPropertyBlock();}
        Quaternion facing; Vector3 last; float step,motion,attack,span,flash,heat,result; int pattern; string role; bool hero,boss,ending,won;
        public static bool Dress(GameObject root,string id)
        {
            var mesh=Read(id);if(!mesh)return false;
            var rig=root.GetComponent<EmberRig>() ?? root.AddComponent<EmberRig>();
            rig.Bind(id,mesh);return true;
        }
        void Bind(string id,Mesh mesh){
            role=id;boss=id=="ashwarden";hero=id=="bram"||id=="mara";
            if(!skin){
                var model=Form(id,transform.position);model.transform.SetParent(transform,false);
                skin=model.GetComponent<MeshFilter>();surface=model.GetComponent<MeshRenderer>();
                shadow=Verge.Decal("glow",Vector3.zero,Color.black,2.4f).transform;shadow.SetParent(transform,false);
            }
            GetComponent<Renderer>().enabled=false;
            near=mesh;far=Read(id+"_far") ?? near;skin.sharedMesh=near;skin.name=id;
            props.Clear(); pattern=0; span=0;
            float scale=boss?1.47f:hero?1.2f:id=="ashling"?.75f:1;
            skin.transform.localScale=Vector3.one*scale;
            facing=transform.rotation;last=transform.position;skin.transform.localPosition=Vector3.down*last.y/transform.lossyScale.y;
            shadow.localPosition=skin.transform.localPosition+Vector3.up*.025f;
            skin.transform.localRotation=Quaternion.identity;attack=motion=heat=flash=result=0;ending=false;step=GetInstanceID()%21;surface.SetPropertyBlock(null);
        }
        public void Strike(float seconds,int style=0){attack=span=seconds;pattern=style;}
        public void Hit(){flash=.12f;}
        public void Enrage(){heat=.56f;}
        public void Finish(bool victory){ending=true;won=victory;}
        public void Fall(){
            var body=GameBootstrap.Instance.Pools.Rent("echo",AshEcho.Create);
            body.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);
            body.transform.localScale=skin.transform.lossyScale;
            body.GetComponent<MeshFilter>().sharedMesh=skin.sharedMesh;
            body.GetComponent<AshEcho>().Begin(boss,props);
            if(boss)Sigil.Arc(transform.position,7,new Color(1,.57f,.19f),180,0,true);
        }
        void LateUpdate(){
            if(!skin)return;
            float dt=ending?Time.unscaledDeltaTime:Time.deltaTime;if(dt<=0)return;
            if(!hero && !boss && GameBootstrap.Instance && GameBootstrap.Instance.PlayerController){
                float sq=(transform.position-GameBootstrap.Instance.PlayerController.transform.position).sqrMagnitude;
                Mesh next=sq>(Verge.Eco?42:118)?far:near;if(skin.sharedMesh!=next)skin.sharedMesh=next;
            }
            Vector3 delta=transform.position-last;last=transform.position;
            attack=Mathf.Max(0,attack-dt);flash=Mathf.Max(0,flash-dt);
            if(!surface.isVisible && !hero)return;
            motion=Mathf.MoveTowards(motion,Mathf.Clamp01(delta.magnitude/dt*.69f),dt*8);
            float rate=role=="cinderstalker"?16:boss||role=="slagbound"?6:11;
            step+=dt*Mathf.Lerp(2.6f,rate,motion);
            float wave=Mathf.Sin(step);float swing=Mathf.Sin(Mathf.PI*attack/Mathf.Max(.01f,span));
            float lift=Mathf.Abs(wave)*motion*.079f+.017f*(1+wave);
            if(role=="ashcaller"||role=="hollowmire")lift+=.14f+.09f*wave;
            float arm=swing*(boss?2.25f:role=="slagbound"?1.88f:1.25f);
            float spread=swing*(pattern==2||role=="cinderelite"||role=="hollowmire"?1.48f:.21f);
            float lean=.08f*motion-flash*1.1f+swing*(role=="cinderstalker"?.41f:-.135f);
            if(hero && !ending && GameBootstrap.Instance.PlayerController){
                var heroMotor=GameBootstrap.Instance.PlayerController;
                shadow.position=new Vector3(transform.position.x,.025f,transform.position.z);
                if(heroMotor.Dodging){lean=.62f;lift=.08f;spread+=.28f;}
                else if(!heroMotor.Grounded){wave=.8f;spread+=.52f;lean=.17f;}
                else if(heroMotor.Running){step+=dt*motion*4;lean+=.12f*motion;}
            }
            if(ending){result=Mathf.Min(1,result+dt*1.6f);arm=won?2.45f*result:0;lean=won?0:result*1.49f;}
            facing=Quaternion.Slerp(facing,transform.rotation,1-Mathf.Exp(-15*dt));
            skin.transform.rotation=facing*Quaternion.Euler(0,pattern==1?swing*47:0,0);
            props.SetVector("_Pose",new Vector4(wave*motion*.57f,lift,.11f*wave+.25f*motion,lean));
            props.SetVector("_Action",new Vector4(arm,spread,flash*8,heat+swing*.42f));surface.SetPropertyBlock(props);
        }
    }
 }
