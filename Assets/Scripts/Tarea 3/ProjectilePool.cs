using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class ProjectilePool : MonoBehaviour
{
    public static ProjectilePool Instance { get; private set; }

    [SerializeField] private Projectile projectilePrefab;
    [SerializeField, Min(1)] private int initialSize = 10;
    [SerializeField, Min(1)] private int maxSize = 30;

    private ObjectPool<Projectile> pool;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        maxSize = Mathf.Max(initialSize, maxSize);

        pool = new ObjectPool<Projectile>(
            createFunc: CreateProjectile,
            actionOnGet: null,
            actionOnRelease: projectile =>
                projectile.gameObject.SetActive(false),
            actionOnDestroy: projectile =>
                Destroy(projectile.gameObject),
            collectionCheck: true,
            defaultCapacity: initialSize,
            maxSize: maxSize
        );

        // Prepara varias instancias al iniciar.
        List<Projectile> prepared = new List<Projectile>();

        for (int i = 0; i < initialSize; i++)
        {
            prepared.Add(pool.Get());
        }

        foreach (Projectile projectile in prepared)
        {
            pool.Release(projectile);
        }
    }

    private Projectile CreateProjectile()
    {
        Projectile projectile =
            Instantiate(projectilePrefab, transform);

        projectile.gameObject.SetActive(false);

        return projectile;
    }

    public void GetProjectile(
        Vector3 position,
        Quaternion rotation,
        Transform shooter
    )
    {
        Projectile projectile = pool.Get();
        projectile.Launch(position, rotation, shooter);
    }

    public void ReturnProjectile(Projectile projectile)
    {
        pool.Release(projectile);
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        pool?.Clear();
        Instance = null;
    }
}