using UnityEngine;

public sealed class PooledProjectile : MonoBehaviour
{
    public GameObject Prefab;

    private void OnDestroy()
    {
        ProjectilePool.ForgetDestroyed(gameObject);
    }
}
