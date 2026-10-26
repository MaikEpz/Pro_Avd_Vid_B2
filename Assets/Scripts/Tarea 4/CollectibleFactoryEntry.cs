using System;
using UnityEngine;

[Serializable]
public class CollectibleFactoryEntry
{
    [SerializeField] private CollectibleType type;
    [SerializeField] private GameObject prefab;

    public CollectibleType Type { get { return this.type; } }
    public GameObject Prefab { get { return this.prefab; } }
}
