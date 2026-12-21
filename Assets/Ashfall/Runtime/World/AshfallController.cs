using UnityEngine;

namespace AshfallSurvivors
{
    public sealed class AshfallController : MonoBehaviour
    {
        public float SurgeInterval = 52f;
        public float SurgeDuration = 16f;
        public float WarningDuration = 5f;
        public float ExperienceRewardMultiplier = 1.35f;
        public bool IsSurging => surging;
        public float CurrentExperienceMultiplier => surging ? ExperienceRewardMultiplier : 1f;
        public float EnemyMultiplier { get; private set; } = 1f;
        Light keyLight;
        Color normalLight;
        float nextSurge;
        float surgeEnds;
        bool warned;
        bool surging;
        public int CompletedSurgesThisRun { get; private set; }

        public void Initialize(Light sceneLight)
        {
            keyLight = sceneLight;
            if (keyLight != null) normalLight = keyLight.color;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.39f,.38f,.43f);
            RenderSettings.fogDensity = 0.003f;
            nextSurge = SurgeInterval; warned = surging = false; EnemyMultiplier = 1;
            CompletedSurgesThisRun = 0;
        }

        void Update()
        {
            if (GameBootstrap.Instance == null || GameBootstrap.Instance.RunEnded) return;
            float t = GameBootstrap.Instance.ElapsedSeconds;
            if (!surging && !warned && t >= nextSurge - WarningDuration)
            {
                warned = true;
                GameBootstrap.Instance.Audio?.Play(AshfallAudioCue.SurgeWarning);
                GameBootstrap.Instance.UI?.SetAshfall("ASHFALL SURGE INCOMING");
            }
            if (!surging && t >= nextSurge)
            {
                warned = false; surging = true; surgeEnds = t + SurgeDuration; EnemyMultiplier = 1.5f;
                GameBootstrap.Instance.Audio?.Play(AshfallAudioCue.SurgeStart);
                if (GameBootstrap.Instance.PlayerController != null) GameBootstrap.Instance.Vfx?.Surge(GameBootstrap.Instance.PlayerController.transform.position);
                GameBootstrap.Instance.UI?.SetAshfall("ASHFALL SURGE — DANGER / REWARD");
            }
            if (surging && t >= surgeEnds)
            {
                surging = false; EnemyMultiplier = 1f; nextSurge = t + SurgeInterval; CompletedSurgesThisRun++;
                GameBootstrap.Instance.UI?.SetAshfall("ASHFALL: SETTLING");
            }
            if(!surging && !warned && t > surgeEnds + 2f && surgeEnds > 0) {
                GameBootstrap.Instance.UI?.SetAshfall("ASHFALL: CALM"); surgeEnds = 0;
            }
            float density = surging ? 0.019f : (warned ? 0.015f : 0.011f);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, density, Time.deltaTime * 0.5f);
            if (keyLight != null) keyLight.color = Color.Lerp(keyLight.color, surging ? new Color(1f, 0.64f, 0.45f) : normalLight, Time.deltaTime * 0.35f);
        }
    }
}
