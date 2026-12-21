using UnityEngine;
namespace AshfallSurvivors
{
    public sealed class AshEcho : MonoBehaviour
    {
        float elapsed,length; Renderer skin; MaterialPropertyBlock block;bool major;
        void Awake(){block=new MaterialPropertyBlock();}
        public static GameObject Create(){
            var body=EmberRig.Form("ashling",Vector3.zero);body.AddComponent<AshEcho>();return body;
        }
        public void Begin(bool boss,MaterialPropertyBlock pose){
            elapsed=0;major=boss;length=boss?1.58f:.36f;skin=GetComponent<Renderer>();skin.SetPropertyBlock(pose);skin.GetPropertyBlock(block);
        }
        void Update(){
            elapsed+=major?Time.unscaledDeltaTime:Time.deltaTime;float t=elapsed/length;
            block.SetFloat("_Fade",t);block.SetVector("_Pose",new Vector4(0,0,-t,t*1.34f));skin.SetPropertyBlock(block);
            if(t>=1)GameBootstrap.Instance.Pools.Release(gameObject,"echo");
        }
    }
}
