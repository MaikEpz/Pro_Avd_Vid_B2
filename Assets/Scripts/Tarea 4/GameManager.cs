using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Contadores visibles en el Inspector")]
    [SerializeField, Min(0)] private int monedasOro;
    [SerializeField, Min(0)] private int monedasPlata;
    [SerializeField, Min(0)] private int trofeos;

    public int MonedasOro { get { return this.monedasOro; } }
    public int MonedasPlata { get { return this.monedasPlata; } }
    public int Trofeos { get { return this.trofeos; } }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void AgregarMonedaOro()
    {
        monedasOro++;
    }

    public void AgregarMonedaPlata()
    {
        monedasPlata++;
    }

    public void AgregarTrofeo()
    {
        trofeos++;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
