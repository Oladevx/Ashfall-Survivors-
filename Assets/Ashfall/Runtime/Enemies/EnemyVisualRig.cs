using UnityEngine;

namespace AshfallSurvivors
{
    /// <summary>Role-readable low-poly silhouette accents; replace meshes/materials with approved art assets in the art phase.</summary>
    public sealed class EnemyVisualRig : MonoBehaviour
    {
        GameObject crest, leftArmor, rightArmor, staff, rune;
        MeshFilter rootMeshFilter;
        Mesh rootMesh;
        Renderer rootRenderer;
        Material[] rootMaterials;
        Renderer crestRenderer, leftRenderer, rightRenderer, staffRenderer, runeRenderer;
        MaterialPropertyBlock block;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            block = new MaterialPropertyBlock();
            rootMeshFilter = GetComponent<MeshFilter>(); rootRenderer = GetComponent<Renderer>();
            if (rootMeshFilter != null) rootMesh = rootMeshFilter.sharedMesh;
            if (rootRenderer != null) rootMaterials = rootRenderer.sharedMaterials;
        }

        void EnsureFallbackParts()
        {
            if (crest != null) return;
            crest = CreatePart("Role Crest", PrimitiveType.Cylinder, new Vector3(0f, 0.83f, 0.02f), new Vector3(0.18f, 0.2f, 0.18f));
            leftArmor = CreatePart("Left Armor", PrimitiveType.Cube, new Vector3(-0.34f, 0.42f, 0f), new Vector3(0.3f, 0.3f, 0.3f));
            rightArmor = CreatePart("Right Armor", PrimitiveType.Cube, new Vector3(0.34f, 0.42f, 0f), new Vector3(0.3f, 0.3f, 0.3f));
            staff = CreatePart("Ranged Staff", PrimitiveType.Cylinder, new Vector3(0.56f, 0.02f, 0.08f), new Vector3(0.09f, 0.7f, 0.09f));
            staff.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            rune = CreatePart("Chest Rune", PrimitiveType.Sphere, new Vector3(0f, 0.35f, 0.43f), new Vector3(0.2f, 0.2f, 0.12f));
            crestRenderer = crest.GetComponent<Renderer>(); leftRenderer = leftArmor.GetComponent<Renderer>();
            rightRenderer = rightArmor.GetComponent<Renderer>(); staffRenderer = staff.GetComponent<Renderer>(); runeRenderer = rune.GetComponent<Renderer>();
            crest.SetActive(false); leftArmor.SetActive(false); rightArmor.SetActive(false); staff.SetActive(false); rune.SetActive(false);
        }

