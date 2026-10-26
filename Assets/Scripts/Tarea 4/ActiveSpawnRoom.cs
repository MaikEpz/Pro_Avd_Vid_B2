using UnityEngine;

public class ActiveSpawnRoom : MonoBehaviour
{
    [SerializeField] private EnemySpawner enemySpawner;
    private bool active;

    private void OnTriggerEnter(Collider other)
    {
        if (active || !other.CompareTag("Player"))
            return;
        if (enemySpawner == null)
        {
            Debug.LogError("ActiveSpawnRoom: asigna Enemy Spawner.", this);
            return;
        }

        active = true;
        enemySpawner.Spawn();
    }
}
