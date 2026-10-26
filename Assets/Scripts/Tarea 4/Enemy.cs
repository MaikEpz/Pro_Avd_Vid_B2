using UnityEngine;

public class Enemy : MonoBehaviour
{
    private EnemyType enemyType;
    private EnemyPool pool;

    // Estas propiedades solo permiten leer los dos campos del diagrama.
    public EnemyType Type { get { return this.enemyType; } }
    public EnemyPool Owner { get { return this.pool; } }

    public void Initialize(
        EnemyType type, EnemyPool ownerPool,
        Vector3 position, Quaternion rotation)
    {
        enemyType = type;
        pool = ownerPool;
        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (pool == null || !other.CompareTag("Player"))
            return;

        pool.ReturnEnemy(this);
    }
}
