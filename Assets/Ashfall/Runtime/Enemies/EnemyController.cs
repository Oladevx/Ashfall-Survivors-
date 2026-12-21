using System.Collections.Generic;
using UnityEngine;

namespace AshfallSurvivors
{
    public sealed class EnemyController : MonoBehaviour
    {
        public static readonly List<EnemyController> ActiveEnemies = new List<EnemyController>();
        public bool IsDead { get; private set; }
        public bool IsBoss { get; private set; }
        float health, damage, moveSpeed, attackRange, attackCooldown, xpReward;
        EnemyRole role;
        Transform target;
        Renderer bodyRenderer;
        Color baseColor;
        bool telegraphing;
        Vector3 cachedSeparation;
        float nextSeparation;
        MaterialPropertyBlock bodyColorBlock;
        static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
        static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");

        void OnEnable() { IsDead = false; if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this); }
        void OnDisable()
        {
            ActiveEnemies.Remove(this);
            CancelInvoke();
            AshWardenBoss boss = GetComponent<AshWardenBoss>();
            if (boss != null) boss.enabled = false;
        }

        public void Setup(Transform player, float hp, float speed, float hitDamage, float reward, Color tint, bool boss = false, EnemyRole enemyRole = EnemyRole.Swarm)
        {
            CancelInvoke();
            IsDead = false;
            cachedSeparation = Vector3.zero; nextSeparation = Time.time + Random.value * .08f;
            target = player; health = hp; moveSpeed = speed; damage = hitDamage; xpReward = reward; IsBoss = boss; role = enemyRole;
            attackRange = boss ? 3.1f : ((role == EnemyRole.Ranged || role == EnemyRole.Special) ? 8f : (role == EnemyRole.Elite ? 2.2f : 1.35f));
            attackCooldown = Random.Range(0.6f, 1.4f);
            telegraphing = false;
            bodyRenderer = GetComponentInChildren<Renderer>();
            if (bodyRenderer != null) { SetBodyColor(tint); baseColor = tint; }
            EnemyVisualRig visualRig = GetComponent<EnemyVisualRig>();
            if (visualRig != null) visualRig.Configure(role, tint, boss);
            AshWardenBoss bossBrain = GetComponent<AshWardenBoss>();
            if (boss)
            {
                if (bossBrain == null) bossBrain = gameObject.AddComponent<AshWardenBoss>();
                bossBrain.enabled = true;
                bossBrain.Initialize(player, this);
            }
            else if (bossBrain != null) bossBrain.enabled = false;
        }

        void Update()
        {
            if (Time.timeScale <= 0 || IsDead || target == null || (GameBootstrap.Instance != null && GameBootstrap.Instance.RunEnded)) return;
            if (IsBoss && GetComponent<AshWardenBoss>().Casting) return;
            Vector3 toPlayer = target.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance > attackRange)
            {
                if (telegraphing) { telegraphing = false; attackCooldown = .55f; ResetTint(); }
                Vector3 direction = GetSteeringDirection(toPlayer);
                float pressure = IsBoss ? 1f : GameBootstrap.Instance.Ashfall.EnemyMultiplier;
                Vector3 next = transform.position + direction * moveSpeed * pressure * Time.deltaTime;
                next.x = Mathf.Clamp(next.x,-46,46); next.z = Mathf.Clamp(next.z,-46,46);
                transform.position = next;
                if (direction.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(direction);
            }
            else
            {
                if (distance > .01f) transform.rotation = Quaternion.LookRotation(toPlayer);
                if (IsBoss) return;
                attackCooldown -= Time.deltaTime;
                if (attackCooldown <= 0.45f && !telegraphing)
                {
                    telegraphing = true;
                    if(!IsBoss) GetComponent<EmberRig>()?.Strike(.45f,role==EnemyRole.Ranged?1:0);
                    if (bodyRenderer != null) SetBodyColor(Color.Lerp(baseColor, new Color(1f, 0.08f, 0.02f), 0.78f));
                }
                if (attackCooldown <= 0f)
                {
                    if (role == EnemyRole.Ranged) FireRangedAttack();
                    else if (role == EnemyRole.Special) FireSpecialAttack();
                    else if (role == EnemyRole.Elite) FireEliteBurst();
                    else
                    {
                        PlayerHealth playerHealth = target.GetComponent<PlayerHealth>();
                        if (playerHealth != null) playerHealth.TakeDamage(damage);
                    }
                    attackCooldown = IsBoss ? 2.5f : (role == EnemyRole.Ranged ? 2.2f : (role == EnemyRole.Special ? 5.5f : (role == EnemyRole.Elite ? 3.8f : 1.2f)));
                    telegraphing = false;
                    ResetTint();
                }
            }
        }

