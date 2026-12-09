using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy_ParticleController : MonoBehaviour
{
    [SerializeField] private List<ParticleSystem> _particles;
    
    public void PlayDeathAnimation()
    {
        foreach (ParticleSystem particle in _particles)
        {
            particle.Play();
        }
        
    }
    public void RestartParticles()
    {
        foreach (ParticleSystem particle in _particles)
        {

            particle.Stop();
            particle.Clear();
            particle.transform.localPosition = Vector3.zero;
            particle.transform.localRotation = Quaternion.identity;
        }
    }
}
