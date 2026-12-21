using UnityEngine;

namespace AshfallSurvivors
{
    public sealed class ExperienceOrb : MonoBehaviour
    {
        float value;
        float remainingLife;
        PlayerExperience player;

        public void Setup(float amount, PlayerExperience owner)
        {
            value = amount;
            remainingLife = 45f;
            player = owner;
        }

        public static void Spawn(Vector3 position, float amount)
        {
            GameBootstrap game = GameBootstrap.Instance;
            if (game == null || game.Pools == null) return;
            GameObject orb = game.Pools.Rent("experience", CreateOrb);
            orb.transform.position = position + Vector3.up * 0.25f;
            orb.transform.rotation = Quaternion.identity;
            orb.transform.localScale = Vector3.one * 0.34f;
            orb.GetComponent<ExperienceOrb>().Setup(amount, game.Experience);
        }

        void Update()
        {
            remainingLife -= Time.deltaTime;
            if (remainingLife <= 0f) { ReturnToPool(); return; }
            transform.Rotate(0f, 100f * Time.deltaTime, 0f, Space.World);
            if (player == null) return;
            float distance = Vector3.Distance(transform.position, player.transform.position);
            if (distance < 4f) transform.position = Vector3.MoveTowards(transform.position, player.transform.position + Vector3.up * 0.5f, (8f + (4f - distance) * 2f) * Time.deltaTime);
        }

        void OnTriggerEnter(Collider other)
        {
            PlayerExperience collector = other.GetComponentInParent<PlayerExperience>();
            if (collector == null) return;
            GameBootstrap.Instance?.Vfx?.Pickup(transform.position);
            GameBootstrap.Instance?.Audio?.Play(AshfallAudioCue.Pickup, Random.Range(0.94f, 1.1f));
            collector.Collect(value);
            ReturnToPool();
        }

        static GameObject CreateOrb()
        {
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Pooled prototype experience mote";
            orb.transform.localScale = Vector3.one * 0.34f;
            orb.GetComponent<MeshFilter>().sharedMesh=EmberRig.Read("prism");orb.GetComponent<Renderer>().sharedMaterial=EmberRig.Alloy;
            orb.GetComponent<Collider>().isTrigger = true;
            orb.AddComponent<ExperienceOrb>();
            return orb;
        }

        void ReturnToPool()
        {
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.Pools != null)
                GameBootstrap.Instance.Pools.Release(gameObject, "experience");
            else Destroy(gameObject);
        }
    }
}
