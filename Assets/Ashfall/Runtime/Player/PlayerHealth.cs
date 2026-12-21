using UnityEngine;

namespace AshfallSurvivors
{
    public sealed class PlayerHealth : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float CurrentHealth { get; private set; }
        public System.Action<float, float> HealthChanged;
        public System.Action<float> DamageTaken;
        float invulnerabilityTimer;
        float flashRemaining;
        Renderer bodyRenderer;
        Color baseColor;
        MaterialPropertyBlock colorBlock;
        bool isTinted;
        static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
        static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            CurrentHealth = maxHealth;
            bodyRenderer = GetComponentInChildren<Renderer>();
            colorBlock = new MaterialPropertyBlock();
            if (bodyRenderer != null && bodyRenderer.sharedMaterial != null) baseColor = bodyRenderer.sharedMaterial.color;
        }

        public void Configure(float value)
        {
            maxHealth = Mathf.Max(1f, value); CurrentHealth = maxHealth;
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        void Update()
        {
            if (invulnerabilityTimer > 0f) invulnerabilityTimer -= Time.deltaTime;
            if (flashRemaining > 0f)
            {
                flashRemaining -= Time.deltaTime;
                SetBodyColor(Color.Lerp(baseColor, new Color(1f, 0.15f, 0.12f), Mathf.Clamp01(flashRemaining / 0.18f)));
                isTinted = true;
            }
            else if (isTinted)
            {
                SetBodyColor(baseColor);
                isTinted = false;
            }
        }

        void SetBodyColor(Color color)
        {
            if (bodyRenderer == null) return;
            bodyRenderer.GetPropertyBlock(colorBlock);
            colorBlock.SetColor(ColorPropertyId, color); colorBlock.SetColor(BaseColorPropertyId, color);
            bodyRenderer.SetPropertyBlock(colorBlock);
        }

        public void TakeDamage(float amount)
        {
            if (CurrentHealth <= 0f || invulnerabilityTimer > 0f || GameBootstrap.Instance.RunEnded || GameBootstrap.Instance.PlayerController.Dodging) return;
            float applied = Mathf.Max(0f, amount);
            CurrentHealth = Mathf.Max(0f, CurrentHealth - applied);
            invulnerabilityTimer = 0.45f; flashRemaining = 0.18f;
            GameBootstrap.Instance?.Audio?.Play(AshfallAudioCue.PlayerHit);
            GameBootstrap.Instance?.Vfx?.Impact(transform.position + Vector3.up * 0.7f);
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.CameraFollow != null)
                GameBootstrap.Instance.CameraFollow.Shake();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (PlayerPrefs.GetInt("ashfall_haptics", 0) == 1) Handheld.Vibrate();
#endif
            GetComponent<EmberRig>()?.Hit();
            DamageTaken?.Invoke(applied);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            if (CurrentHealth <= 0f) GameBootstrap.Instance?.EndRun(false);
        }

        public void Heal(float amount)
        {
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void IncreaseMaxHealth(float amount)
        {
            maxHealth += amount;
            Heal(amount);
        }
    }
}
