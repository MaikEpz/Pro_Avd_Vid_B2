using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class ImpactEffectPool : MonoBehaviour
{
    public static ImpactEffectPool Instance { get; private set; }

    [SerializeField] private ImpactEffect effectPrefab;
    [SerializeField, Min(1)] private int initialSize = 10;
    [SerializeField, Min(1)] private int maxSize = 30;

    private ObjectPool<ImpactEffect> pool;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        maxSize = Mathf.Max(initialSize, maxSize);

        pool = new ObjectPool<ImpactEffect>(
            createFunc: CreateEffect,
            actionOnGet: null,
            actionOnRelease: effect =>
                effect.gameObject.SetActive(false),
            actionOnDestroy: effect =>
                Destroy(effect.gameObject),
            collectionCheck: true,
            defaultCapacity: initialSize,
            maxSize: maxSize
        );

        List<ImpactEffect> prepared = new List<ImpactEffect>();

        for (int i = 0; i < initialSize; i++)
        {
            prepared.Add(pool.Get());
        }

        foreach (ImpactEffect effect in prepared)
        {
            pool.Release(effect);
        }
    }

    private ImpactEffect CreateEffect()
    {
        ImpactEffect effect = Instantiate(effectPrefab, transform);
        effect.gameObject.SetActive(false);
        return effect;
    }

    public void GetEffect(Vector3 position, Quaternion rotation)
    {
        ImpactEffect effect = pool.Get();
        effect.Play(position, rotation);
    }

    public void ReturnEffect(ImpactEffect effect)
    {
        pool.Release(effect);
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        pool?.Clear();
        Instance = null;
    }
}