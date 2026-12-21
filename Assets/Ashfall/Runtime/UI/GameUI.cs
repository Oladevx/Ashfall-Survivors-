using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AshfallSurvivors
{
    public sealed class GameUI : MonoBehaviour
    {
        Canvas canvas;
        VirtualJoystick joystick;
        Button dodgeButton, jumpButton, runButton;
        Text runLabel; Image recovery;
        readonly Text[] impacts=new Text[14];
        readonly float[] ticks=new float[14];
        readonly Image[] equipment=new Image[6];
        int cursor, draftVersion, lastSecond = -1;
        public void DamageLabel(Vector3 position,float amount){
            if(!canvas || !Camera.main)return;
            Vector3 screen=Camera.main.WorldToViewportPoint(position+Vector3.up*.78f);
            if(screen.z<=0 || screen.x<.03f || screen.x>.97f || screen.y<.05f || screen.y>.84f)return;
            int i=cursor++%(Verge.Eco?7:14);
            if(!impacts[i]){
                impacts[i]=MakeText("0",canvas.transform,Vector2.zero,Vector2.zero,26,TextAnchor.MiddleCenter);
                impacts[i].transform.SetAsFirstSibling();impacts[i].rectTransform.sizeDelta=new Vector2(114,50);
            }
            Text label=impacts[i];label.gameObject.SetActive(true);ticks[i]=.49f;
            label.text=Mathf.CeilToInt(amount).ToString();label.color=amount>=30?new Color(1,.61f,.21f):new Color(1,.91f,.74f);
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(screen.x,screen.y);label.rectTransform.anchoredPosition=Vector2.zero;
        }
        void Equipment(){
            int i=0;
            foreach(var weapon in GameBootstrap.Instance.PlayerController.GetComponents<AutoWeapon>()){
                if(weapon.Definition==null || i>=equipment.Length)continue;
                var key="crest_"+weapon.Definition.id;
                if(!equipment[i]){
                    var rect=equipment[i]=Insignia.Plate(uiRoot,key,new Vector2(.03f,.88f),new Vector2(.03f,.88f),1);
                    rect.rectTransform.sizeDelta=new Vector2(50,50);rect.rectTransform.anchoredPosition=new Vector2(i*57+25,-8);
                }else equipment[i].sprite=Insignia.Art(key);
                i++;
            }
        }
        Transform uiRoot;
        Text healthText, levelText, timerText, ashText, messageText;
        Image healthFill, xpFill, bossFill, damageOverlay;
        float damageFlashAlpha;
        GameObject upgradePanel, resultPanel, bossGroup, pausePanel;
        Button vitalityPurchase, damagePurchase, speedPurchase, collectorPurchase, resourcePurchase;
        Text vitalityPurchaseText, damagePurchaseText, speedPurchaseText, collectorPurchaseText, resourcePurchaseText, resultStatusText;
        bool resultShown;
        bool lastRunVictory;
        int lastRunKills, lastRunLevel, lastRunReward;

        public VirtualJoystick Joystick => joystick;

        public void Build(PlayerHealth health, PlayerExperience xp)
        {
            GameObject eventObject = new GameObject("EventSystem");
            eventObject.AddComponent<EventSystem>();
            eventObject.AddComponent<StandaloneInputModule>();

            GameObject canvasObject = new GameObject("Gameplay Canvas");
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObject.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            canvasObject.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            GameObject safeRoot = new GameObject("Safe Area Content", typeof(RectTransform));
            safeRoot.transform.SetParent(canvas.transform, false);
            safeRoot.AddComponent<SafeAreaLayout>();
            uiRoot = safeRoot.transform;

            healthText = MakeText("Health: 100 / 100", uiRoot, new Vector2(0.03f, 0.94f), new Vector2(0.28f, 0.99f), 27, TextAnchor.MiddleLeft);
            healthFill = MakeBar("Health Fill", uiRoot, new Vector2(0.03f, 0.91f), new Vector2(0.27f, 0.925f), new Color(0.8f, 0.15f, 0.12f));
            levelText = MakeText("LV 1", uiRoot, new Vector2(0.43f, 0.94f), new Vector2(0.57f, 0.99f), 28, TextAnchor.MiddleCenter);
            timerText = MakeText("00:00", uiRoot, new Vector2(0.84f, 0.94f), new Vector2(0.98f, 0.99f), 28, TextAnchor.MiddleRight);
            MakeButton("PAUSE", uiRoot, new Vector2(0.9f, 0.86f), new Vector2(0.98f, 0.92f), () => GameBootstrap.Instance?.PauseRun());
            xpFill = MakeBar("XP Fill", uiRoot, new Vector2(0.315f, 0.927f), new Vector2(0.685f, 0.938f), new Color(0.22f, 0.72f, 0.94f));
            ashText = MakeText("ASHFALL: CALM", uiRoot, new Vector2(0.38f, 0.88f), new Vector2(0.62f, 0.93f), 22, TextAnchor.MiddleCenter);

            bossGroup = MakePanel("Boss Health", uiRoot, new Vector2(0.3f, 0.79f), new Vector2(0.7f, 0.85f), new Color(0.04f, 0.035f, 0.04f, 0.8f));
            bossFill = MakeBar("Boss Fill", bossGroup.transform, new Vector2(0.025f, 0.25f), new Vector2(0.975f, 0.56f), new Color(0.7f, 0.12f, 0.14f));
            MakeText("ASH WARDEN", bossGroup.transform, new Vector2(0f, 0.68f), new Vector2(1f, 1f), 16, TextAnchor.MiddleCenter);
            bossGroup.SetActive(false);

            CreateJoystick(uiRoot); Equipment();
            var motor = GameBootstrap.Instance.PlayerController;
            runButton = MakeButton("RUN", uiRoot, new Vector2(.69f,.052f), new Vector2(.774f,.155f), motor.ToggleRun).GetComponent<Button>();
            runLabel = runButton.GetComponentInChildren<Text>();
            jumpButton = MakeButton("JUMP", uiRoot, new Vector2(.79f,.052f), new Vector2(.876f,.155f), motor.Jump).GetComponent<Button>();
            dodgeButton = MakeButton("DODGE", uiRoot, new Vector2(.889f,.11f), new Vector2(.99f,.24f), motor.Dodge).GetComponent<Button>();
            BindPress(jumpButton, motor.Jump);
            BindPress(dodgeButton, motor.Dodge);
            recovery = MakeBar("Dodge",dodgeButton.transform,new Vector2(.1f,.12f),new Vector2(.9f,.18f),new Color(1,.62f,.2f));
            upgradePanel = MakePanel("Choose an Upgrade", uiRoot, new Vector2(0.2f, 0.22f), new Vector2(0.8f, 0.78f), new Color(0.055f, 0.065f, 0.075f, 0.97f));
            MakeText("Level Ascended", upgradePanel.transform, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.98f), 30, TextAnchor.MiddleCenter);
            upgradePanel.SetActive(false);

            resultPanel = MakePanel("Run Result", uiRoot, new Vector2(0.2f, 0.22f), new Vector2(0.8f, 0.78f), new Color(0.035f, 0.04f, 0.05f, 0.97f));
            Insignia.Plate(resultPanel.transform,"warden",new Vector2(.02f,.57f),new Vector2(.98f,.96f),.32f);
            messageText = MakeText("", resultPanel.transform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.97f), 28, TextAnchor.MiddleCenter);
            resultStatusText = MakeText("", resultPanel.transform, new Vector2(0.06f, 0.47f), new Vector2(0.94f, 0.57f), 17, TextAnchor.MiddleCenter);
            GameObject vitalityButton = MakeButton("", resultPanel.transform, new Vector2(0.02f, 0.2f), new Vector2(0.205f, 0.45f), () => PurchaseMeta("vitality"));
            GameObject damageButton = MakeButton("", resultPanel.transform, new Vector2(0.215f, 0.2f), new Vector2(0.4f, 0.45f), () => PurchaseMeta("tempered"));
            GameObject speedButton = MakeButton("", resultPanel.transform, new Vector2(0.41f, 0.2f), new Vector2(0.595f, 0.45f), () => PurchaseMeta("fleetfoot"));
            GameObject collectorButton = MakeButton("", resultPanel.transform, new Vector2(0.605f, 0.2f), new Vector2(0.79f, 0.45f), () => PurchaseMeta("collector"));
            GameObject resourceButton = MakeButton("", resultPanel.transform, new Vector2(0.8f, 0.2f), new Vector2(0.985f, 0.45f), () => PurchaseMeta("resource_gain"));
            vitalityPurchase = vitalityButton.GetComponent<Button>(); vitalityPurchaseText = MakeText("", vitalityButton.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 14, TextAnchor.MiddleCenter);
            damagePurchase = damageButton.GetComponent<Button>(); damagePurchaseText = MakeText("", damageButton.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 14, TextAnchor.MiddleCenter);
            speedPurchase = speedButton.GetComponent<Button>(); speedPurchaseText = MakeText("", speedButton.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 14, TextAnchor.MiddleCenter);
            collectorPurchase = collectorButton.GetComponent<Button>(); collectorPurchaseText = MakeText("", collectorButton.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 14, TextAnchor.MiddleCenter);
            resourcePurchase = resourceButton.GetComponent<Button>(); resourcePurchaseText = MakeText("", resourceButton.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), 14, TextAnchor.MiddleCenter);
            MakeButton("RUN AGAIN", resultPanel.transform, new Vector2(0.05f, 0.035f), new Vector2(0.47f, 0.17f), () => GameBootstrap.Instance?.RestartRun());
            MakeButton("MAIN MENU", resultPanel.transform, new Vector2(0.53f, 0.035f), new Vector2(0.95f, 0.17f), () => GameBootstrap.Instance?.ReturnToMenu());
            resultPanel.SetActive(false);

            pausePanel = MakePanel("Pause Menu", uiRoot, new Vector2(0.32f, 0.22f), new Vector2(0.68f, 0.78f), new Color(0.025f, 0.03f, 0.04f, 0.97f));
            MakeText("PAUSED", pausePanel.transform, new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.94f), 38, TextAnchor.MiddleCenter);
            MakeButton("RESUME", pausePanel.transform, new Vector2(0.18f, 0.5f), new Vector2(0.82f, 0.66f), () => GameBootstrap.Instance?.ResumeRun());
            MakeButton("RESTART RUN", pausePanel.transform, new Vector2(0.18f, 0.31f), new Vector2(0.82f, 0.46f), () => GameBootstrap.Instance?.RestartRun());
            MakeButton("RETURN TO CAMP", pausePanel.transform, new Vector2(0.18f, 0.12f), new Vector2(0.82f, 0.27f), () => GameBootstrap.Instance?.ReturnToMenu());
            pausePanel.SetActive(false);
            GameObject flash = MakePanel("Damage Feedback Flash", uiRoot, Vector2.zero, Vector2.one, new Color(0.75f, 0.04f, 0.02f, 0f));
            damageOverlay = flash.GetComponent<Image>(); damageOverlay.raycastTarget = false;

            health.HealthChanged += UpdateHealth;
            health.DamageTaken += ShowDamageFlash;
            xp.ProgressChanged += UpdateXP;
            UpdateHealth(health.CurrentHealth, health.maxHealth);
            UpdateXP(0, 8, 1);
        }

        void Update()
        {
            var motor = GameBootstrap.Instance.PlayerController;
            bool active = Time.timeScale > 0 && !resultShown;
            jumpButton.interactable = active && motor.Grounded && !motor.Dodging;
            dodgeButton.interactable = active && motor.Grounded && motor.DodgeCooldown <= 0;
            runButton.interactable = active;
            runLabel.text = motor.AutoRun ? "WALK" : "RUN";
            recovery.fillAmount = 1f - motor.DodgeCooldown / 1.6f;
            joystick.gameObject.SetActive(active);
            for(int i=0;i<impacts.Length;i++){
                if(ticks[i]<=0)continue;ticks[i]-=Time.deltaTime;var text=impacts[i];
                if(ticks[i]<=0){text.gameObject.SetActive(false);continue;}
                text.rectTransform.anchoredPosition=Vector2.up*(.49f-ticks[i])*117;
                var tint=text.color;tint.a=Mathf.Clamp01(ticks[i]*6);text.color=tint;
            }
            if (Input.GetKeyDown(KeyCode.Escape) && GameBootstrap.Instance != null)
                GameBootstrap.Instance.TogglePause();
            if (damageOverlay != null && damageFlashAlpha > 0f)
            {
                damageFlashAlpha = Mathf.MoveTowards(damageFlashAlpha, 0f, Time.unscaledDeltaTime * 0.9f);
                Color color = damageOverlay.color; color.a = damageFlashAlpha; damageOverlay.color = color;
            }
        }

        static void BindPress(Button button,Action action)
        {
            // Trigger on touch down; waiting for release adds a frame or more of avoidable latency.
            button.onClick.RemoveAllListeners();
            button.navigation=new Navigation { mode=Navigation.Mode.None };
            var trigger=button.gameObject.AddComponent<EventTrigger>();
            var press=new EventTrigger.Entry {eventID=EventTriggerType.PointerDown};
            press.callback.AddListener(data=>{
                if(!button.IsInteractable())return;
                action();GameBootstrap.Instance.Audio?.Play(AshfallAudioCue.Ui,.78f);
            });
            trigger.triggers.Add(press);
        }

        void ShowDamageFlash(float amount)
        {
            damageFlashAlpha = Mathf.Clamp(0.18f + amount * 0.004f, 0.18f, 0.32f);
            if (damageOverlay != null) { Color color = damageOverlay.color; color.a = damageFlashAlpha; damageOverlay.color = color; }
        }

        public bool BlocksPause => resultShown || (upgradePanel != null && upgradePanel.activeSelf);
        public void ShowPause() { if (pausePanel != null) pausePanel.SetActive(true); }
        public void HidePause() { if (pausePanel != null) pausePanel.SetActive(false); }

        void CreateJoystick(Transform parent)
        {
            GameObject baseObj = MakePanel("Movement Joystick", parent, new Vector2(0.045f, 0.045f), new Vector2(0.19f, 0.28f), new Color(0.12f, 0.15f, 0.17f, 0.42f));
            RectTransform rect = baseObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.045f, 0.045f); rect.anchorMax = new Vector2(0.19f, 0.28f); rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            Image baseImage = baseObj.GetComponent<Image>(); baseImage.raycastTarget = true;
            GameObject knobObj = MakePanel("Joystick Knob", baseObj.transform, new Vector2(0.24f, 0.24f), new Vector2(0.76f, 0.76f), new Color(0.76f, 0.79f, 0.8f, 0.55f));
            RectTransform knobRect = knobObj.GetComponent<RectTransform>();
            knobRect.anchorMin = new Vector2(0.5f, 0.5f); knobRect.anchorMax = new Vector2(0.5f, 0.5f); knobRect.sizeDelta = new Vector2(112, 112); knobRect.anchoredPosition = Vector2.zero;
            joystick = baseObj.AddComponent<VirtualJoystick>(); joystick.Knob = knobRect; joystick.Radius = 75f;
        }

        public void ShowUpgradeChoices()
        {
            if (resultShown) return;
            int version = ++draftVersion;
            Time.timeScale = 0f;
            upgradePanel.SetActive(true);
            foreach (Transform child in upgradePanel.transform)
                if (child.name.StartsWith("Upgrade Card")) Destroy(child.gameObject);

            RunUpgradeSystem system = GameBootstrap.Instance != null ? GameBootstrap.Instance.Upgrades : null;
            System.Collections.Generic.List<UpgradeData> offers = system != null ? system.Draft(3) : new System.Collections.Generic.List<UpgradeData>();
            if (offers.Count == 0)
            {
                upgradePanel.SetActive(false);
                GameBootstrap.Instance?.Experience?.ResolveLevelChoice();
                return;
            }
            float cardWidth = 0.27f;
            float gap = offers.Count == 1 ? 0f : (0.90f - cardWidth * offers.Count) / (offers.Count - 1);
            float start = 0.05f;
            for (int i = 0; i < offers.Count; i++)
            {
                UpgradeData option = offers[i];
                int nextLevel = system.LevelOf(option.id) + 1;
                string rankLabel = option.kind == UpgradeKind.AcquireWeapon ? "NEW WEAPON" : (option.kind == UpgradeKind.EvolveWeapon ? "WEAPON EVOLUTION" : ("Rank " + nextLevel + " / " + option.maxLevel));
                float left = start + i * (cardWidth + gap);
                GameObject card = MakeButton("", upgradePanel.transform, new Vector2(left, 0.16f), new Vector2(left + cardWidth, 0.75f), () =>
                {
                    if (resultShown || !upgradePanel.activeSelf || version != draftVersion) return;
                    ++draftVersion;
                    foreach (Transform old in upgradePanel.transform) if (old.name.StartsWith("Upgrade Card")) old.gameObject.SetActive(false);
                    system.Apply(option); Equipment();
                    upgradePanel.SetActive(false);
                    GameBootstrap.Instance?.Experience?.ResolveLevelChoice();
                });
                card.name = "Upgrade Card " + i;
                string key=option.kind==UpgradeKind.EvolveWeapon?option.evolvedWeaponId:(option.kind==UpgradeKind.AcquireWeapon?option.weaponId:option.id);
                Insignia.Plate(card.transform,"crest_"+key,new Vector2(.36f,.71f),new Vector2(.64f,.94f),1).preserveAspect=true;
                MakeText(option.displayName,card.transform,new Vector2(.04f,.52f),new Vector2(.96f,.7f),28,TextAnchor.MiddleCenter);
                MakeText(rankLabel+"\n\n"+option.description,card.transform,new Vector2(.07f,.06f),new Vector2(.93f,.51f),21,TextAnchor.MiddleCenter);
            }
        }

        public void SetRunTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            if (lastSecond == total) return;
            lastSecond = total;
            timerText.text = string.Format("{0:00}:{1:00}", total / 60, total % 60);
        }
        public void SetAshfall(string label) { if (ashText != null) ashText.text = label; }
        public void SetBossVisible(bool value) { if (bossGroup != null) bossGroup.SetActive(value); }
        public void SetBossHealth(float fraction) { if (bossFill != null) bossFill.fillAmount = Mathf.Clamp01(fraction); }
        public void ShowResult(bool victory, int kills, int level, int reward, int wallet)
        {
            resultShown = true; lastRunVictory = victory; lastRunKills = kills; lastRunLevel = level; lastRunReward = reward;
            upgradePanel.SetActive(false); StartCoroutine(RevealResult(victory));
            RefreshResultPanel(wallet);
            resultStatusText.text = "Permanent upgrades are saved locally and apply next run.";
        }

        System.Collections.IEnumerator RevealResult(bool victory){
            yield return new WaitForSecondsRealtime(victory?1.48f:.67f);
            resultPanel.SetActive(true);
        }
        void RefreshResultPanel(int walletOverride = -1)
        {
            MetaProgression meta = GameBootstrap.Instance != null ? GameBootstrap.Instance.Meta : null;
            int wallet = walletOverride >= 0 ? walletOverride : (meta != null ? meta.AshShards : 0);
            messageText.text = (lastRunVictory ? "STAGE SURVIVED" : "CONSUMED BY THE ASH") +
                "\nEnemies defeated: " + lastRunKills + "     Level: " + lastRunLevel +
                "\nAsh Shards earned: +" + lastRunReward + "     Wallet: " + wallet +
                (meta != null ? "\nRuns: " + meta.TotalRuns + "     Bosses defeated: " + meta.BossesDefeated + meta.LastRunAchievementsSummary : "");
            SetPurchaseButton(vitalityPurchase, vitalityPurchaseText, meta, "vitality", "Vitality +5 HP");
            SetPurchaseButton(damagePurchase, damagePurchaseText, meta, "tempered", "Tempered +4% damage");
            SetPurchaseButton(speedPurchase, speedPurchaseText, meta, "fleetfoot", "Fleetfoot +0.15 speed");
            SetPurchaseButton(collectorPurchase, collectorPurchaseText, meta, "collector", "Collector +5% XP");
            string resourceEffect = "Resource +" + (meta != null ? (meta.ResourceGainPerRank * 100f).ToString("0") : "10") + "% shards";
            SetPurchaseButton(resourcePurchase, resourcePurchaseText, meta, "resource_gain", resourceEffect);
        }

        void PurchaseMeta(string id)
        {
            MetaProgression meta = GameBootstrap.Instance != null ? GameBootstrap.Instance.Meta : null;
            if (meta != null && meta.TryPurchase(id))
            {
                resultStatusText.text = "Upgrade purchased. It takes effect on the next run.";
                RefreshResultPanel(meta.AshShards);
            }
            else resultStatusText.text = "Not enough Ash Shards, or this upgrade is at its rank cap.";
        }

        static void SetPurchaseButton(Button button, Text label, MetaProgression meta, string id, string effect)
        {
            if (button == null || label == null) return;
            if (meta == null) { label.text = effect; button.interactable = false; return; }
            int rank = meta.Rank(id);
            if (rank >= 10)
            {
                label.text = effect + "\nMAX RANK";
                button.interactable = false;
            }
            else
            {
                int cost = meta.Cost(id);
                label.text = effect + "\nRank " + rank + " → " + (rank + 1) + " · " + cost + " shards";
                button.interactable = meta.AshShards >= cost;
            }
        }
        void UpdateHealth(float current, float max) { healthText.text = $"Health: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}"; healthFill.fillAmount = max > 0 ? current / max : 0; }
        void UpdateXP(float current, float required, int level) { levelText.text = "LV " + level; xpFill.fillAmount = required > 0 ? current / required : 0; }

        static Image MakeBar(string name, Transform parent, Vector2 min, Vector2 max, Color fillColor)
        {
            GameObject bg = MakePanel(name + " Background", parent, min, max, new Color(0.015f, 0.02f, 0.025f, 0.78f));
            GameObject fill = new GameObject(name); fill.transform.SetParent(bg.transform, false);
            RectTransform rect = fill.AddComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            Image image = fill.AddComponent<Image>(); image.sprite=Insignia.Art("bar");image.color = fillColor; image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; image.fillAmount = 1f;
            return image;
        }
        static GameObject MakePanel(string name, Transform parent, Vector2 min, Vector2 max, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            obj.GetComponent<Image>().color = color; Insignia.Style(obj.GetComponent<Image>(),name);return obj;
        }
        static Text MakeText(string value, Transform parent, Vector2 min, Vector2 max, int size, TextAnchor anchor)
        {
            GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            Text text = obj.GetComponent<Text>(); text.text = value; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = size; text.alignment = anchor; text.color = Color.white; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            Insignia.Type(text,size>=26 && !value.Contains("\n") && value!="");
            return text;
        }
        static GameObject MakeButton(string label, Transform parent, Vector2 min, Vector2 max, Action action)
        {
            GameObject obj = MakePanel("Button", parent, min, max, new Color(0.18f, 0.22f, 0.25f, 1f));
            if(label=="PLAY" || label=="ENTER STAGE" || label=="RUN AGAIN" || label=="RESUME" || label.StartsWith("SELECT "))Insignia.Frame(obj.GetComponent<Image>(),"seal");
            Button button = obj.AddComponent<Button>(); button.targetGraphic = obj.GetComponent<Image>(); button.onClick.AddListener(() => { GameBootstrap.Instance?.Audio?.Play(AshfallAudioCue.Ui); action?.Invoke(); });
            if (!string.IsNullOrEmpty(label)) MakeText(label, obj.transform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), 24, TextAnchor.MiddleCenter);
            return obj;
        }
    }
}
