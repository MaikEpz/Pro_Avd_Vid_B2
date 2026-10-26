using UnityEngine;

public class ActiveCollectibleRoom : MonoBehaviour
{
    [SerializeField] private CollectibleSpawner collectibleSpawner;
    private bool active;

    private void OnTriggerEnter(Collider other)
    {
        if (active || !other.CompareTag("Player"))
            return;
        if (collectibleSpawner == null)
        {
            Debug.LogError("ActiveCollectibleRoom: asigna Collectible Spawner.", this);
            return;
        }

        active = true;
        collectibleSpawner.Spawn();
    }
}
