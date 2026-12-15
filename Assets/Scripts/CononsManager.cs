using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class CononsManager : MonoBehaviour
{
    private const float WaveSpacing = 0.5f;

    [SerializeField] private CanonShoot[] canons;

    [Header("Projectile spawning")]
    [SerializeField, Min(1)] private int maxActiveObjects = 8;
    [SerializeField, Min(0.51f)] private float spawnInterval = 1.2f;
    [SerializeField, Min(0.51f)] private float extremeSpawnInterval = 0.85f;

    [Header("Projectile cleanup")]
    [SerializeField] private Transform cleanupOrigin;
    [SerializeField, Min(0.01f)] private float cleanupInterval = 0.3f;
    [SerializeField] private float minHeightOffset = -3f;
    [SerializeField, Min(0.1f)] private float maxHorizontalDistance = 12f;

    private Coroutine cleanupRoutine;
    private Coroutine spawnRoutine;
    private GameManager gameManager;

    public int CurrentActiveObjects => ProjectilePool.ActiveCount;

    private void Awake()
    {
        gameManager = GetComponent<GameManager>();
    }

    private void OnEnable()
    {
        if (gameManager == null) return;

        gameManager.GameEnded += StopRound;
        Transform origin = cleanupOrigin != null ? cleanupOrigin : transform.root;
        cleanupRoutine = StartCoroutine(ProjectilePool.CleanupLoop(
            origin, cleanupInterval, minHeightOffset, maxHorizontalDistance));
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    private void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.GameEnded -= StopRound;
        }
        StopRound();
    }

    private IEnumerator SpawnLoop()
    {
        // Wait for GameManager.Start to apply the selected difficulty.
        yield return null;
        int difficulty = gameManager.difficulty;
        float interval = difficulty == 4 ? extremeSpawnInterval : spawnInterval;
        bool twoProjectiles = difficulty != 0 && difficulty != 2;
        var fullInterval = new WaitForSeconds(interval);
        var secondShotDelay = new WaitForSeconds(WaveSpacing);
        var remainder = new WaitForSeconds(interval - WaveSpacing);
        WaitForSeconds nextDelay = fullInterval;

        while (gameManager.IsPlaying)
        {
            yield return nextDelay;
            nextDelay = fullInterval;
            if (!TryShoot() || !twoProjectiles) continue;

            yield return secondShotDelay;
            TryShoot();
            nextDelay = remainder;
        }
    }

    private bool TryShoot()
    {
        if (!gameManager.IsPlaying || CurrentActiveObjects >= maxActiveObjects || canons.Length == 0)
            return false;

        foreach (CanonShoot canon in canons)
        {
            if (canon == null || !canon.IsReady) return false;
        }

        return canons[Random.Range(0, canons.Length)].Shoot();
    }

    private void StopRound()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
        if (cleanupRoutine != null)
        {
            StopCoroutine(cleanupRoutine);
            cleanupRoutine = null;
            ProjectilePool.ReturnAll();
        }
    }
}
