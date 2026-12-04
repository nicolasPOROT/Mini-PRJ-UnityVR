using System;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer), typeof(MeshFilter), typeof(MeshCollider))]
[RequireComponent(typeof(Rigidbody))]
public class DissolvablePiece : MonoBehaviour
{
    public enum Strategy { MaterialInstance, PropertyBlock }
    private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
    [SerializeField] private Strategy strategy = Strategy.MaterialInstance;
    [SerializeField] private float duration = 0.4f;
    public event Action<DissolvablePiece> Finished;

    private Renderer pieceRenderer;
    private Material instance;
    private MaterialPropertyBlock block;
    private float elapsed;
    private bool dissolving;

    private void Awake()
    {
        pieceRenderer = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
    }

    public void Configure(Material material, Strategy selectedStrategy)
    {
        strategy = selectedStrategy;
        if (instance != null) Destroy(instance);
        instance = null;
        pieceRenderer.sharedMaterial = material;
        if (strategy == Strategy.MaterialInstance)
            instance = pieceRenderer.material;
    }

    private void OnDestroy()
    {
        if (instance != null) Destroy(instance);
    }

    public void ResetForReuse()
    {
        dissolving = false;
        elapsed = 0f;
        SetDissolve(0f);
    }

    public void StartDissolve()
    {
        elapsed = 0f;
        dissolving = true;
    }

    private void Update()
    {
        if (!dissolving) return;
        elapsed += Time.deltaTime;
        float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
        SetDissolve(t * 1.05f);
        if (t >= 1f)
        {
            dissolving = false;
            Finished?.Invoke(this);
        }
    }

    private void SetDissolve(float value)
    {
        if (strategy == Strategy.MaterialInstance)
            instance.SetFloat(DissolveId, value);
        else
        {
            pieceRenderer.GetPropertyBlock(block);
            block.SetFloat(DissolveId, value);
            pieceRenderer.SetPropertyBlock(block);
        }
    }
}
