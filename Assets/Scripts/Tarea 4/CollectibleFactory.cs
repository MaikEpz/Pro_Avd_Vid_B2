using System.Collections.Generic;
using UnityEngine;

public class CollectibleFactory : MonoBehaviour
{
    [SerializeField] private List<CollectibleFactoryEntry> collectiblePrefabs =
        new List<CollectibleFactoryEntry>();

    private readonly Dictionary<CollectibleType, GameObject> prefabDictionary =
        new Dictionary<CollectibleType, GameObject>();
    private void Awake()
    {
        prefabDictionary.Clear();

        foreach (CollectibleFactoryEntry entry in collectiblePrefabs)
        {
            if (entry == null || entry.Prefab == null)
            {
                Debug.LogError("CollectibleFactory: hay una entrada sin prefab.", this);
                continue;
            }
            if (prefabDictionary.ContainsKey(entry.Type))
            {
                Debug.LogError("CollectibleFactory: tipo duplicado: " + entry.Type, this);
                continue;
            }
            if (entry.Prefab.GetComponent<Collectible>() == null)
            {
                Debug.LogError("CollectibleFactory: falta Collectible en la raiz de " +
                    entry.Prefab.name, this);
                continue;
            }
            prefabDictionary.Add(entry.Type, entry.Prefab);
        }
    }

    public GameObject CreateCollectible(
        CollectibleType type, Vector3 position, Quaternion rotation)
    {
        if (!prefabDictionary.TryGetValue(type, out GameObject prefab))
        {
            Debug.LogError("CollectibleFactory: no hay prefab para " + type, this);
            return null;
        }

        GameObject instance = Instantiate(prefab, position, rotation);
        instance.SetActive(false);
        return instance;
    }
}
