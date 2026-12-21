using UnityEngine;

namespace AshfallSurvivors
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class EnemyProjectile : MonoBehaviour
    {
        Rigidbody body;
        float damage;
        float remainingLife;
        void Awake() { body = GetComponent<Rigidbody>(); }

        public static void Spawn(Vector3 position, Vector3 direction, float hitDamage, float speed)
        {
            GameBootstrap game = GameBootstrap.Instance;
            if (game == null || game.Pools == null) return;
            GameObject shot = game.Pools.Rent("enemy_projectile", CreateProjectile);
            shot.transform.position = position;
            Sigil.Trail(shot,new Color(1,.045f,.34f));
            shot.transform.rotation = Quaternion.LookRotation(direction);
            shot.GetComponent<EnemyProjectile>().Launch(direction, hitDamage, speed);
        }

        public void Launch(Vector3 direction, float hitDamage, float speed)
        {
            if (body == null) body = GetComponent<Rigidbody>();
            damage = hitDamage; remainingLife = 5f; body.linearVelocity = direction.normalized * speed;
        }

        void Update()
        {
            remainingLife -= Time.deltaTime;
            if (remainingLife <= 0f) ReturnToPool();
        }

        void OnTriggerEnter(Collider other)
        {
            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player == null) return;
            player.TakeDamage(damage);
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
                GameBootstrap.Instance.Pools.Release(gameObject, "enemy_projectile");
            else Destroy(gameObject);
        }

        static GameObject CreateProjectile()
        {
            GameObject shot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shot.name = "Pooled enemy ash projectile";
            shot.transform.localScale = Vector3.one * 0.32f;
            shot.GetComponent<Renderer>().material.color = new Color(0.75f, 0.2f, 0.5f);
            shot.GetComponent<Collider>().isTrigger = true;
            Rigidbody rb = shot.AddComponent<Rigidbody>(); rb.useGravity = false; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            shot.AddComponent<EnemyProjectile>();
            return shot;
        }
    }
}
