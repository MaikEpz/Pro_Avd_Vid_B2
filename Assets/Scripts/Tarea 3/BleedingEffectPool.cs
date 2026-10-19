using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class BleedingEffectPool : MonoBehaviour
{
    public static BleedingEffectPool Instance { get; private set; }

    [SerializeField] private BleedingEffect effectPrefab;
    [SerializeField, Min(1)] private int initialSize = 10;
    [SerializeField, Min(1)] private int maxSize = 30;

    private ObjectPool<BleedingEffect> pool;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        maxSize = Mathf.Max(initialSize, maxSize);

        pool = new ObjectPool<BleedingEffect>(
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

        List<BleedingEffect> prepared = new List<BleedingEffect>();

        for (int i = 0; i < initialSize; i++)
        {
            prepared.Add(pool.Get());
        }

        foreach (BleedingEffect effect in prepared)
        {
            pool.Release(effect);
        }
    }

    private BleedingEffect CreateEffect()
    {
        BleedingEffect effect = Instantiate(effectPrefab, transform);
        effect.gameObject.SetActive(false);
        return effect;
    }

    public void GetEffect(Vector3 position, Quaternion rotation)
    {
        BleedingEffect effect = pool.Get();
        effect.Play(position, rotation);
    }

    public void ReturnEffect(BleedingEffect effect)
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