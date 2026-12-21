using System.Collections;
using UnityEngine;

namespace AshfallSurvivors
{
    /// <summary>Short-lived, readable prototype ground hazard used by special enemies.</summary>
    public sealed class AshHazard : MonoBehaviour
    {
        float radius, warningTime, damage;
        Coroutine routine;

        public static void Spawn(Vector3 position, float hazardRadius, float telegraphSeconds, float hitDamage)
        {
            GameBootstrap game = GameBootstrap.Instance;
            if (game == null || game.Pools == null) return;
            GameObject hazard = game.Pools.Rent("ash_hazard", CreateHazard);
            hazard.transform.position = position;
            hazard.transform.rotation = Quaternion.identity;
            hazard.transform.localScale = new Vector3(hazardRadius * 2f, 0.035f, hazardRadius * 2f);
            hazard.GetComponent<AshHazard>().Begin(hazardRadius, telegraphSeconds, hitDamage);
        }

        void Begin(float hazardRadius, float telegraphSeconds, float hitDamage)
        {
            radius = hazardRadius; warningTime = telegraphSeconds; damage = hitDamage;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Resolve());
        }

        IEnumerator Resolve()
        {
            yield return new WaitForSeconds(warningTime);
            Sigil.Arc(transform.position,radius,new Color(.68f,1,.22f));
            PlayerHealth player = GameBootstrap.Instance != null ? GameBootstrap.Instance.PlayerHealth : null;
            if (player != null)
            {
                Vector3 delta = player.transform.position - transform.position;
                delta.y = 0f;
                if (player.transform.position.y < 1.55f && delta.sqrMagnitude <= radius * radius) player.TakeDamage(damage);
            }
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.Pools != null)
                GameBootstrap.Instance.Pools.Release(gameObject, "ash_hazard");
            else Destroy(gameObject);
        }

        void OnDisable() { if (routine != null) { StopCoroutine(routine); routine = null; } }

        static GameObject CreateHazard()
        {
            GameObject hazard = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hazard.name = "Pooled Ashfall hazard telegraph";
            hazard.GetComponent<Collider>().enabled = false;
            Verge.Paint(hazard,"omen",new Color(.58f,1,.22f,.96f));
            hazard.AddComponent<AshHazard>();
            return hazard;
        }
    }
}
