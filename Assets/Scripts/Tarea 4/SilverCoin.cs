using UnityEngine;

public class SilverCoin : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (!gameObject.activeSelf || !other.CompareTag("Player"))
            return;

        if (GameManager.Instance == null)
        {
            Debug.LogError("Falta GameManager en la escena.", this);
            return;
        }

        gameObject.SetActive(false);
        GameManager.Instance.AgregarMonedaPlata();
        Destroy(gameObject);
    }
}
