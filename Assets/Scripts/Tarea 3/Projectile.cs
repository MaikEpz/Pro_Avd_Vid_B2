using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 15f;
    [SerializeField] private float lifeTime = 3f;
    [SerializeField] private Transform punta;

    private Rigidbody body;
    private Transform owner;
    private float remainingTime;
    private bool flying;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    public void Launch(
        Vector3 position,
        Quaternion rotation,
        Transform shooter
    )
    {
        owner = shooter;
        remainingTime = lifeTime;

        transform.SetPositionAndRotation(position, rotation);
        body.position = position;
        body.rotation = rotation;

        flying = true;
        gameObject.SetActive(true);
    }

    private void FixedUpdate()
    {
        if (!flying)
            return;

        Vector3 nextPosition =
            body.position +
            transform.forward * speed * Time.fixedDeltaTime;

        body.MovePosition(nextPosition);

        remainingTime -= Time.fixedDeltaTime;

        if (remainingTime <= 0f)
        {
            ReturnToPool();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!flying)
            return;

        // Ignora los objetos del jugador.
        if (owner != null && other.transform.IsChildOf(owner))
            return;

        Debug.Log("El proyectil golpeó: " + other.name);

        bool isEnemy = other.CompareTag("Enemy");
        bool isSurface = other.CompareTag("Untagged");

        if (isEnemy || isSurface)
        {
            if (punta == null)
            {
                Debug.LogError("Falta asignar Punta en el proyectil.");
            }
            else
            {
                ShowEffects(other, isEnemy);
            }
        }

        ReturnToPool();
    }

    private void ShowEffects(Collider other, bool isEnemy)
    {
        Vector3 direction = transform.forward;

        // Empieza el rayo fuera del objeto golpeado.
        float distance =
            other.bounds.size.magnitude +
            speed * Time.fixedDeltaTime +
            0.5f;

        Vector3 origin = punta.position - direction * distance;
        Ray ray = new Ray(origin, direction);

        if (!other.Raycast(ray, out RaycastHit hit, distance * 2f))
            return;

        Quaternion effectRotation =
            Quaternion.LookRotation(hit.normal);

        // Efecto de impacto sobre la superficie.
        if (ImpactEffectPool.Instance != null && !isEnemy)
        {
            Vector3 impactPosition =
                hit.point + hit.normal * 0.03f;

            ImpactEffectPool.Instance.GetEffect(
                impactPosition,
                effectRotation
            );
        }
        else if (!isEnemy)
        {
            Debug.LogError("Falta ImpactEffectPool en la escena.");
        }

        // Sangre solamente cuando golpea a un enemigo.
        if (isEnemy)
        {
            if (BleedingEffectPool.Instance != null)
            {
                Vector3 bloodPosition =
                    hit.point + hit.normal * 0.15f;

                BleedingEffectPool.Instance.GetEffect(
                    bloodPosition,
                    effectRotation
                );
            }
            else
            {
                Debug.LogError("Falta BleedingEffectPool en la escena.");
            }
        }
    }

    private void ReturnToPool()
    {
        if (!flying)
            return;

        flying = false;
        ProjectilePool.Instance.ReturnProjectile(this);
    }
}
