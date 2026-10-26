using System.Collections.Generic;
using UnityEngine;

public class EnemyFactory : MonoBehaviour
{
    [SerializeField] private List<EnemyFactoryEntry> enemyPrefabs =
        new List<EnemyFactoryEntry>();

    private readonly Dictionary<EnemyType, GameObject> prefabDictionary =
        new Dictionary<EnemyType, GameObject>();
    private void Awake()
    {
        prefabDictionary.Clear();

        foreach (EnemyFactoryEntry entry in enemyPrefabs)
        {
            if (entry == null || entry.Prefab == null)
            {
                Debug.LogError("EnemyFactory: hay una entrada sin prefab.", this);
                continue;
            }
            if (prefabDictionary.ContainsKey(entry.Type))
            {
                Debug.LogError("EnemyFactory: tipo duplicado: " + entry.Type, this);
                continue;
            }
            if (entry.Prefab.GetComponent<Enemy>() == null)
            {
                Debug.LogError("EnemyFactory: falta Enemy en la raiz de " +
                    entry.Prefab.name, this);
                continue;
            }
            prefabDictionary.Add(entry.Type, entry.Prefab);
        }
    }

    public GameObject CreateEnemy(
        EnemyType type, Vector3 position, Quaternion rotation)
    {
        if (!prefabDictionary.TryGetValue(type, out GameObject prefab))
        {
            Debug.LogError("EnemyFactory: no hay prefab para " + type, this);
            return null;
        }

        GameObject instance = Instantiate(prefab, position, rotation);
        instance.SetActive(false);
        return instance;
    }
}
