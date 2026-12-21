using UnityEngine;
using UnityEngine.SceneManagement;

namespace AshfallSurvivors
{
    /// <summary>Scene bootstrap; simulation roots retain their original colliders.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }
        static bool launchRunAfterReload;
        bool runStarted;
        bool isPaused;
        public bool IsPaused => isPaused;
        public PlayerController PlayerController { get; private set; }
        public CameraFollow CameraFollow { get; private set; }
        public PlayerHealth PlayerHealth { get; private set; }
        public AutoWeapon PlayerWeapon { get; private set; }
        public PlayerExperience Experience { get; private set; }
        public RunUpgradeSystem Upgrades { get; private set; }
        public GameUI UI { get; private set; }
        public AshfallController Ashfall { get; private set; }
        public ObjectPoolService Pools { get; private set; }
        public AudioDirector Audio { get; private set; }
        public VfxDirector Vfx { get; private set; }
        public MetaProgression Meta { get; private set; }
        public AshfallContentCatalog Content;
        public bool RunEnded { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int KillCount { get; private set; }
        public float BossMaxHealth = 900f;
        public float BossSpawnSeconds = 300f;
        bool bossSpawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { launchRunAfterReload = false; Instance = null; Time.timeScale = 1; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            if (Content == null) Content = ScriptableObject.CreateInstance<AshfallContentCatalog>();
            Audio = AudioDirector.Ensure();
            Meta = gameObject.AddComponent<MetaProgression>();
            Meta.Configure(Content);
            Meta.Initialize();
            BossMaxHealth = Content.bossHealth;
            BossSpawnSeconds = Content.stageBossTime;
            if (launchRunAfterReload)
            {
                launchRunAfterReload = false;
                Pools = gameObject.AddComponent<ObjectPoolService>();
                BuildPrototypeWorld();
            }
            else BuildFrontEnd();
        }

        void Update()
        {
            if (!runStarted || RunEnded || Time.timeScale <= 0) return;
            ElapsedSeconds += Time.deltaTime;
            UI?.SetRunTime(ElapsedSeconds);
            if (!bossSpawned && ElapsedSeconds >= BossSpawnSeconds)
            {
                bossSpawned = true;
                Audio?.Play(AshfallAudioCue.BossArrival);
                GetComponent<EnemySpawner>()?.SpawnBoss();
            }
            foreach (EnemyController enemy in EnemyController.ActiveEnemies)
                if (enemy != null && enemy.IsBoss) { UI?.SetBossHealth(enemy.HealthFraction); break; }
        }

        void BuildFrontEnd()
        {
            Verge.Quality();
            QualitySettings.vSyncCount = 0;
            FrontEndUI frontEnd = gameObject.AddComponent<FrontEndUI>();
            frontEnd.Build(Content, Meta);
        }

        void BuildPrototypeWorld()
        {
            Verge.Quality();
            Vfx = gameObject.AddComponent<VfxDirector>(); Vfx.Initialize();
            runStarted = true;
            QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            RenderSettings.ambientLight = new Color(0.45f, 0.43f, 0.42f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ashen Verge — Caldera";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            ground.GetComponent<Renderer>().material.color = new Color(0.19f, 0.18f, 0.17f);

            CreateArenaLandmarks();
            GameObject lightObject = new GameObject("Key Light");
            Light light = lightObject.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.15f; light.color = new Color(1f, 0.86f, 0.72f);
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "ASHFALL — Survivor";
            player.transform.position = new Vector3(0f, 1f, 0f);
            player.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            Rigidbody body = player.AddComponent<Rigidbody>();
            PlayerController = player.AddComponent<PlayerController>();
            SurvivorData survivor = Meta != null ? Meta.GetSelectedSurvivor(Content) : null;
            if (survivor == null && Content.survivors != null && Content.survivors.Length > 0) survivor = Content.survivors[0];
            if (!VisualModelLoader.Apply(player, survivor != null ? survivor.id : "mara")) player.GetComponent<Renderer>().material.color = new Color(0.22f, 0.48f, 0.55f);
            PlayerHealth = player.AddComponent<PlayerHealth>();
            Experience = player.AddComponent<PlayerExperience>();
            PlayerWeapon = player.AddComponent<AutoWeapon>();
            if (survivor != null)
            {
                PlayerHealth.Configure(survivor.maxHealth + (Meta != null ? Meta.MaxHealthBonus : 0f));
                PlayerController.moveSpeed = survivor.moveSpeed + (Meta != null ? Meta.MoveSpeedBonus : 0f);
            }
            WeaponData startingWeapon = FindWeaponData(survivor != null ? survivor.startingWeaponId : "cinderbolt");
            if (startingWeapon == null && Content.weapons != null && Content.weapons.Length > 0) startingWeapon = Content.weapons[0];
            if (startingWeapon != null) PlayerWeapon.Configure(startingWeapon);
            if (Meta != null) PlayerWeapon.IncreaseDamagePercent(Meta.StartDamageBonus);
            if (Meta != null) Experience.AddExperienceMultiplier(Meta.ExperienceBonus);
            Upgrades = player.AddComponent<RunUpgradeSystem>();
            Upgrades.Configure(PlayerController, PlayerHealth, PlayerWeapon, Experience, Content, Meta != null ? Meta.StartDamageBonus : 0f);
            if (survivor != null) Upgrades.ApplyStartingPassive(survivor.startingPassiveId);

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 51f; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.39f,.38f,.43f); camera.nearClipPlane = 0.1f; camera.farClipPlane = 150f;
            cameraObject.AddComponent<AudioListener>();
            CameraFollow = cameraObject.AddComponent<CameraFollow>(); CameraFollow.target = player.transform;
            cameraObject.transform.position = player.transform.position + CameraFollow.offset;

            EnemySpawner spawner = gameObject.AddComponent<EnemySpawner>(); spawner.player = player.transform;
            Ashfall = gameObject.AddComponent<AshfallController>();
            Ashfall.SurgeInterval = Content.ashfallSurgeInterval;
            Ashfall.SurgeDuration = Content.ashfallSurgeDuration;
            Ashfall.ExperienceRewardMultiplier = Content.ashfallSurgeExperienceMultiplier;
            Ashfall.Initialize(light);
            gameObject.AddComponent<Verge>().Build(ground,light,player.transform);
            UI = gameObject.AddComponent<GameUI>(); UI.Build(PlayerHealth, Experience);
            PlayerController.joystick = UI.Joystick;
        }

        WeaponData FindWeaponData(string id)
        {
            if (Content == null || Content.weapons == null) return null;
            foreach (WeaponData weapon in Content.weapons)
                if (weapon != null && weapon.id == id) return weapon;
            return null;
        }

        void CreateArenaLandmarks()
        {
            CreateBlock("Broken Obelisk", new Vector3(-11f, 1.3f, 7f), new Vector3(1.1f, 2.6f, 1.1f), new Color(0.31f, 0.29f, 0.27f), "broken_obelisk");
            CreateBlock("Ruined Wall A", new Vector3(13f, 0.8f, 9f), new Vector3(6f, 1.6f, 0.8f), new Color(0.28f, 0.27f, 0.26f), "ruined_wall");
            CreateBlock("Ruined Wall B", new Vector3(18f, 0.8f, 5f), new Vector3(0.8f, 1.6f, 6f), new Color(0.28f, 0.27f, 0.26f), "ruined_wall");
            CreateRock(new Vector3(-18f, 0f, -9f), new Vector3(2.5f, 1.3f, 1.7f));
            CreateRock(new Vector3(9f, 0f, -16f), new Vector3(2.2f, 1.4f, 2.6f));
            CreateRock(new Vector3(25f, 0f, -13f), new Vector3(1.8f, 1.2f, 1.5f));
            CreateRock(new Vector3(-28f, 0f, 15f), new Vector3(3.1f, 1.8f, 2.4f));
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 39f, 0.7f, Mathf.Sin(angle) * 39f);
                CreateBlock("Boundary marker", p, new Vector3(1f, 1.4f, 1f), new Color(0.22f, 0.2f, 0.19f), "boundary_marker");
            }
        }
        static void CreateBlock(string name, Vector3 position, Vector3 scale, Color color, string modelId)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube); item.name = name;
            item.transform.position = position; item.transform.localScale = scale;
            if (!VisualModelLoader.Apply(item, modelId)) item.GetComponent<Renderer>().material.color = color;
        }
        static void CreateRock(Vector3 position, Vector3 scale)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Sphere); item.name = "Ash-Covered Rock";
            item.transform.position = position + Vector3.up * (scale.y * 0.35f); item.transform.localScale = scale;
            if (!VisualModelLoader.Apply(item, "ash_rock")) item.GetComponent<Renderer>().material.color = new Color(0.3f, 0.28f, 0.27f);
        }

        public void RegisterKill(bool boss)
        {
            KillCount++;
            if (boss) EndRun(true);
        }
        public void EndRun(bool victory)
        {
            if (RunEnded) return;
            PlayerController?.GetComponent<EmberRig>()?.Finish(victory);
            RunEnded = true; isPaused = false; Time.timeScale = 0f;
            Audio?.Play(victory ? AshfallAudioCue.Victory : AshfallAudioCue.Defeat);
            UI?.HidePause();
            int reward = Meta != null ? Meta.CompleteRun(victory, KillCount, Experience != null ? Experience.Level : 1, Ashfall != null ? Ashfall.CompletedSurgesThisRun : 0) : 0;
            UI?.ShowResult(victory, KillCount, Experience != null ? Experience.Level : 1, reward, Meta != null ? Meta.AshShards : 0);
        }
        public void PauseRun()
        {
            if (!runStarted || RunEnded || isPaused || (UI != null && UI.BlocksPause)) return;
            isPaused = true; Time.timeScale = 0f; UI?.ShowPause();
        }

        public void ResumeRun()
        {
            if (RunEnded) return;
            isPaused = false; Time.timeScale = 1f; UI?.HidePause();
        }

        public void TogglePause()
        {
            if (isPaused) ResumeRun(); else PauseRun();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && runStarted && !RunEnded) PauseRun();
        }

        public void StartRun()
        {
            LoadActiveScene(true);
        }

        public void RestartRun() { LoadActiveScene(true); }
        public void ReturnToMenu() { LoadActiveScene(false); }

        void LoadActiveScene(bool startRun)
        {
            Time.timeScale = 1f;
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex < 0)
            {
                Debug.LogWarning("Save this scene and add it to the build scene list using the Ashfall Survivors scene command.");
                return;
            }
            launchRunAfterReload = startRun;
            SceneManager.LoadScene(active.buildIndex);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
