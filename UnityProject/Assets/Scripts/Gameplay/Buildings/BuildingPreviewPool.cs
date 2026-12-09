using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class BuildingPreviewPool : MonoBehaviour
{
    [SerializeField] private Material _previewMaterial;

    private readonly Dictionary<BuildingData, GameObject> _previews = new();
    private Transform _inactiveRoot;

    public void Prewarm(BuildingData data) => GetOrCreate(data);

    public GameObject Acquire(BuildingData data) => GetOrCreate(data);

    public void Release(GameObject preview)
    {
        if (preview != null)
            preview.SetActive(false);
    }

    private GameObject GetOrCreate(BuildingData data)
    {
        if (data == null)
            return null;

        if (_previews.TryGetValue(data, out GameObject existing))
            return existing;

        GameObject preview = Create(data);
        _previews[data] = preview;
        return preview;
    }

    private GameObject Create(BuildingData data)
    {
        if (_previewMaterial == null)
        {
            Debug.LogError("BuildingPreviewPool: не назначен Preview Material.", this);
            return null;
        }

        GameObject prefab = data.PreviewModelPrefab;
        if (prefab == null)
        {
            Debug.LogWarning($"BuildingPreviewPool: у '{data.name}' нет модели первого уровня, превью не будет.", data);
            return null;
        }

        EnsureInactiveRoot();

        GameObject preview = Instantiate(prefab, _inactiveRoot);
        preview.name = $"{data.name}_Preview";

        MakePreview(preview);

        preview.SetActive(false);
        preview.transform.SetParent(transform, false);
        return preview;
    }

    private void MakePreview(GameObject root)
    {
        foreach (Light light in root.GetComponentsInChildren<Light>(true))
            light.enabled = false;

        foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;

        foreach (AudioSource audio in root.GetComponentsInChildren<AudioSource>(true))
        {
            audio.playOnAwake = false;
            audio.enabled = false;
        }

        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
            {
                int slots = renderer.sharedMaterials.Length;
                if (slots == 0)
                    continue;

                Material[] materials = new Material[slots];
                for (int i = 0; i < slots; i++)
                    materials[i] = _previewMaterial;

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            else
            {
                renderer.enabled = false;
            }
        }
    }

    private void EnsureInactiveRoot()
    {
        if (_inactiveRoot != null)
            return;

        GameObject holder = new GameObject("InactiveRoot");
        holder.SetActive(false);
        holder.transform.SetParent(transform, false);
        _inactiveRoot = holder.transform;
    }
}