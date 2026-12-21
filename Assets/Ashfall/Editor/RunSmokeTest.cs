using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;

namespace AshfallSurvivors.Editor
{
    // A real scene transition is used at each boundary. SessionState survives Play Mode domain reloads.
    [InitializeOnLoad]
    static class RunSmokeTest
    {
        const string Key="Ashfall.QA";
        static int step, previousScene;
        static double deadline;
        static float until;
        static RunSmokeTest()
        {
            EditorApplication.playModeStateChanged += state => {
                if(!SessionState.GetBool(Key,false)) return;
                if(state==PlayModeStateChange.EnteredEditMode) { SessionState.EraseBool(Key); return; }
                if(state!=PlayModeStateChange.EnteredPlayMode) return;
                step=previousScene=0; deadline=EditorApplication.timeSinceStartup+90;
                EditorApplication.update-=Tick; EditorApplication.update+=Tick;
            };
        }
        [MenuItem("Ashfall Survivors/Run Isolated Smoke Test")]
        static void StartTest()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AndroidDelivery.Verify();
            EditorSceneManager.OpenScene(AndroidDelivery.Scene);
            var save=Path.Combine(Application.persistentDataPath,"ashfall-smoke.json");
            foreach(var suffix in new[]{"",".bak",".tmp"}) if(File.Exists(save+suffix)) File.Delete(save+suffix);
            SessionState.SetBool(Key,true); EditorApplication.EnterPlaymode();
        }
        static void Require(bool value, string reason)
        {
            if(!value) throw new System.InvalidOperationException(reason);
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying){EditorApplication.update-=Tick;return;}
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Timeout at step "+step);
                var g=GameBootstrap.Instance;
                if(!g || !g.Meta || previousScene==g.GetInstanceID())return;
                switch(step)
                {
                    case 0:
                        Require(g.Meta.SelectSurvivor("mara",g.Content),"Select Mara");
                        previousScene=g.GetInstanceID();step++;g.StartRun();break;
                    case 1:
                        if(!g.UI || g.ElapsedSeconds<.3f)return;
                        Require(g.PlayerController.GetComponent<EmberRig>() && g.Upgrades.LevelOf("fleetfoot")==1,"Mara rig/passive");
                        g.PauseRun();Require(g.IsPaused && Time.timeScale==0,"Pause");g.ResumeRun();
                        g.PlayerController.Jump();until=g.ElapsedSeconds+.2f;step++;break;
                    case 2:
                        if(g.ElapsedSeconds<until)return;
                        Require(g.PlayerController.transform.position.y>1.25f,"Jump");
                        g.Experience.Collect(22); Require(g.Experience.Level==3 && Time.timeScale==0,"XP queue");step++;break;
                    case 3: case 4:
                        var button=Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.name.StartsWith("Upgrade Card"));
                        if(!button)return;
                        button.onClick.Invoke();step++;break;
                    case 5:
                        Require(Time.timeScale==1,"Draft did not resume");
                        foreach(var id in new[]{"acquire_gravecleaver","acquire_orbitshard","acquire_emberwake","acquire_graveflare","acquire_chainbrand","tempered","tempered","tempered","vitality","vitality","vitality","evolve_cinderbolt","evolve_gravecleaver"})
                            g.Upgrades.Apply(g.Content.upgrades.First(x=>x.id==id));
                        var weapons=g.PlayerController.GetComponents<AutoWeapon>();
                        Require(weapons.Length==6 && weapons.Count(w=>w.Definition.isEvolution)==2,"Weapon slots/evolution");
                        g.Ashfall.SurgeInterval=.6f;g.Ashfall.SurgeDuration=.6f;g.Ashfall.Initialize(RenderSettings.sun);
                        g.BossSpawnSeconds=g.ElapsedSeconds+1.5f;step++;break;
                    case 6:
                        var boss=EnemyController.ActiveEnemies.FirstOrDefault(e=>e.IsBoss);
                        if(!boss || g.Ashfall.CompletedSurgesThisRun<1)return;
                        boss.TakeDamage(g.BossMaxHealth*.51f);Require(boss.HealthFraction<=.5f,"Phase threshold");until=g.ElapsedSeconds+3;step++;break;
                    case 7:
                        if(g.ElapsedSeconds<until && !g.RunEnded)return;
                        EnemyController.ActiveEnemies.FirstOrDefault(e=>e.IsBoss)?.TakeDamage(10000);
                        Require(g.RunEnded && g.Meta.BossesDefeated==1 && g.Meta.AshShards>0,"Victory/rewards");
                        Require(g.Meta.SelectSurvivor("bram",g.Content),"Select Bram");
                        previousScene=g.GetInstanceID();step++;g.RestartRun();break;
                    case 8:
                        if(!g.UI || g.ElapsedSeconds<.3f)return;
                        Require(g.Upgrades.LevelOf("vitality")==1 && g.Meta.BossesDefeated==1,"Save reload/Bram");
                        g.PlayerHealth.TakeDamage(10000);Require(g.RunEnded && g.Meta.TotalRuns==2,"Defeat");
                        previousScene=g.GetInstanceID();step++;g.ReturnToMenu();break;
                    case 9:
                        Require(g.Meta.TotalRuns==2 && !g.PlayerController && Time.timeScale==1,"Return to camp");
                        Debug.Log("Ashfall smoke test PASSED");Stop();break;
                }
            }
            catch(System.Exception error){Debug.LogException(error);Stop();}
        }
        static void Stop(){EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();}
    }
}
