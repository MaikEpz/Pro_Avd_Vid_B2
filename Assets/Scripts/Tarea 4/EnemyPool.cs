using System.Collections.Generic;
using UnityEngine;

public class EnemyPool : MonoBehaviour
{
    [SerializeField] private EnemyFactory factory;

    private readonly Dictionary<EnemyType, Queue<Enemy>> pools =
        new Dictionary<EnemyType, Queue<Enemy>>();

    public Enemy GetEnemy(
        EnemyType type, Vector3 position, Quaternion rotation)
    {
        if (!pools.TryGetValue(type, out Queue<Enemy> queue))
        {
            queue = new Queue<Enemy>();
            pools.Add(type, queue);
        }
        Enemy enemy = null;

        // Descarta referencias que se hubieran eliminado desde el editor.
        while (queue.Count > 0 && enemy == null)
            enemy = queue.Dequeue();

        if (enemy == null)
        {
            if (CreateAndPoolEnemy(type) == null)
                return null;
            enemy = queue.Dequeue();
        }

        enemy.Initialize(type, this, position, rotation);
        return enemy;
    }

    private Enemy CreateAndPoolEnemy(EnemyType type)
    {
        if (factory == null)
        {
            Debug.LogError("EnemyPool: asigna Factory en el Inspector.", this);
            return null;
        }

        GameObject instance = factory.CreateEnemy(
            type, transform.position, Quaternion.identity);
        if (instance == null)
            return null;

        Enemy enemy = instance.GetComponent<Enemy>();
        if (enemy == null)
        {
            Destroy(instance);
            Debug.LogError("EnemyPool: el prefab no tiene Enemy.", this);
            return null;
        }

        instance.transform.SetParent(transform, true);
        pools[type].Enqueue(enemy);
        return enemy;
    }

    public void ReturnEnemy(Enemy enemy)
    {
        if (enemy == null || enemy.Owner != this)
            return;

        if (!pools.TryGetValue(enemy.Type, out Queue<Enemy> queue))
            return;

        // La propia cola impide duplicados sin agregar campos al diagrama.
        if (queue.Contains(enemy))
            return;

        enemy.gameObject.SetActive(false);
        queue.Enqueue(enemy);
    }
}
