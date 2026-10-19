using System.Collections;
using UnityEngine;

public class BleedingEffect : MonoBehaviour
{
    [SerializeField] private float seconds = 0.5f;

    private ParticleSystem[] particles;

    private void Awake()
    {
        particles = GetComponentsInChildren<ParticleSystem>(true);
    }

    public void Play(Vector3 position, Quaternion rotation)
    {
        StopAllCoroutines();

        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);

        foreach (ParticleSystem particle in particles)
        {
            particle.Stop(
                false,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            particle.Play(false);
        }

        StartCoroutine(ReturnAfterPlaying());
    }

    private IEnumerator ReturnAfterPlaying()
    {
        yield return new WaitForSeconds(seconds);

        // Espera a que terminen todas las partículas.
        while (HasLivingParticles())
        {
            yield return null;
        }
        BleedingEffectPool.Instance.ReturnEffect(this);
    }

    private bool HasLivingParticles()
    {
        foreach (ParticleSystem particle in particles)
        {
            if (particle.IsAlive(false))
                return true;
        }
        return false;
    }
}