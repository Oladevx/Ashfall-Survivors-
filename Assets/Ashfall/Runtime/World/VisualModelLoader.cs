using System.Collections.Generic;
using UnityEngine;

namespace AshfallSurvivors
{
    /// <summary>Loads authored low-poly OBJ meshes from Resources, retaining primitive fallbacks if an asset is unavailable.</summary>
    public static class VisualModelLoader
    {
        static readonly Dictionary<string, GameObject> modelCache = new Dictionary<string, GameObject>();

        public static bool Apply(GameObject target, string modelId)
        {
            if (target == null || string.IsNullOrWhiteSpace(modelId)) return false;
            if (EmberRig.Dress(target,modelId)) return true;
            GameObject source = Load(modelId);
            if (source == null) return false;
            MeshFilter sourceFilter = source.GetComponentInChildren<MeshFilter>();
            MeshRenderer sourceRenderer = source.GetComponentInChildren<MeshRenderer>();
            MeshFilter targetFilter = target.GetComponent<MeshFilter>();
            MeshRenderer targetRenderer = target.GetComponent<MeshRenderer>();
            if (sourceFilter == null || sourceFilter.sharedMesh == null || sourceRenderer == null || targetFilter == null || targetRenderer == null) return false;
            targetFilter.sharedMesh = sourceFilter.sharedMesh;
            targetRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
            targetRenderer.enabled = true;
            return true;
        }

        static GameObject Load(string modelId)
        {
            if (modelCache.TryGetValue(modelId, out GameObject cached)) return cached;
            GameObject loaded = Resources.Load<GameObject>("Ashfall/Models/" + modelId);
            modelCache[modelId] = loaded;
            return loaded;
        }
    }
}
