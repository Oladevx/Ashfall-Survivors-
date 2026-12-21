#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AshfallSurvivors.Editor
{
    public static class CreatePrototypeScene
    {
        [MenuItem("Ashfall Survivors/Create Prototype Scene")]
        public static void Create()
        {
            PlayerSettings.productName = "Ashfall Survivors";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            const string folder = "Assets/Scenes";
            const string scenePath = folder + "/AshfallPrototype.unity";
            const string contentFolder = "Assets/Ashfall/Content/Definitions";
            const string contentPath = contentFolder + "/AshfallContent.asset";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Ashfall/Content")) AssetDatabase.CreateFolder("Assets/Ashfall", "Content");
            if (!AssetDatabase.IsValidFolder(contentFolder)) AssetDatabase.CreateFolder("Assets/Ashfall/Content", "Definitions");
            AshfallContentCatalog catalog = AssetDatabase.LoadAssetAtPath<AshfallContentCatalog>(contentPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AshfallContentCatalog>();
                AssetDatabase.CreateAsset(catalog, contentPath);
            }
            AshfallContentCatalog defaultCatalog = ScriptableObject.CreateInstance<AshfallContentCatalog>();
            var upgrades = new List<UpgradeData>(catalog.upgrades ?? new UpgradeData[0]);
            bool changed = false;
            UpgradeData legacyCollector = upgrades.Find(item => item != null && item.id == "grave_collector");
            if (legacyCollector != null && !upgrades.Exists(item => item != null && item.id == "collector"))
            {
                legacyCollector.id = "collector";
                changed = true;
            }
            foreach (UpgradeData defaultUpgrade in defaultCatalog.upgrades)
            {
                if (!upgrades.Exists(item => item != null && item.id == defaultUpgrade.id))
                {
                    upgrades.Add(defaultUpgrade);
                    changed = true;
                }
            }
            if (changed || catalog.upgrades == null)
            {
                catalog.upgrades = upgrades.ToArray();
                EditorUtility.SetDirty(catalog);
            }
            var weaponData = new List<WeaponData>(catalog.weapons ?? new WeaponData[0]);
            foreach (WeaponData defaultWeapon in defaultCatalog.weapons)
            {
                if (weaponData.Exists(item => item != null && item.id == defaultWeapon.id)) continue;
                weaponData.Add(defaultWeapon);
                changed = true;
            }
            if (changed || catalog.weapons == null)
            {
                catalog.weapons = weaponData.ToArray();
                EditorUtility.SetDirty(catalog);
            }
            var survivors = new List<SurvivorData>(catalog.survivors ?? new SurvivorData[0]);
            foreach (SurvivorData defaultSurvivor in defaultCatalog.survivors)
                if (!survivors.Exists(item => item != null && item.id == defaultSurvivor.id)) { survivors.Add(defaultSurvivor); changed = true; }
            if (catalog.survivors == null || survivors.Count != catalog.survivors.Length) { catalog.survivors = survivors.ToArray(); changed = true; }

            var passives = new List<PassiveData>(catalog.passives ?? new PassiveData[0]);
            foreach (PassiveData defaultPassive in defaultCatalog.passives)
                if (!passives.Exists(item => item != null && item.id == defaultPassive.id)) { passives.Add(defaultPassive); changed = true; }
            if (catalog.passives == null || passives.Count != catalog.passives.Length) { catalog.passives = passives.ToArray(); changed = true; }

            var enemies = new List<EnemyData>(catalog.enemies ?? new EnemyData[0]);
            foreach (EnemyData defaultEnemy in defaultCatalog.enemies)
                if (!enemies.Exists(item => item != null && item.id == defaultEnemy.id)) { enemies.Add(defaultEnemy); changed = true; }
            if (catalog.enemies == null || enemies.Count != catalog.enemies.Length) { catalog.enemies = enemies.ToArray(); changed = true; }

            var achievements = new List<AchievementData>(catalog.achievements ?? new AchievementData[0]);
            foreach (AchievementData defaultAchievement in defaultCatalog.achievements)
            {
                if (achievements.Exists(item => item != null && item.id == defaultAchievement.id)) continue;
                achievements.Add(defaultAchievement);
                changed = true;
            }
            if (changed || catalog.achievements == null)
            {
                catalog.achievements = achievements.ToArray();
                EditorUtility.SetDirty(catalog);
            }
            UnityEngine.Object.DestroyImmediate(defaultCatalog);
            AssetDatabase.SaveAssets();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject bootstrap = new GameObject("GameBootstrap");
            GameBootstrap game = bootstrap.AddComponent<GameBootstrap>();
            game.Content = catalog;
            EditorSceneManager.SaveScene(scene, scenePath);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(item => item.path == scenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            AssetDatabase.Refresh();
            Debug.Log("Ashfall prototype scene created and added to the build scene list: " + scenePath);
        }
    }
}
#endif
