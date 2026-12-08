using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PooledEffect : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float lifetime = 2f;

    public GameObject Prefab { get; private set; }

    private ParticleSystem[] systems;
    private readonly List<ParticleSystem> independentEmitters = new List<ParticleSystem>();
    private Coroutine returnRoutine;
    private WaitForSeconds returnDelay;

    internal void Initialize(GameObject prefab)
    {
        Prefab = prefab;
        returnDelay = new WaitForSeconds(lifetime);
        systems = GetComponentsInChildren<ParticleSystem>(true);
        var subEmitters = new HashSet<ParticleSystem>();
        foreach (ParticleSystem system in systems)
        {
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.useUnscaledTime = false;
            main.stopAction = ParticleSystemStopAction.None;

            var sub = system.subEmitters;
            if (!sub.enabled) continue;
            for (int i = 0; i < sub.subEmittersCount; i++)
            {
                subEmitters.Add(sub.GetSubEmitterSystem(i));
            }
        }

        foreach (ParticleSystem system in systems)
        {
            // Sub-emitters are triggered by their owning system.
            if (!subEmitters.Contains(system)) independentEmitters.Add(system);
        }
    }

    internal void Begin()
    {
        ResetPlayback();
        foreach (ParticleSystem system in independentEmitters)
        {
            if (system.gameObject.activeInHierarchy) system.Play(false);
        }
        returnRoutine = StartCoroutine(ReturnAfterDelay());
    }

    public void ReturnToPool()
    {
        if (Prefab != null) TemporaryEffectPool.Return(this);
    }

    private IEnumerator ReturnAfterDelay()
    {
        yield return returnDelay;
        returnRoutine = null;
        ReturnToPool();
    }

    private void OnDisable()
    {
        ResetPlayback();
    }

    private void ResetPlayback()
    {
        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
        }

        if (systems == null) return;
        foreach (ParticleSystem system in systems)
        {
            if (system != null) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
