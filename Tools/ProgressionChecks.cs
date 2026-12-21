// Standalone .NET Framework test harness. Not imported by Unity. Compile with the three production
// files listed in README. Test doubles isolate the rules; they do not test Unity serialization/physics.
using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using AshfallSurvivors;
namespace UnityEngine {
    public class ScriptableObject {}
    public class MonoBehaviour { protected MonoBehaviour gameObject => this; public T AddComponent<T>() where T:new()=>new T(); }
    public class CreateAssetMenuAttribute:Attribute {public string fileName, menuName;}
    public class MinAttribute:Attribute {public MinAttribute(float min){} }
    public class RangeAttribute:Attribute {public RangeAttribute(float a,float b){} }
    public class TextAreaAttribute:Attribute {}
    public struct Vector3 {public Vector3(float x,float y,float z){} }
    public struct Color {public Color(float r,float g,float b){} }
    static class Application {public static readonly string persistentDataPath=Path.Combine(Path.GetTempPath(),"AshfallTests-"+Guid.NewGuid());}
    static class Debug {public static void LogError(string s)=>Console.WriteLine(s);public static void LogWarning(string s)=>Console.WriteLine(s);}
    static class JsonUtility {
        public static T FromJson<T>(string s)=>new JavaScriptSerializer().Deserialize<T>(s);
        public static string ToJson(object data,bool pretty)=>new JavaScriptSerializer().Serialize(data);
    }
    static class Mathf {
        public static int RoundToInt(float x)=>(int)Math.Round(x);
        public static int Clamp(int x,int a,int b)=>Math.Min(b,Math.Max(a,x));
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static int Min(int a,int b)=>Math.Min(a,b);
    }
    static class Random {static System.Random rng=new System.Random(23);public static int Range(int a,int b)=>rng.Next(a,b);}
}
namespace AshfallSurvivors {
    public class PlayerController {public float bonus;public void AddMoveSpeed(float x)=>bonus+=x;}
    public class PlayerHealth {public float bonus;public void IncreaseMaxHealth(float x)=>bonus+=x;public void Heal(float x){} }
    public class PlayerExperience {public void AddExperienceMultiplier(float x){} }
    public class AutoWeapon {
        public WeaponData Definition;public float damage;
        public void Configure(WeaponData d){Definition=d;damage=d.damage;}
        public void ImproveRate(float factor){} public void IncreaseDamagePercent(float x)=>damage*=1+x;
    }
}
class Checks {
    static AshfallContentCatalog catalog=new AshfallContentCatalog();
    static MetaProgression Reload(){var m=new MetaProgression();m.Configure(catalog);m.Initialize();return m;}
    static int count;
    static void Check(bool valid,string test){if(!valid)throw new Exception(test);count++;}
    static void Main(){
        string folder=UnityEngine.Application.persistentDataPath;
        try {
            var m=Reload();var path=Path.Combine(folder,"ashfall-save.json");
            Check(m.TotalRuns==0 && m.AshShards==0,"fresh profile");
            Check(!m.TryPurchase("vitality"),"insufficient funds");
            Check(m.CompleteRun(true,100,10,3)==359,"surge, victory and achievement payout");
            Check(m.CompleteRun(false,1,1,0)==1,"no repeated achievement rewards");
            Check(m.TryPurchase("resource_gain") && m.AshShards==300,"purchase");
            Check(m.CompleteRun(false,10,1,0)==11,"resource bonus");
            Check(m.SelectSurvivor("bram",catalog) && !m.SelectSurvivor("unknown",catalog),"survivor IDs");
            m=Reload();Check(m.GetSelectedSurvivor(catalog).id=="bram" && m.AshShards==311,"persistence");
            File.WriteAllText(path,"{}");m=Reload();Check(m.AshShards==311,"backup recovery");
            File.WriteAllText(path,"{\"schemaVersion\":99}");m=Reload();Check(File.Exists(path+".unsupported-v99") && m.AshShards==311,"future save preservation");
            File.WriteAllText(path,"{\"schemaVersion\":1,\"ashShards\":-1,\"permanentUpgrades\":[{\"id\":\"tempered\",\"rank\":4},{\"id\":\"tempered\",\"rank\":35}]}");m=Reload();
            Check(m.AshShards==0 && m.Rank("tempered")==10 && File.ReadAllText(path).Contains("\"schemaVersion\":3"),"migration and duplicate ranks");
            var u=new RunUpgradeSystem();var first=new AutoWeapon();first.Configure(catalog.weapons[0]);var movement=new PlayerController();var hp=new PlayerHealth();
            u.Configure(movement,hp,first,new PlayerExperience(),catalog,.04f);
            void Apply(string id)=>u.Apply(catalog.upgrades.Single(x=>x.id==id));
            u.ApplyStartingPassive("vitality");Check(hp.bonus==15,"starting passive");
            Apply("evolve_cinderbolt");Check(!first.Definition.isEvolution,"early evolution rejected");
            for(int i=0;i<100;i++)Check(u.Draft(3).Select(o=>o.id).Distinct().Count()==3,"unique draft");
            foreach(var offer in catalog.upgrades.Where(x=>x.kind==UpgradeKind.AcquireWeapon))u.Apply(offer);
            Apply("vitality");Apply("vitality");Apply("evolve_gravecleaver");Check(u.LevelOf("evolve_gravecleaver")==1,"Last Rite");
            Apply("tempered");Apply("tempered");Apply("tempered");Apply("evolve_cinderbolt");
            Check(first.Definition.id=="ashstorm" && Math.Abs(first.damage-30*1.04*Math.Pow(1.08,3))<.001,"Ashstorm inherits buffs");
            for(int i=0;i<10;i++)Apply("tempered");Check(u.LevelOf("tempered")==5,"rank cap");
            Check(!u.Draft(99).Any(x=>x.kind==UpgradeKind.EvolveWeapon||x.kind==UpgradeKind.AcquireWeapon),"exhausted weapon choices");
            Console.WriteLine("PASS: "+count+" isolated progression assertions");
        } finally {if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }
}
