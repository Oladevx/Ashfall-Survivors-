using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AshfallSurvivors
{
    /// <summary>Prototype weapon runtime. Definitions select one of the six starter attack behaviors.</summary>
    public sealed class AutoWeapon : MonoBehaviour
    {
        public float damage = 18f;
        public float attackInterval = 0.8f;
        public float range = 14f;
        public WeaponData Definition { get; private set; }
        float projectileSpeed = 18f;
        int projectileCount = 1;
        float projectileDamageMultiplier = 1f;
        float directionalDotThreshold = 0.3f;
        float cooldown;
        readonly List<EnemyController> hit = new List<EnemyController>(4);
        readonly List<Transform> orbitVisuals = new List<Transform>();

        public void Configure(WeaponData data)
        {
            if (data == null) return;
            Definition = data;
            damage = data.damage; attackInterval = data.attackInterval; range = data.range; projectileSpeed = data.projectileSpeed;
            projectileCount = Mathf.Max(1, data.projectileCount);
            projectileDamageMultiplier = Mathf.Max(0f, data.projectileDamageMultiplier);
            directionalDotThreshold = data.directionalDotThreshold;
            if (isActiveAndEnabled && data.archetype == WeaponArchetype.Orbit) EnsureOrbitVisuals();
        }

        void Start()
        {
            if (Definition != null && Definition.archetype == WeaponArchetype.Orbit) EnsureOrbitVisuals();
        }

        void Update()
        {
            if (Definition != null && Definition.archetype == WeaponArchetype.Orbit) UpdateOrbitVisuals();
            if (Time.timeScale <= 0 || GameBootstrap.Instance == null || GameBootstrap.Instance.RunEnded) return;
            cooldown -= Time.deltaTime;
            if (cooldown > 0f) return;
            EnemyController target = FindTarget();
            if (target == null) return;
            Fire(target);
            GameBootstrap.Instance.Audio?.Play(AshfallAudioCue.Weapon, Random.Range(0.94f, 1.07f));
            cooldown = Mathf.Max(0.12f, attackInterval);
        }

        EnemyController FindTarget()
        {
            EnemyController best = null;
            float bestDistance = range * range;
            foreach (EnemyController enemy in EnemyController.ActiveEnemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                Vector3 offset = enemy.transform.position - transform.position; offset.y = 0;
                float sqr = offset.sqrMagnitude;
                if (sqr < bestDistance) { best = enemy; bestDistance = sqr; }
            }
            return best;
        }

        void Fire(EnemyController target)
        {
            WeaponArchetype type = Definition != null ? Definition.archetype : WeaponArchetype.Projectile;
            GetComponent<EmberRig>()?.Strike(.29f,type==WeaponArchetype.Directional?1:0);
            switch (type)
            {
                case WeaponArchetype.Directional: FireDirectional(target); break;
                case WeaponArchetype.Area: FireArea(target.transform.position); break;
                case WeaponArchetype.Orbit: FireOrbit(target); break;
                case WeaponArchetype.Chain: FireChain(target); break;
                case WeaponArchetype.GroundTargeted: StartCoroutine(FireGroundBlast(target.transform.position)); break;
                default: FireProjectile(target); break;
            }
        }

        void FireProjectile(EnemyController target)
        {
            Vector3 muzzle = transform.position + Vector3.up * .42f;
            Vector3 aim = target.transform.position - muzzle;
            Vector3 baseDirection = aim.sqrMagnitude > .0001f ? aim.normalized : transform.forward;
            ObjectPoolService pools = GameBootstrap.Instance.Pools;
            if (pools == null) return;
            for (int i = 0; i < projectileCount; i++)
            {
                float spread = (i - (projectileCount - 1) * 0.5f) * 8f;
                Vector3 direction = Quaternion.AngleAxis(spread, Vector3.up) * baseDirection;
                GameObject shot = pools.Rent("projectile", CreateProjectile);
                shot.name = Definition != null ? Definition.displayName : "Ashbolt";
                shot.transform.position = muzzle + direction * Mathf.Min(.5f, aim.magnitude * .4f);
                shot.transform.rotation = Quaternion.LookRotation(direction);
                shot.transform.localScale = Vector3.one * 0.28f;
                Sigil.Trail(shot,projectileCount>1?new Color(1,.18f,.05f):new Color(1,.62f,.08f));
                shot.GetComponent<Projectile>().Launch(direction, damage * projectileDamageMultiplier, projectileSpeed);
            }
        }

        void FireDirectional(EnemyController target)
        {
            Vector3 aim = target.transform.position - transform.position; aim.y = 0f;
            if (aim.sqrMagnitude < 0.01f) aim = transform.forward;
            aim.Normalize();
            Sigil.Arc(transform.position,range,Definition!=null&&Definition.isEvolution?Color.yellow:new Color(.64f,.91f,1),Mathf.Acos(Mathf.Clamp(directionalDotThreshold,-1,1))*Mathf.Rad2Deg,Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg);
            for (int i = EnemyController.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = EnemyController.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                Vector3 toEnemy = enemy.transform.position - transform.position; toEnemy.y = 0f;
                if (toEnemy.sqrMagnitude <= range * range && Vector3.Dot(aim, toEnemy.normalized) > directionalDotThreshold)
                    enemy.TakeDamage(damage);
            }
        }

        void FireArea(Vector3 center)
        {
            float radius = range;
            Sigil.Arc(center,range,new Color(1,.48f,.07f));GameBootstrap.Instance.Vfx?.Impact(center);
            for (int i = EnemyController.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = EnemyController.ActiveEnemies[i];
                if (enemy != null && !enemy.IsDead && (enemy.transform.position - center).sqrMagnitude <= radius * radius)
                    enemy.TakeDamage(damage);
            }
        }

        void FireOrbit(EnemyController target)
        {
            // The orbiting visual communicates the active weapon; contact damage is rate-limited by this weapon's cooldown.
            target.TakeDamage(damage);
        }

        void FireChain(EnemyController first)
        {
            hit.Clear(); hit.Add(first);
            Vector3 currentPosition = first.transform.position;
            Sigil.Bolt(transform.position,currentPosition);first.TakeDamage(damage);
            const float jumpRange = 4.5f;
            for (int chain = 1; chain < 4; chain++)
            {
                EnemyController next = null;
                float nearest = jumpRange * jumpRange;
                foreach (EnemyController candidate in EnemyController.ActiveEnemies)
                {
                    if (candidate == null || candidate.IsDead || hit.Contains(candidate)) continue;
                    float sqr = (candidate.transform.position - currentPosition).sqrMagnitude;
                    if (sqr < nearest) { nearest = sqr; next = candidate; }
                }
                if (next == null) break;
                Sigil.Bolt(currentPosition,next.transform.position);hit.Add(next); currentPosition = next.transform.position; next.TakeDamage(damage * (1f - chain * 0.12f));
            }
        }

        IEnumerator FireGroundBlast(Vector3 position)
        {
            GameObject warning = GameBootstrap.Instance.Pools.Rent("graveflare", CreateWarning);
            warning.name = "Graveflare";
            warning.transform.position = new Vector3(position.x, 0.06f, position.z);
            warning.transform.localScale = new Vector3(5.2f, 0.035f, 5.2f);

            yield return new WaitForSeconds(0.7f);
            const float radius = 2.6f;
            Sigil.Arc(position,radius,new Color(.94f,.6f,1));GameBootstrap.Instance.Vfx?.Surge(position);
            for (int i = EnemyController.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = EnemyController.ActiveEnemies[i];
                if (enemy != null && !enemy.IsDead && (enemy.transform.position - position).sqrMagnitude <= radius * radius)
                    enemy.TakeDamage(damage);
            }
            GameBootstrap.Instance.Pools.Release(warning,"graveflare");
        }

        static GameObject CreateWarning()
        {
            return Verge.Decal("omen",Vector3.zero,new Color(.75f,.51f,1,.9f),1f);
        }

        void EnsureOrbitVisuals()
        {
            if (orbitVisuals.Count > 0) return;
            for (int i = 0; i < 2; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                shard.name = "Orbit Shard";
                shard.transform.localScale = Vector3.one * 0.32f;
                shard.GetComponent<Collider>().enabled = false;
                shard.GetComponent<Renderer>().material.color = i == 0 ? new Color(1f, 0.5f, 0.15f) : new Color(0.9f, 0.85f, 0.62f);
                Sigil.Trail(shard,new Color(.36f,.93f,1));
                shard.GetComponent<MeshFilter>().sharedMesh=EmberRig.Read("prism");orbitVisuals.Add(shard.transform);
            }
        }

        void UpdateOrbitVisuals()
        {
            if (orbitVisuals.Count == 0) EnsureOrbitVisuals();
            for (int i = 0; i < orbitVisuals.Count; i++)
            {
                if (orbitVisuals[i] == null) continue;
                float angle = Time.time * 2.8f + i * Mathf.PI;
                orbitVisuals[i].position = transform.position + new Vector3(Mathf.Cos(angle) * 2.2f, 0.65f, Mathf.Sin(angle) * 2.2f);
            }
        }

        static GameObject CreateProjectile()
        {
            GameObject shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shot.name = "Pooled prototype ashbolt";
            shot.GetComponent<Renderer>().material.color = new Color(1f, 0.55f, 0.18f);
            shot.GetComponent<Collider>().isTrigger = true;
            Rigidbody rb = shot.AddComponent<Rigidbody>();
            rb.useGravity = false; rb.isKinematic = false; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            shot.AddComponent<Projectile>();
            return shot;
        }

        public void AddDamage(float amount) => damage += amount;
        public void IncreaseDamagePercent(float fraction) => damage *= 1f + Mathf.Max(0f, fraction);
        public void ImproveRate(float factor) => attackInterval = Mathf.Max(0.18f, attackInterval * factor);
    }
}
