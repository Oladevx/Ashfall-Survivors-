using UnityEngine;

namespace AshfallSurvivors
{
    public sealed class PlayerExperience : MonoBehaviour
    {
        public int Level { get; private set; } = 1;
        public float CurrentXP { get; private set; }
        public float RequiredXP { get; private set; } = 8f;
        public float ExperienceMultiplier { get; private set; } = 1f;
        public System.Action<float, float, int> ProgressChanged;
        int pendingLevelChoices;

        public void Collect(float amount)
        {
            if (GameBootstrap.Instance.RunEnded) return;
            bool alreadyChoosing = pendingLevelChoices > 0;
            CurrentXP += amount * ExperienceMultiplier;
            while (CurrentXP >= RequiredXP)
            {
                CurrentXP -= RequiredXP;
                Level++;
                Sigil.Arc(transform.position,3.6f,Color.cyan,180,0,true);
                RequiredXP = Mathf.Ceil(RequiredXP * 1.24f + 3f);
                pendingLevelChoices++;
            }
            ProgressChanged?.Invoke(CurrentXP, RequiredXP, Level);
            if (alreadyChoosing) return;
            if (pendingLevelChoices > 0) GameBootstrap.Instance?.Audio?.Play(AshfallAudioCue.LevelUp);
            if (pendingLevelChoices > 0 && GameBootstrap.Instance != null && GameBootstrap.Instance.UI != null)
                GameBootstrap.Instance.UI.ShowUpgradeChoices();
        }

        public void AddExperienceMultiplier(float fraction) { ExperienceMultiplier += Mathf.Max(0f, fraction); }
        public void ResolveLevelChoice()
        {
            if (pendingLevelChoices > 0) pendingLevelChoices--;
            if (pendingLevelChoices > 0) GameBootstrap.Instance?.UI?.ShowUpgradeChoices();
            else if (!GameBootstrap.Instance.RunEnded && !GameBootstrap.Instance.IsPaused) Time.timeScale = 1f;
        }
    }
}
