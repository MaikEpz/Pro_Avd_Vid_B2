using System;
using UnityEngine;

[Serializable]
public class EnemyFactoryEntry
{
    [SerializeField] private EnemyType type;
    [SerializeField] private GameObject prefab;

    public EnemyType Type { get { return this.type; } }
    public GameObject Prefab { get { return this.prefab; } }
}
