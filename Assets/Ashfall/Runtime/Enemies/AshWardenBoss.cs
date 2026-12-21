using System.Collections;
using UnityEngine;

namespace AshfallSurvivors
{
    /// <summary>First boss pattern pass: telegraphed ground slam and projectile patterns across two health phases.</summary>
    public sealed class AshWardenBoss : MonoBehaviour
    {
        EnemyController host;
        Transform target;
        float nextAttack = 2.4f;
        int patternIndex;
        bool attacking, ignited;
        GameObject telegraph;
        public bool Casting => attacking;

        public void Initialize(Transform player, EnemyController controller)
        {
            ignited=false; target = player; host = controller; nextAttack = 2.2f; patternIndex = 0; attacking = false;
            if (telegraph && GameBootstrap.Instance && GameBootstrap.Instance.Pools)
                GameBootstrap.Instance.Pools.Release(telegraph,"warden_warning");
            telegraph = null;
        }

        void Update()
        {
            if (Time.timeScale <= 0 || !enabled || host == null || host.IsDead || target == null || GameBootstrap.Instance == null || GameBootstrap.Instance.RunEnded) return;
            if(!ignited && host.HealthFraction<=.5f){
                ignited=true; GetComponent<EmberRig>()?.Enrage();
                Sigil.Arc(transform.position,5,Color.red);GameBootstrap.Instance.Vfx?.Boss(transform.position);
            }
            nextAttack -= Time.deltaTime;
            if (nextAttack > 0f || attacking) return;
            bool phaseTwo = host.HealthFraction <= 0.5f;
            int pattern = patternIndex++ % (phaseTwo ? 3 : 2);
            attacking = true;
            if (pattern == 0) StartCoroutine(GroundSlam(phaseTwo));
            else if (pattern == 1) StartCoroutine(FanVolley());
            else StartCoroutine(RadialBurst(true));
            nextAttack = phaseTwo ? 2.7f : 4.5f;
        }

        IEnumerator GroundSlam(bool empowered)
        {
            Vector3 impact = new Vector3(target.position.x, 0.06f, target.position.z);
            float radius = empowered ? 3.4f : 2.8f;
            telegraph = CreateTelegraph(impact, radius, new Color(1f, 0.22f, 0.08f, 0.75f));
            GetComponent<EmberRig>()?.Strike(empowered?.72f:.9f);
            yield return new WaitForSeconds(empowered ? 0.72f : 0.9f);
            Sigil.Arc(impact,radius,new Color(1,.32f,.03f));
            GameBootstrap.Instance.Vfx?.Boss(impact);GameBootstrap.Instance.CameraFollow?.Shake(.22f,.18f);
            PlayerHealth playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
            if (playerHealth != null)
            {
                Vector3 delta = target.position - impact; delta.y = 0f;
                if (target.position.y < 1.55f && delta.sqrMagnitude <= radius * radius) playerHealth.TakeDamage(empowered ? 32f : 24f);
            }
            ClearTelegraph();
            attacking = false;
        }

        IEnumerator FanVolley()
        {
            telegraph = CreateTelegraph(new Vector3(transform.position.x, 0.05f, transform.position.z), 4.2f, new Color(0.9f, 0.18f, 0.12f, 0.68f));
            GetComponent<EmberRig>()?.Strike(.55f,1);
            Vector3 center = (target.position - transform.position); center.y = 0f;
            if (center.sqrMagnitude < 0.01f) center = transform.forward;
            center.Normalize();
            Sigil.Arc(transform.position,4.2f,new Color(1,.22f,.09f),33f,Mathf.Atan2(center.x,center.z)*Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.55f);
            for (int i = -2; i <= 2; i++)
            {
                Vector3 direction = Quaternion.AngleAxis(i * 14f, Vector3.up) * center;
                EnemyProjectile.Spawn(transform.position - Vector3.up * .35f + direction, direction, 13f, 8.5f);
            }
            ClearTelegraph();
            attacking = false;
        }

        IEnumerator RadialBurst(bool empowered)
        {
            telegraph = CreateTelegraph(new Vector3(transform.position.x, 0.05f, transform.position.z), 5f, new Color(1f, 0.45f, 0.08f, 0.7f));
            GetComponent<EmberRig>()?.Strike(.7f,2);
            yield return new WaitForSeconds(0.7f);
            int count = empowered ? 16 : 12;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;
                EnemyProjectile.Spawn(transform.position - Vector3.up * .35f, direction, empowered ? 14f : 10f, empowered ? 7.4f : 6.4f);
            }
            ClearTelegraph();
            attacking = false;
        }

        GameObject CreateTelegraph(Vector3 position, float radius, Color tint)
        {
            GameObject marker = GameBootstrap.Instance.Pools.Rent("warden_warning", CreateMarker);
            marker.transform.position = position;
            marker.transform.localScale = new Vector3(radius * 2f, 0.035f, radius * 2f);
            Verge.Paint(marker,"omen",tint);
            return marker;
        }

        static GameObject CreateMarker() => Verge.Decal("omen",Vector3.zero,Color.white,1f);
        void ClearTelegraph()
        {
            if (telegraph && GameBootstrap.Instance && GameBootstrap.Instance.Pools)
                GameBootstrap.Instance.Pools.Release(telegraph,"warden_warning");
            telegraph = null;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            ClearTelegraph();
            attacking = false;
        }
    }
}