        GameObject CreatePart(string partName, PrimitiveType shape, Vector3 position, Vector3 scale)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = partName; part.transform.SetParent(transform, false);
            part.transform.localPosition = position; part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) { collider.enabled = false; Destroy(collider); }
            return part;
        }

        public void Configure(EnemyRole role, Color bodyColor, bool boss)
        {
            string modelId = boss ? "ashwarden" : RoleModel(role);
            if (VisualModelLoader.Apply(gameObject, modelId)) return;
            if (rootMeshFilter != null) rootMeshFilter.sharedMesh = rootMesh;
            if (rootRenderer != null && rootMaterials != null) rootRenderer.sharedMaterials = rootMaterials;
            EnsureFallbackParts();
            crest.SetActive(false); leftArmor.SetActive(false); rightArmor.SetActive(false); staff.SetActive(false); rune.SetActive(false);
            crest.transform.localScale = new Vector3(0.18f, 0.2f, 0.18f);
            leftArmor.transform.localScale = rightArmor.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
            staff.transform.localScale = new Vector3(0.09f, 0.7f, 0.09f);
            rune.transform.localScale = new Vector3(0.2f, 0.2f, 0.12f);
            Color accent = Color.Lerp(bodyColor, new Color(1f, 0.7f, 0.24f), 0.58f);
            switch (role)
            {
                case EnemyRole.Swarm:
                    rune.SetActive(true); SetColor(runeRenderer, Color.Lerp(bodyColor, Color.black, 0.38f));
                    break;
                case EnemyRole.Fast:
                    crest.SetActive(true); crest.transform.localScale = new Vector3(0.11f, 0.42f, 0.11f);
                    rune.SetActive(true); rune.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
                    SetColor(crestRenderer, accent); SetColor(runeRenderer, new Color(1f, 0.32f, 0.08f));
                    break;
                case EnemyRole.Heavy:
                    leftArmor.SetActive(true); rightArmor.SetActive(true); crest.SetActive(true);
                    leftArmor.transform.localScale = rightArmor.transform.localScale = new Vector3(0.44f, 0.42f, 0.38f);
                    SetColor(leftRenderer, Color.Lerp(bodyColor, Color.black, 0.25f)); SetColor(rightRenderer, Color.Lerp(bodyColor, Color.black, 0.25f)); SetColor(crestRenderer, accent);
                    break;
                case EnemyRole.Ranged:
                    staff.SetActive(true); rune.SetActive(true); crest.SetActive(true);
                    SetColor(staffRenderer, Color.Lerp(bodyColor, new Color(0.63f, 0.38f, 1f), 0.65f)); SetColor(runeRenderer, new Color(0.78f, 0.5f, 1f)); SetColor(crestRenderer, accent);
                    break;
                case EnemyRole.Special:
                    crest.SetActive(true); staff.SetActive(true); rune.SetActive(true);
                    crest.transform.localScale = new Vector3(0.23f, 0.36f, 0.23f);
                    SetColor(crestRenderer, new Color(0.24f, 0.82f, 0.54f)); SetColor(staffRenderer, new Color(0.28f, 0.55f, 0.37f)); SetColor(runeRenderer, new Color(0.45f, 1f, 0.68f));
                    break;
                case EnemyRole.Elite:
                    crest.SetActive(true); leftArmor.SetActive(true); rightArmor.SetActive(true); rune.SetActive(true);
                    crest.transform.localScale = new Vector3(0.26f, 0.42f, 0.26f);
                    leftArmor.transform.localScale = rightArmor.transform.localScale = new Vector3(0.36f, 0.36f, 0.36f);
                    SetColor(crestRenderer, new Color(1f, 0.32f, 0.08f)); SetColor(leftRenderer, accent); SetColor(rightRenderer, accent); SetColor(runeRenderer, new Color(1f, 0.72f, 0.18f));
                    break;
            }
            if (boss)
            {
                crest.SetActive(true); leftArmor.SetActive(true); rightArmor.SetActive(true); rune.SetActive(true);
                crest.transform.localScale = new Vector3(0.4f, 0.72f, 0.4f);
                leftArmor.transform.localScale = rightArmor.transform.localScale = new Vector3(0.58f, 0.52f, 0.5f);
                SetColor(crestRenderer, new Color(1f, 0.2f, 0.08f)); SetColor(leftRenderer, new Color(0.68f, 0.22f, 0.11f));
                SetColor(rightRenderer, new Color(0.68f, 0.22f, 0.11f)); SetColor(runeRenderer, new Color(1f, 0.48f, 0.16f));
            }
        }

        static string RoleModel(EnemyRole role)
        {
            switch (role)
            {
                case EnemyRole.Fast: return "cinderstalker";
                case EnemyRole.Heavy: return "slagbound";
                case EnemyRole.Ranged: return "ashcaller";
                case EnemyRole.Special: return "hollowmire";
                case EnemyRole.Elite: return "cinderelite";
                default: return "ashling";
            }
        }

        void SetColor(Renderer target, Color color)
        {
            if (target == null) return;
            block.Clear(); block.SetColor(ColorId, color); block.SetColor(BaseColorId, color); target.SetPropertyBlock(block);
        }
    }
}
