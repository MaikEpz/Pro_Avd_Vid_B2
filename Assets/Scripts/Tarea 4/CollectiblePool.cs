using System.Collections.Generic;
using UnityEngine;

public class CollectiblePool : MonoBehaviour
{
    [SerializeField] private CollectibleFactory factory;

    private readonly Dictionary<CollectibleType, Queue<Collectible>> pools =
        new Dictionary<CollectibleType, Queue<Collectible>>();

    public Collectible GetCollectible(
        CollectibleType type, Vector3 position, Quaternion rotation)
    {
        if (!pools.TryGetValue(type, out Queue<Collectible> queue))
        {
            queue = new Queue<Collectible>();
            pools.Add(type, queue);
        }
        Collectible collectible = null;

        // Descarta referencias que se hubieran eliminado desde el editor.
        while (queue.Count > 0 && collectible == null)
            collectible = queue.Dequeue();

        if (collectible == null)
        {
            if (CreateAndPoolCollectible(type) == null)
                return null;
            collectible = queue.Dequeue();
        }

        collectible.Initialize(type, this, position, rotation);
        return collectible;
    }

    private Collectible CreateAndPoolCollectible(CollectibleType type)
    {
        if (factory == null)
        {
            Debug.LogError("CollectiblePool: asigna Factory en el Inspector.", this);
            return null;
        }

        GameObject instance = factory.CreateCollectible(
            type, transform.position, Quaternion.identity);
        if (instance == null)
            return null;

        Collectible collectible = instance.GetComponent<Collectible>();
        if (collectible == null)
        {
            Destroy(instance);
            Debug.LogError("CollectiblePool: el prefab no tiene Collectible.", this);
            return null;
        }

        instance.transform.SetParent(transform, true);
        pools[type].Enqueue(collectible);
        return collectible;
    }

    public void ReturnCollectible(Collectible collectible)
    {
        if (collectible == null || collectible.Owner != this)
            return;

        if (!pools.TryGetValue(collectible.Type, out Queue<Collectible> queue))
            return;

        // La propia cola impide duplicados sin agregar campos al diagrama.
        if (queue.Contains(collectible))
            return;

        collectible.gameObject.SetActive(false);
        queue.Enqueue(collectible);
    }
}
