using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private EnemyPool enemyPool;
    [SerializeField] private EnemyType enemyType;
    [SerializeField] private List<Transform> wayPoints = new List<Transform>();

    public void Spawn()
    {
        if (enemyPool == null)
        {
            Debug.LogError("EnemySpawner: asigna Enemy Pool.", this);
            return;
        }
        if (wayPoints.Count == 0)
        {
            Debug.LogError("EnemySpawner: agrega puntos a Way Points.", this);
            return;
        }

        foreach (Transform point in wayPoints)
        {
            if (point == null)
            {
                Debug.LogWarning("EnemySpawner: hay un punto vacio.", this);
                continue;
            }
            enemyPool.GetEnemy(enemyType, point.position, point.rotation);
        }
    }
}
