using System.Collections.Generic;
using UnityEngine;

public class CollectibleSpawner : MonoBehaviour
{
    [SerializeField] private CollectiblePool collectiblePool;
    [SerializeField] private CollectibleType collectibleType;
    [SerializeField] private List<Transform> wayPoints = new List<Transform>();

    public void Spawn()
    {
        if (collectiblePool == null)
        {
            Debug.LogError("CollectibleSpawner: asigna Collectible Pool.", this);
            return;
        }
        if (wayPoints.Count == 0)
        {
            Debug.LogError("CollectibleSpawner: agrega puntos a Way Points.", this);
            return;
        }

        foreach (Transform point in wayPoints)
        {
            if (point == null)
            {
                Debug.LogWarning("CollectibleSpawner: hay un punto vacio.", this);
                continue;
            }
            collectiblePool.GetCollectible(collectibleType, point.position, point.rotation);
        }
    }
}
