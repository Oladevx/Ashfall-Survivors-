using UnityEngine;

namespace AshfallSurvivors
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 14.3f, -10.1f);
        public float followSharpness = 8f;
        Vector3 last, lead;
        void Start(){if(target)last=target.position;}
        float shakeTimer;
        float shakeStrength;

        public void Shake(float strength = 0.18f, float duration = 0.16f)
        {
            bool reduced = PlayerPrefs.GetInt("ashfall_reduce_camera_shake", 0) == 1;
            shakeStrength = Mathf.Max(shakeStrength, strength * (reduced ? 0.25f : 1f));
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt=Time.deltaTime;
            if(dt>0)lead=Vector3.Lerp(lead,Vector3.ClampMagnitude((target.position-last)*(.18f/dt),1.1f),1-Mathf.Exp(-4*dt));
            last=target.position; lead.y=0;
            Vector3 desired = target.position + offset + lead;
            desired.y = offset.y + 1f;
            if (shakeTimer > 0f)
            {
                float fade = Mathf.Clamp01(shakeTimer / 0.16f);
                float x = (Mathf.PerlinNoise(Time.time * 35f, 0.1f) - 0.5f) * 2f;
                float y = (Mathf.PerlinNoise(0.2f, Time.time * 38f) - 0.5f) * 2f;
                desired += transform.right * x * shakeStrength * fade + transform.up * y * shakeStrength * fade;
                shakeTimer -= Time.deltaTime;
                if (shakeTimer <= 0f) shakeStrength = 0f;
            }
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
        }
    }
}
