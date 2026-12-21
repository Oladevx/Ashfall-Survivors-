using UnityEngine;

namespace AshfallSurvivors
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Projectile : MonoBehaviour
    {
        public float speed = 17f;
        float damage;
        float remainingLife;
        Rigidbody body;

        void Awake() { body = GetComponent<Rigidbody>(); }
        public void Launch(Vector3 direction, float hitDamage, float travelSpeed, float lifetime = 3f)
        {
            if (body == null) body = GetComponent<Rigidbody>();
            damage = hitDamage;
            speed = travelSpeed;
            remainingLife = lifetime;
            body.linearVelocity = direction * speed;
        }

        void Update()
        {
            remainingLife -= Time.deltaTime;
            if (remainingLife <= 0f) ReturnToPool();
        }

        void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled) return;
            EnemyController enemy = other.GetComponentInParent<EnemyController>();
            if (enemy == null || enemy.IsDead) return;
            enemy.TakeDamage(damage);
            ReturnToPool();
        }

        void OnDisable()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (body != null) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        }

        void ReturnToPool()
        {
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.Pools != null)
                GameBootstrap.Instance.Pools.Release(gameObject, "projectile");
            else Destroy(gameObject);
        }
    }
}