        Vector3 GetSteeringDirection(Vector3 towardPlayer)
        {
            Vector3 desired = towardPlayer.normalized;
            Vector3 separation = cachedSeparation;
            float separationRadius = IsBoss ? 0f : 1.45f;
            if (separationRadius > 0f && Time.time >= nextSeparation)
            {
                separation = Vector3.zero;
                nextSeparation = Time.time + (Verge.Eco ? .12f : .066f);
                float radiusSqr = separationRadius * separationRadius;
                foreach (EnemyController other in ActiveEnemies)
                {
                    if (other == null || other == this || other.IsDead) continue;
                    Vector3 away = transform.position - other.transform.position; away.y = 0f;
                    float sqr = away.sqrMagnitude;
                    if (sqr > 0.001f && sqr < radiusSqr)
                        separation += away.normalized * (1f - Mathf.Sqrt(sqr) / separationRadius);
                }
            }
            cachedSeparation = separation;
            if (separation.sqrMagnitude > 0.001f) desired = (desired + separation * 0.85f).normalized;

            Vector3 castOrigin = transform.position + desired * 0.55f - Vector3.up * (transform.position.y - .65f);
            if (Physics.SphereCast(castOrigin, 0.32f, desired, out RaycastHit obstacle, 1.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && obstacle.collider.GetComponentInParent<PlayerHealth>() == null)
            {
                Vector3 tangent = Vector3.Cross(Vector3.up, obstacle.normal);
                if (Vector3.Dot(tangent, towardPlayer) < 0f) tangent = -tangent;
                desired = (desired * 0.25f + tangent.normalized * 0.75f).normalized;
            }
            return desired;
        }

        void FireRangedAttack()
        {
            if (target == null) return;
            Vector3 direction = (target.position + Vector3.up * 0.45f - (transform.position + Vector3.up * 0.6f)).normalized;
            EnemyProjectile.Spawn(transform.position + Vector3.up * 0.6f + direction * 0.9f, direction, damage, 10f);
        }

        void FireSpecialAttack()
        {
            if (target == null) return;
            AshHazard.Spawn(new Vector3(target.position.x, 0.06f, target.position.z), 2.8f, 0.9f, damage * 1.4f);
        }

        void FireEliteBurst()
        {
            const int projectileCount = 8;
            for (int i = 0; i < projectileCount; i++)
            {
                float angle = i * Mathf.PI * 2f / projectileCount;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)).normalized;
                EnemyProjectile.Spawn(transform.position - Vector3.up * .45f, direction, damage * 0.65f, 7f);
            }
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || GameBootstrap.Instance.RunEnded) return;
            health -= amount;
            GameBootstrap.Instance?.UI?.DamageLabel(transform.position,amount);
            GetComponent<EmberRig>()?.Hit();
            GameBootstrap.Instance?.Vfx?.Impact(transform.position + Vector3.up * 0.65f);
            GameBootstrap.Instance?.Audio?.Play(AshfallAudioCue.Impact, Random.Range(0.92f, 1.1f));
            if (bodyRenderer != null) { SetBodyColor(Color.white); CancelInvoke(nameof(ResetTint)); Invoke(nameof(ResetTint), 0.08f); }
            if (health <= 0f) Die();
        }

        void ResetTint()
        {
            if (bodyRenderer == null) return;
            SetBodyColor(telegraphing ? Color.Lerp(baseColor, new Color(1f, 0.08f, 0.02f), 0.78f) : baseColor);
        }

        void SetBodyColor(Color color)
        {
            if (bodyColorBlock == null) bodyColorBlock = new MaterialPropertyBlock();
            bodyRenderer.GetPropertyBlock(bodyColorBlock);
            bodyColorBlock.SetColor(ColorPropertyId, color);
            bodyColorBlock.SetColor(BaseColorPropertyId, color);
            bodyRenderer.SetPropertyBlock(bodyColorBlock);
        }

        void Die()
        {
            IsDead = true;
            GetComponent<EmberRig>()?.Fall();
            if (IsBoss) GameBootstrap.Instance?.Vfx?.Boss(transform.position + Vector3.up * 0.8f);
            else GameBootstrap.Instance?.Vfx?.EnemyDeath(transform.position + Vector3.up * 0.5f);
            GameBootstrap.Instance?.Audio?.Play(AshfallAudioCue.EnemyDown, IsBoss ? 0.65f : Random.Range(0.9f, 1.1f));
            if (!IsBoss)
            {
                float surgeBonus = GameBootstrap.Instance != null && GameBootstrap.Instance.Ashfall != null ? GameBootstrap.Instance.Ashfall.CurrentExperienceMultiplier : 1f;
                ExperienceOrb.Spawn(transform.position, xpReward * surgeBonus);
            }
            bool wasBoss = IsBoss;
            if (GameBootstrap.Instance != null) GameBootstrap.Instance.RegisterKill(wasBoss);
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.Pools != null)
                GameBootstrap.Instance.Pools.Release(gameObject, "enemy");
            else Destroy(gameObject);
        }

        public float HealthFraction => IsBoss ? Mathf.Clamp01(health / Mathf.Max(1f, GameBootstrap.Instance.BossMaxHealth)) : 1f;
    }
}
