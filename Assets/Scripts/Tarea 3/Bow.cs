using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Bow : MonoBehaviour
{
    [SerializeField] private Transform puntoDisparo;
    [SerializeField] private float shootInterval = 0.1f;

    private float nextShotTime;

    private void Update()
    {
        bool clicked = false;

#if ENABLE_INPUT_SYSTEM
        clicked = Mouse.current != null &&
                  Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        clicked = Input.GetMouseButtonDown(0);
#endif

        if (clicked && Time.time >= nextShotTime)
        {
            Shoot();
        }
    }

    private void Shoot()
    {
        if (puntoDisparo == null)
        {
            Debug.LogError("Falta asignar PuntoDisparo en el arco.");
            return;
        }

        if (ProjectilePool.Instance == null)
        {
            Debug.LogError("Falta un ProjectilePool activo en la escena.");
            return;
        }

        ProjectilePool.Instance.GetProjectile(
            puntoDisparo.position,
            puntoDisparo.rotation,
            transform.root
        );

        nextShotTime = Time.time + shootInterval;
    }
}