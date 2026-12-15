using UnityEngine;
using UnityEngine.AddressableAssets;

public abstract class SliceableObject : MonoBehaviour
{
    [SerializeField] private AssetReferenceGameObject pcvrSliceEffect;
    [SerializeField] private AssetReferenceGameObject questSliceEffect;
    public AudioClip sliceAudioClip;
    private bool resolved;

    protected virtual void OnEnable()
    {
        resolved = false;
    }

    public bool TryResolve()
    {
        if (resolved || !isActiveAndEnabled) return false;

        resolved = true;
        return true;
    }

    public AssetReferenceGameObject GetSliceEffect()
    {
        AssetReferenceGameObject sliceEffect = Application.platform == RuntimePlatform.Android
            ? questSliceEffect
            : pcvrSliceEffect;

        if (sliceEffect == null || !sliceEffect.RuntimeKeyIsValid())
        {
            Debug.LogError($"No {(Application.platform == RuntimePlatform.Android ? "Quest" : "PCVR")} slice effect is configured on {name}.", this);
        }

        return sliceEffect;
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("fruitKillZone"))
        {
            ResolveMiss();
        }
    }

    internal void ResolveMiss()
    {
        if (!TryResolve()) return;

        OnMissed();
        ProjectilePool.Return(gameObject);
    }

    // Méthodes virtuelles à override
    protected virtual void OnMissed() { }
    public virtual void IsSliced() { }
}
