using UnityEngine;

public class Collectible : MonoBehaviour
{
    private CollectibleType collectibleType;
    private CollectiblePool pool;

    public CollectibleType Type { get { return this.collectibleType; } }
    public CollectiblePool Owner { get { return this.pool; } }

    public void Initialize(
        CollectibleType type, CollectiblePool ownerPool,
        Vector3 position, Quaternion rotation)
    {
        collectibleType = type;
        pool = ownerPool;
        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!gameObject.activeSelf || !other.CompareTag("Player"))
            return;

        if (pool == null)
        {
            Debug.LogError(
                "Este recogible no fue solicitado al CollectiblePool.", this);
            return;
        }

        if (GameManager.Instance == null)
        {
            Debug.LogError("Falta GameManager en la escena.", this);
            return;
        }

        // Evita contar dos veces mientras se devuelve al pool.
        gameObject.SetActive(false);

        switch (collectibleType)
        {
            case CollectibleType.GoldCoin:
                GameManager.Instance.AgregarMonedaOro();
                break;
            case CollectibleType.SilverCoin:
                GameManager.Instance.AgregarMonedaPlata();
                break;
            case CollectibleType.Trophy:
                GameManager.Instance.AgregarTrofeo();
                break;
        }

        pool.ReturnCollectible(this);
    }
}
