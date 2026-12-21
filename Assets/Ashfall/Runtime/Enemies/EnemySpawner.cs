using UnityEngine;

namespace AshfallSurvivors
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        public Transform player;
        public float spawnInterval = 1.25f;
        public int maxAlive = 65;
        float timer;
        float elapsed;

        void Update()
        {
            if (Time.timeScale <= 0 || GameBootstrap.Instance == null || GameBootstrap.Instance.RunEnded) return;
            elapsed += Time.deltaTime;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Mathf.Max(0.32f, spawnInterval - elapsed * 0.0014f);
            if (EnemyController.ActiveEnemies.Count >= maxAlive) return;
            SpawnEnemy(false);
        }

        public void SpawnBoss()
        {
            if (player == null) return;
            SpawnEnemy(true);
        }

        void SpawnEnemy(bool boss)
        {
            if (player == null || GameBootstrap.Instance == null || GameBootstrap.Instance.Pools == null) return;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float radius = boss ? 17f : Random.Range(15f, 21f);
            Vector3 origin = player.position; origin.y = 0;
            Vector3 pos = Vector3.zero;
            for (int i = 0; i < 16; ++i, angle += 2.399963f)
            {
                pos = origin + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                if (Mathf.Abs(pos.x) > 44 || Mathf.Abs(pos.z) > 44) continue;
                if (!Physics.CheckSphere(pos + Vector3.up * 1.1f, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) break;
            }
            if (Mathf.Abs(pos.x) > 44 || Mathf.Abs(pos.z) > 44) pos = origin - origin.normalized * radius;

            EnemyData data = boss ? null : ChooseEnemy();
            GameObject enemy = GameBootstrap.Instance.Pools.Rent("enemy", CreateEnemy);
            enemy.name = boss ? "Ash Warden" : (data != null ? data.displayName : "Ashling");
            enemy.transform.rotation = Quaternion.LookRotation(origin - pos);
            float size = data != null ? Mathf.Max(data.prototypeScale.x, data.prototypeScale.z) : 1f;
            enemy.transform.localScale = boss ? new Vector3(1.5f, 1.4f, 1.5f) : new Vector3(size, data != null ? data.prototypeScale.y : 1f, size);

            enemy.transform.position = pos + Vector3.up * enemy.transform.localScale.y;
            Color tint = boss ? new Color(0.42f, 0.13f, 0.12f) : (data != null ? data.prototypeTint : new Color(0.48f, 0.25f, 0.2f));
            float elapsedMinutes = GameBootstrap.Instance.ElapsedSeconds / 60f;
            float hp = boss ? GameBootstrap.Instance.BossMaxHealth : (data != null ? data.health : 30f) + elapsedMinutes * 4f;
            float speed = boss ? 2.5f : (data != null ? data.moveSpeed : 2f);
            float damage = boss ? 18f : (data != null ? data.damage : 8f) + elapsedMinutes * 0.6f;
            float xp = data != null ? data.experienceReward : 2f;
            enemy.GetComponent<EnemyController>().Setup(player, hp, speed, damage, xp, tint, boss, data != null ? data.role : EnemyRole.Elite);
            if (boss)
            {
                GameBootstrap.Instance.UI?.SetBossVisible(true);
                GameBootstrap.Instance.Vfx?.Boss(enemy.transform.position + Vector3.up * 0.5f);
            }
        }

        EnemyData ChooseEnemy()
        {
            AshfallContentCatalog catalog = GameBootstrap.Instance.Content;
            if (catalog == null || catalog.enemies == null || catalog.enemies.Length == 0) return null;
            float minutes = GameBootstrap.Instance.ElapsedSeconds / 60f;
            float roll = Random.value;
            bool surge = GameBootstrap.Instance.Ashfall != null && GameBootstrap.Instance.Ashfall.IsSurging;
            if (surge && minutes > 2.2f && roll < 0.18f) return FindRole(catalog, EnemyRole.Special);
            if (surge && minutes > 1.7f && roll > 0.84f) return FindRole(catalog, EnemyRole.Elite);
            // Unlock roles gradually so the first minute teaches one readable threat at a time.
            if (minutes > 1.4f && roll < 0.10f) return FindRole(catalog, EnemyRole.Heavy);
            if (minutes > 0.8f && roll < 0.38f) return FindRole(catalog, EnemyRole.Fast);
            if (minutes > 2f && roll < 0.50f) return FindRole(catalog, EnemyRole.Ranged);
            if (minutes > 2.5f && roll < 0.59f) return FindRole(catalog, EnemyRole.Special);
            if (minutes > 1.7f && roll > 0.94f) return FindRole(catalog, EnemyRole.Elite);
            return FindRole(catalog, EnemyRole.Swarm) ?? catalog.enemies[0];
        }

        static EnemyData FindRole(AshfallContentCatalog catalog, EnemyRole role)
        {
            foreach (EnemyData data in catalog.enemies)
                if (data != null && data.role == role) return data;
            return catalog.enemies.Length > 0 ? catalog.enemies[0] : null;
        }

        static GameObject CreateEnemy()
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Pooled prototype enemy";
            enemy.GetComponent<Collider>().isTrigger = true;
            enemy.AddComponent<EnemyController>();
            enemy.AddComponent<EnemyVisualRig>();
            return enemy;
        }
    }
}
