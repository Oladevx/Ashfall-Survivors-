using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AshfallSurvivors
{
    /// <summary>Prototype front end: main menu, two-survivor selection and functional joystick settings.</summary>
    public sealed class FrontEndUI : MonoBehaviour
    {
        AshfallContentCatalog catalog;
        MetaProgression meta;
        Transform canvasRoot;
        GameObject mainPanel, characterPanel, settingsPanel, stagePanel, collectionPanel, tutorialPanel;
        Text selectedSummary, characterSelectLabel, sensitivityText, collectionText, tutorialBody, tutorialStepLabel, tutorialBackText, tutorialNextText;
        Text shakeSettingText, hapticsSettingText, musicVolumeText, sfxVolumeText;
        int tutorialPage;
        bool tutorialFromStage;
        ScrollRect collectionScroll;
        Button maraButton, bramButton;
        Image vista;
        float sensitivity;

        public void Build(AshfallContentCatalog content, MetaProgression progression)
        {
            catalog = content; meta = progression;
            BuildBackdrop();
            BuildCanvas();
            BuildMainPanel();
            BuildCharacterPanel();
            BuildStagePanel();
            BuildCollectionPanel();
            BuildTutorialPanel();
            BuildSettingsPanel();
            ShowMain();
        }

        void BuildBackdrop()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            var cameraObject=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
            cameraObject.tag="MainCamera";var cam=cameraObject.GetComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.cullingMask=0;
        }

        void BuildCanvas()
        {
            GameObject eventObject = new GameObject("EventSystem");
            eventObject.AddComponent<EventSystem>(); eventObject.AddComponent<StandaloneInputModule>();
            GameObject canvasObject = new GameObject("Front End Canvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            vista=Insignia.Plate(canvasObject.transform,"verge",Vector2.zero,Vector2.one,1);
            GameObject safeRoot = new GameObject("Safe Area Content", typeof(RectTransform));
            safeRoot.transform.SetParent(canvasObject.transform, false);
            safeRoot.AddComponent<SafeAreaLayout>();
            canvasRoot = safeRoot.transform;
        }

        void BuildMainPanel()
        {
            mainPanel = MakePanel("Main Menu", canvasRoot, Vector2.zero, Vector2.one, new Color(0.025f, 0.03f, 0.035f, 0.25f));
            Insignia.Plate(mainPanel.transform,"Ashfall",new Vector2(.041f,.65f),new Vector2(.389f,.83f),1).preserveAspect=true;
            MakeText("The world is buried. The hunt begins.", mainPanel.transform, new Vector2(0.09f, 0.568f), new Vector2(0.34f, 0.63f), 22, TextAnchor.MiddleCenter);
            MakeButton("PLAY", mainPanel.transform, new Vector2(0.09f, 0.49f), new Vector2(0.34f, 0.56f), ShowStages);
            MakeButton("CHOOSE SURVIVOR", mainPanel.transform, new Vector2(0.09f, 0.4f), new Vector2(0.34f, 0.47f), ShowCharacters);
            MakeButton("COLLECTION", mainPanel.transform, new Vector2(0.09f, 0.31f), new Vector2(0.34f, 0.38f), ShowCollection);
            MakeButton("HOW TO PLAY", mainPanel.transform, new Vector2(0.09f, 0.22f), new Vector2(0.34f, 0.29f), () => ShowTutorial(false));
            MakeButton("SETTINGS", mainPanel.transform, new Vector2(0.09f, 0.13f), new Vector2(0.34f, 0.2f), ShowSettings);
            selectedSummary = MakeText("", mainPanel.transform, new Vector2(0.61f, 0.11f), new Vector2(0.94f, 0.27f), 23, TextAnchor.MiddleRight);
        }

        void BuildCharacterPanel()
        {
            characterPanel = MakePanel("Survivor Selection", canvasRoot, new Vector2(0.06f, 0.07f), new Vector2(0.94f, 0.93f), new Color(0.035f, 0.04f, 0.045f, 0.94f));
            MakeText("CHOOSE YOUR SURVIVOR", characterPanel.transform, new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.97f), 34, TextAnchor.MiddleCenter, FontStyle.Bold);
            SurvivorData mara = GetSurvivor("mara", 0);
            SurvivorData bram = GetSurvivor("bram", 1);
            GameObject cardA = MakePanel("Mara Card", characterPanel.transform, new Vector2(0.05f, 0.23f), new Vector2(0.48f, 0.81f), new Color(0.08f, 0.1f, 0.12f, 0.76f));
            GameObject cardB = MakePanel("Bram Card", characterPanel.transform, new Vector2(0.52f, 0.23f), new Vector2(0.95f, 0.81f), new Color(0.11f, 0.085f, 0.07f, 0.76f));
            Insignia.Plate(cardA.transform,"verge",new Vector2(.025f,.23f),new Vector2(.975f,.965f),.45f);
            Insignia.Plate(cardB.transform,"korr",new Vector2(.025f,.23f),new Vector2(.975f,.965f),.45f);
            MakeSurvivorCard(cardA.transform, mara);
            MakeSurvivorCard(cardB.transform, bram);
            maraButton = cardA.GetComponentInChildren<Button>(); bramButton = cardB.GetComponentInChildren<Button>();
            characterSelectLabel = MakeText("", characterPanel.transform, new Vector2(0.24f, 0.08f), new Vector2(0.76f, 0.18f), 18, TextAnchor.MiddleCenter);
            MakeButton("BACK", characterPanel.transform, new Vector2(0.04f, 0.06f), new Vector2(0.2f, 0.18f), ShowMain);
            MakeButton("CHOOSE STAGE", characterPanel.transform, new Vector2(0.79f, 0.06f), new Vector2(0.96f, 0.18f), ShowStages);
        }

        void MakeSurvivorCard(Transform parent, SurvivorData survivor)
        {
            if (survivor == null) return;
            MakeText(survivor.displayName, parent, new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.95f), 29, TextAnchor.MiddleCenter, FontStyle.Bold);
            string details = survivor.description + "\n\nHealth  " + survivor.maxHealth + "\nMove speed  " + survivor.moveSpeed.ToString("0.0") +
                "\nStarting weapon  " + survivor.startingWeaponId + "\nStarting passive  " + survivor.startingPassiveId + "\nUnlock  " + survivor.unlockCondition;
            MakeText(details, parent, new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.74f), 19, TextAnchor.MiddleCenter);
            MakeButton("SELECT " + survivor.displayName.ToUpperInvariant(), parent, new Vector2(0.17f, 0.06f), new Vector2(0.83f, 0.22f), () => SelectSurvivor(survivor.id));
        }

        void BuildStagePanel()
        {
            stagePanel = MakePanel("Stage Selection", canvasRoot, new Vector2(0.13f, 0.12f), new Vector2(0.87f, 0.88f), new Color(0.035f, 0.04f, 0.045f, 0.94f));
            Insignia.Plate(stagePanel.transform,"ashen",new Vector2(.016f,.19f),new Vector2(.984f,.967f),.45f);
            MakeText("CHOOSE A STAGE", stagePanel.transform, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.96f), 34, TextAnchor.MiddleCenter, FontStyle.Bold);
            string title = catalog != null ? catalog.firstStageName : "The Ashen Verge";
            string description = catalog != null ? catalog.firstStageDescription : "Survive the ashfall and confront the Ash Warden.";
            float durationMinutes = (catalog != null ? catalog.stageBossTime : 300f) / 60f;
            MakeText(title + "\n\n" + description + "\n\nWARDEN ARRIVAL  ·  " + durationMinutes.ToString("0") + " MINUTES\nASHFALL SURGES  ·  ENABLED\nBOSS  ·  ASH WARDEN", stagePanel.transform,
                new Vector2(0.14f, 0.3f), new Vector2(0.86f, 0.74f), 24, TextAnchor.MiddleCenter);
            MakeText("Defeat the Ash Warden to survive the Verge.", stagePanel.transform, new Vector2(0.12f, 0.21f), new Vector2(0.88f, 0.3f), 17, TextAnchor.MiddleCenter);
            MakeButton("BACK", stagePanel.transform, new Vector2(0.05f, 0.05f), new Vector2(0.23f, 0.17f), ShowMain);
            MakeButton("ENTER STAGE", stagePanel.transform, new Vector2(0.68f, 0.05f), new Vector2(0.95f, 0.17f), StartStage);
        }

        void BuildCollectionPanel()
        {
            collectionPanel = MakePanel("Collection", canvasRoot, new Vector2(0.07f, 0.07f), new Vector2(0.93f, 0.93f), new Color(0.035f, 0.04f, 0.045f, 0.96f));
            MakeText("FIELD GUIDE", collectionPanel.transform, new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.97f), 34, TextAnchor.MiddleCenter, FontStyle.Bold);
            MakeButton("WEAPONS", collectionPanel.transform, new Vector2(0.035f, 0.75f), new Vector2(0.215f, 0.84f), () => ShowCollectionCategory("weapons"));
            MakeButton("PASSIVES", collectionPanel.transform, new Vector2(0.225f, 0.75f), new Vector2(0.405f, 0.84f), () => ShowCollectionCategory("passives"));
            MakeButton("ENEMIES", collectionPanel.transform, new Vector2(0.415f, 0.75f), new Vector2(0.595f, 0.84f), () => ShowCollectionCategory("enemies"));
            MakeButton("SURVIVORS", collectionPanel.transform, new Vector2(0.605f, 0.75f), new Vector2(0.785f, 0.84f), () => ShowCollectionCategory("survivors"));
            MakeButton("ACHIEVEMENTS", collectionPanel.transform, new Vector2(0.795f, 0.75f), new Vector2(0.965f, 0.84f), () => ShowCollectionCategory("achievements"));

            GameObject viewport = MakePanel("Guide Viewport", collectionPanel.transform, new Vector2(0.06f, 0.17f), new Vector2(0.94f, 0.72f), new Color(0.01f, 0.015f, 0.02f, 0.72f));
            viewport.AddComponent<RectMask2D>();
            collectionScroll = viewport.AddComponent<ScrollRect>(); collectionScroll.horizontal = false; collectionScroll.vertical = true;
            collectionScroll.viewport = viewport.GetComponent<RectTransform>(); collectionScroll.scrollSensitivity = 45f;
            GameObject content = new GameObject("Collection Text", typeof(RectTransform), typeof(Text), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f); contentRect.anchorMax = new Vector2(1f, 1f); contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero; contentRect.sizeDelta = Vector2.zero;
            collectionText = content.GetComponent<Text>(); collectionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            collectionText.fontSize = 21; collectionText.color = Color.white; collectionText.alignment = TextAnchor.UpperLeft;
            collectionText.horizontalOverflow = HorizontalWrapMode.Wrap; collectionText.verticalOverflow = VerticalWrapMode.Overflow;
            collectionText.lineSpacing = 1.15f; collectionText.supportRichText = false;
            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>(); fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            collectionScroll.content = contentRect;
            MakeButton("BACK", collectionPanel.transform, new Vector2(0.06f, 0.045f), new Vector2(0.24f, 0.145f), ShowMain);
            ShowCollectionCategory("weapons");
        }

        void ShowCollectionCategory(string category)
        {
            if (collectionText == null || catalog == null) return;
            var text = new System.Text.StringBuilder();
            if (category == "weapons")
            {
                foreach (WeaponData item in catalog.weapons ?? new WeaponData[0])
                {
                    if (item == null) continue;
                    text.AppendLine(item.displayName + (item.isEvolution ? "  ·  EVOLUTION" : ""));
                    text.AppendLine(item.description);
                    if (item.isEvolution) foreach (var recipe in catalog.upgrades)
                        if (recipe.evolvedWeaponId == item.id) text.AppendLine(recipe.description);
                    text.AppendLine("Damage " + item.damage + "  ·  Interval " + item.attackInterval.ToString("0.00") + "s  ·  Range " + item.range);
                    if (item.projectileCount > 1) text.AppendLine("Projectile fan: " + item.projectileCount + " shots");
                    text.AppendLine();
                }
            }
            else if (category == "passives")
            {
                foreach (PassiveData item in catalog.passives ?? new PassiveData[0])
                    if (item != null) text.AppendLine(item.displayName + "  ·  Max rank " + item.maxLevel + "\n" + item.description + "\nValue per rank: " + item.valuePerLevel + "\n");
            }
            else if (category == "enemies")
            {
                foreach (EnemyData item in catalog.enemies ?? new EnemyData[0])
                    if (item != null) text.AppendLine(item.displayName + "  ·  " + item.role + "\nHealth " + item.health + "  ·  Speed " + item.moveSpeed.ToString("0.0") + "  ·  Damage " + item.damage + "\nExperience reward " + item.experienceReward + "\n");
                text.AppendLine("Ash Warden  ·  Boss\nHealth " + catalog.bossHealth + "  ·  Arrival " + catalog.stageBossTime + "s\nEvade the ground slam and fan volley. Below half health, watch for a radial burst.");
            }
            else if (category == "survivors")
            {
                foreach (SurvivorData item in catalog.survivors ?? new SurvivorData[0])
                    if (item != null) text.AppendLine(item.displayName + "\n" + item.description + "\nHealth " + item.maxHealth + "  ·  Move " + item.moveSpeed.ToString("0.0") + "\nStarting weapon " + item.startingWeaponId + "  ·  Passive " + item.startingPassiveId + "\n");
            }
            else if (category == "achievements")
            {
                foreach (AchievementData item in catalog.achievements ?? new AchievementData[0])
                {
                    if (item == null) continue;
                    bool unlocked = meta != null && meta.IsAchievementUnlocked(item.id);
                    int progress = meta != null ? meta.AchievementProgress(item.condition) : 0;
                    text.AppendLine(item.displayName + "  ·  " + (unlocked ? "UNLOCKED" : "LOCKED"));
                    text.AppendLine(item.description);
                    text.AppendLine("Progress " + Mathf.Min(progress, item.threshold) + " / " + item.threshold + "  ·  Reward " + item.shardReward + " Ash Shards\n");
                }
            }
            collectionText.text = text.ToString();
            Canvas.ForceUpdateCanvases();
            if (collectionScroll != null) collectionScroll.verticalNormalizedPosition = 1f;
        }

        void BuildTutorialPanel()
        {
            tutorialPanel = MakePanel("How to Play", canvasRoot, new Vector2(0.17f, 0.12f), new Vector2(0.83f, 0.88f), new Color(0.03f, 0.035f, 0.04f, 0.96f));
            MakeText("SURVIVAL FIELD MANUAL", tutorialPanel.transform, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.96f), 32, TextAnchor.MiddleCenter, FontStyle.Bold);
            tutorialStepLabel = MakeText("", tutorialPanel.transform, new Vector2(0.12f, 0.68f), new Vector2(0.88f, 0.78f), 20, TextAnchor.MiddleCenter);
            tutorialBody = MakeText("", tutorialPanel.transform, new Vector2(0.12f, 0.28f), new Vector2(0.88f, 0.68f), 25, TextAnchor.MiddleCenter);
            GameObject backButton = MakeButton("", tutorialPanel.transform, new Vector2(0.05f, 0.06f), new Vector2(0.27f, 0.17f), TutorialBack);
            GameObject nextButton = MakeButton("", tutorialPanel.transform, new Vector2(0.68f, 0.06f), new Vector2(0.95f, 0.17f), TutorialNext);
            tutorialBackText = MakeText("", backButton.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 18, TextAnchor.MiddleCenter, FontStyle.Bold);
            tutorialNextText = MakeText("", nextButton.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 18, TextAnchor.MiddleCenter, FontStyle.Bold);
            tutorialBackText.raycastTarget = false; tutorialNextText.raycastTarget = false;
            tutorialPanel.SetActive(false);
        }

        void StartStage()
        {
            if (meta != null && !meta.TutorialCompleted && !meta.TutorialSkipped) ShowTutorial(true);
            else GameBootstrap.Instance?.StartRun();
        }

        void ShowTutorial(bool fromStage)
        {
            tutorialFromStage = fromStage; tutorialPage = 0;
            HideScreens(); tutorialPanel.SetActive(true); RefreshTutorial();
        }

        void TutorialBack()
        {
            if (tutorialPage > 0) { tutorialPage--; RefreshTutorial(); return; }
            if (tutorialFromStage)
            {
                meta?.MarkTutorialSkipped();
                GameBootstrap.Instance?.StartRun();
            }
            else ShowMain();
        }

        void TutorialNext()
        {
            const int pageCount = 5;
            if (tutorialPage < pageCount - 1) { tutorialPage++; RefreshTutorial(); return; }
            meta?.MarkTutorialCompleted();
            if (tutorialFromStage) GameBootstrap.Instance?.StartRun();
            else ShowMain();
        }

        void RefreshTutorial()
        {
            string[] titles = { "MOVE AND POSITION", "AUTOMATIC COMBAT", "COLLECT EXPERIENCE", "MAKE A BUILD", "READ THE ASHFALL" };
            string[] pages =
            {
                "Move with the stick or WASD. Tap Run to toggle sprint, or hold Shift. Jump (Space) clears ground strikes. Dodge (E) evades hits while the gold bar recharges afterward.",
                "Your equipped weapons attack automatically. Their targeting rules differ, so use movement and position to bring threats into range.",
                "Defeated enemies leave experience motes. Move close to collect them; nearby motes are pulled toward you.",
                "Level-ups pause the action. Choose one upgrade to strengthen a weapon, improve a stat, or add another weapon. Evolved weapons require their listed passive rank.",
                "Ashfall surges are warned in advance and change the battlefield. The Ash Warden arrives near the five-minute mark; move away from marked attacks and strike between patterns."
            };
            tutorialStepLabel.text = "FIELD MANUAL  ·  " + (tutorialPage + 1) + " / " + pages.Length + "  ·  " + titles[tutorialPage];
            tutorialBody.text = pages[tutorialPage];
            tutorialBackText.text = tutorialPage > 0 ? "PREVIOUS" : (tutorialFromStage ? "SKIP GUIDE" : "BACK TO MENU");
            tutorialNextText.text = tutorialPage == pages.Length - 1 ? (tutorialFromStage ? "BEGIN RUN" : "DONE") : "CONTINUE";
        }

        void BuildSettingsPanel()
        {
            settingsPanel = MakePanel("Settings", canvasRoot, new Vector2(0.18f, 0.15f), new Vector2(0.82f, 0.85f), new Color(0.035f, 0.04f, 0.045f, 0.96f));
            MakeText("SETTINGS", settingsPanel.transform, new Vector2(0.1f, 0.77f), new Vector2(0.9f, 0.95f), 34, TextAnchor.MiddleCenter, FontStyle.Bold);
            MakeText("Joystick sensitivity", settingsPanel.transform, new Vector2(0.1f, 0.72f), new Vector2(0.42f, 0.81f), 19, TextAnchor.MiddleLeft);
            sensitivityText = MakeText("", settingsPanel.transform, new Vector2(0.57f, 0.72f), new Vector2(0.69f, 0.81f), 20, TextAnchor.MiddleCenter);
            MakeButton("−", settingsPanel.transform, new Vector2(0.76f, 0.71f), new Vector2(0.84f, 0.82f), () => AdjustSensitivity(-0.1f));
            MakeButton("+", settingsPanel.transform, new Vector2(0.86f, 0.71f), new Vector2(0.94f, 0.82f), () => AdjustSensitivity(0.1f));
            MakeText("Music", settingsPanel.transform, new Vector2(0.1f, 0.61f), new Vector2(0.42f, 0.7f), 19, TextAnchor.MiddleLeft);
            musicVolumeText = MakeText("", settingsPanel.transform, new Vector2(0.57f, 0.61f), new Vector2(0.69f, 0.7f), 20, TextAnchor.MiddleCenter);
            MakeButton("−", settingsPanel.transform, new Vector2(0.76f, 0.6f), new Vector2(0.84f, 0.71f), () => AdjustAudioVolume(true, -0.1f));
            MakeButton("+", settingsPanel.transform, new Vector2(0.86f, 0.6f), new Vector2(0.94f, 0.71f), () => AdjustAudioVolume(true, 0.1f));
            MakeText("Sound effects", settingsPanel.transform, new Vector2(0.1f, 0.5f), new Vector2(0.42f, 0.59f), 19, TextAnchor.MiddleLeft);
            sfxVolumeText = MakeText("", settingsPanel.transform, new Vector2(0.57f, 0.5f), new Vector2(0.69f, 0.59f), 20, TextAnchor.MiddleCenter);
            MakeButton("−", settingsPanel.transform, new Vector2(0.76f, 0.49f), new Vector2(0.84f, 0.6f), () => AdjustAudioVolume(false, -0.1f));
            MakeButton("+", settingsPanel.transform, new Vector2(0.86f, 0.49f), new Vector2(0.94f, 0.6f), () => AdjustAudioVolume(false, 0.1f));
            MakeText("Reduced camera shake", settingsPanel.transform, new Vector2(0.1f, 0.39f), new Vector2(0.48f, 0.48f), 18, TextAnchor.MiddleLeft);
            shakeSettingText = MakeText("", settingsPanel.transform, new Vector2(0.61f, 0.39f), new Vector2(0.77f, 0.48f), 17, TextAnchor.MiddleCenter);
            MakeButton("TOGGLE", settingsPanel.transform, new Vector2(0.81f, 0.39f), new Vector2(0.95f, 0.48f), ToggleReducedShake);
            MakeText("Haptic feedback", settingsPanel.transform, new Vector2(0.1f, 0.28f), new Vector2(0.48f, 0.37f), 18, TextAnchor.MiddleLeft);
            hapticsSettingText = MakeText("", settingsPanel.transform, new Vector2(0.61f, 0.28f), new Vector2(0.77f, 0.37f), 17, TextAnchor.MiddleCenter);
            MakeButton("TOGGLE", settingsPanel.transform, new Vector2(0.81f, 0.28f), new Vector2(0.95f, 0.37f), ToggleHaptics);
            MakeButton("BACK",settingsPanel.transform,new Vector2(.08f,.07f),new Vector2(.36f,.19f),ShowMain);
            Text mode=null;
            var toggle=MakeButton(Verge.Eco?"QUALITY: ECONOMY":"QUALITY: HIGH",settingsPanel.transform,new Vector2(.46f,.07f),new Vector2(.94f,.19f),()=>{
                PlayerPrefs.SetInt("ashfall_eco",Verge.Eco?0:1);PlayerPrefs.Save();Verge.Quality();mode.text=Verge.Eco?"QUALITY: ECONOMY":"QUALITY: HIGH";
            });mode=toggle.GetComponentInChildren<Text>();
        }

        void Start()
        {
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("ashfall_joystick_sensitivity", 1f), 0.5f, 1.5f);
            RefreshCharacterState(); RefreshSensitivity(); RefreshAccessibilitySettings(); RefreshAudioSettings();
        }

        void SelectSurvivor(string id)
        {
            if (meta != null && meta.SelectSurvivor(id, catalog))
            {
                RefreshCharacterState();
                characterSelectLabel.text = "Selected: " + meta.GetSelectedSurvivor(catalog).displayName;
            }
        }

        void RefreshCharacterState()
        {
            SurvivorData selected = meta != null ? meta.GetSelectedSurvivor(catalog) : GetSurvivor("mara", 0);
            if (selected == null) return;
            if(vista)vista.sprite=Insignia.Art(selected.id=="bram"?"korr":"verge");
            if (characterSelectLabel != null) characterSelectLabel.text = "Selected: " + selected.displayName;
            if (selectedSummary != null) selectedSummary.text = "CURRENT SURVIVOR  ·  " + selected.displayName + "\n" + selected.description;
            if (maraButton != null) maraButton.interactable = selected.id != "mara";
            if (bramButton != null) bramButton.interactable = selected.id != "bram";
        }

        void AdjustSensitivity(float amount)
        {
            sensitivity = Mathf.Clamp(Mathf.Round((sensitivity + amount) * 10f) / 10f, 0.5f, 1.5f);
            PlayerPrefs.SetFloat("ashfall_joystick_sensitivity", sensitivity); PlayerPrefs.Save();
            RefreshSensitivity();
        }
        void RefreshSensitivity() { if (sensitivityText != null) sensitivityText.text = sensitivity.ToString("0.0") + "×"; }
        void AdjustAudioVolume(bool music, float delta)
        {
            AudioDirector audio = GameBootstrap.Instance != null ? GameBootstrap.Instance.Audio : null;
            if (audio == null) return;
            if (music) audio.SetMusicVolume(audio.MusicVolume + delta); else audio.SetSfxVolume(audio.SfxVolume + delta);
            RefreshAudioSettings();
        }
        void RefreshAudioSettings()
        {
            AudioDirector audio = GameBootstrap.Instance != null ? GameBootstrap.Instance.Audio : null;
            if (musicVolumeText != null) musicVolumeText.text = audio != null ? Mathf.RoundToInt(audio.MusicVolume * 100f) + "%" : "—";
            if (sfxVolumeText != null) sfxVolumeText.text = audio != null ? Mathf.RoundToInt(audio.SfxVolume * 100f) + "%" : "—";
        }
        void ToggleReducedShake() { PlayerPrefs.SetInt("ashfall_reduce_camera_shake", PlayerPrefs.GetInt("ashfall_reduce_camera_shake", 0) == 1 ? 0 : 1); PlayerPrefs.Save(); RefreshAccessibilitySettings(); }
        void ToggleHaptics() { PlayerPrefs.SetInt("ashfall_haptics", PlayerPrefs.GetInt("ashfall_haptics", 0) == 1 ? 0 : 1); PlayerPrefs.Save(); RefreshAccessibilitySettings(); }
        void RefreshAccessibilitySettings()
        {
            if (shakeSettingText != null) shakeSettingText.text = PlayerPrefs.GetInt("ashfall_reduce_camera_shake", 0) == 1 ? "ON" : "OFF";
            if (hapticsSettingText != null) hapticsSettingText.text = PlayerPrefs.GetInt("ashfall_haptics", 0) == 1 ? "ON" : "OFF";
        }

        SurvivorData GetSurvivor(string id, int fallback)
        {
            if (catalog != null && catalog.survivors != null)
            {
                foreach (SurvivorData survivor in catalog.survivors) if (survivor != null && survivor.id == id) return survivor;
                if (fallback < catalog.survivors.Length) return catalog.survivors[fallback];
            }
            return null;
        }

        void HideScreens()
        {
            mainPanel.SetActive(false); characterPanel.SetActive(false); settingsPanel.SetActive(false);
            stagePanel.SetActive(false); collectionPanel.SetActive(false);
        }
        void ShowMain() { HideScreens(); mainPanel.SetActive(true); RefreshCharacterState(); }
        void ShowCharacters() { HideScreens(); characterPanel.SetActive(true); RefreshCharacterState(); }
        void ShowStages() { HideScreens(); stagePanel.SetActive(true); }
        void ShowCollection() { HideScreens(); collectionPanel.SetActive(true); ShowCollectionCategory("weapons"); }
        void ShowSettings() { HideScreens(); settingsPanel.SetActive(true); RefreshSensitivity(); RefreshAccessibilitySettings(); RefreshAudioSettings(); }

        static GameObject MakePanel(string name, Transform parent, Vector2 min, Vector2 max, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            obj.GetComponent<Image>().color = color; Insignia.Style(obj.GetComponent<Image>(),name);return obj;
        }

        static Text MakeText(string value, Transform parent, Vector2 min, Vector2 max, int size, TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            Text text = obj.GetComponent<Text>(); text.text = value; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = size;
            text.fontStyle = style; text.alignment = anchor; text.color = Color.white; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            Insignia.Type(text,size>=26 && !value.Contains("\n") && value!="");
            return text;
        }

        static GameObject MakeButton(string label, Transform parent, Vector2 min, Vector2 max, Action action)
        {
            GameObject obj = MakePanel("Button", parent, min, max, new Color(0.19f, 0.23f, 0.26f, 0.96f));
            if(label=="PLAY" || label=="ENTER STAGE" || label=="RUN AGAIN" || label=="RESUME" || label.StartsWith("SELECT "))Insignia.Frame(obj.GetComponent<Image>(),"seal");
            Button button = obj.AddComponent<Button>(); button.targetGraphic = obj.GetComponent<Image>();
            button.onClick.AddListener(() => { GameBootstrap.Instance?.Audio?.Play(AshfallAudioCue.Ui); action?.Invoke(); });
            Text text = MakeText(label, obj.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.raycastTarget = false;
            return obj;
        }
    }
}
