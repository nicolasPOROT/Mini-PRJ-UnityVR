using System.Collections.Generic;
using UnityEngine;

public class FruitPiecePool : MonoBehaviour
{
    [SerializeField] private Material dissolveMaterial;
    [SerializeField] private DissolvablePiece.Strategy strategy = DissolvablePiece.Strategy.MaterialInstance;
    [SerializeField, Min(0)] private int initialCapacity = 12;
    private readonly Stack<DissolvablePiece> inactive = new Stack<DissolvablePiece>();

    public void Initialize(Material material, DissolvablePiece.Strategy selectedStrategy)
    {
        dissolveMaterial = material;
        strategy = selectedStrategy;
    }

    private void Awake()
    {
        if (dissolveMaterial == null)
        {
            Debug.LogError("Assign a dissolve material to the fruit piece pool.", this);
            return;
        }
        for (int i = 0; i < initialCapacity; i++) inactive.Push(CreatePiece());
    }

    public void Show(GameObject generatedHull, float cutForce)
    {
        if (generatedHull == null) return;
        if (dissolveMaterial == null)
        {
            Debug.LogError("A dissolve material is required for fruit pieces.", this);
            Destroy(generatedHull);
            return;
        }

        DissolvablePiece piece = inactive.Count > 0 ? inactive.Pop() : CreatePiece();
        Mesh generatedMesh = generatedHull.GetComponent<MeshFilter>().sharedMesh;
        MeshFilter filter = piece.GetComponent<MeshFilter>();
        MeshCollider collider = piece.GetComponent<MeshCollider>();
        Rigidbody body = piece.GetComponent<Rigidbody>();
        piece.transform.SetPositionAndRotation(generatedHull.transform.position, generatedHull.transform.rotation);
        piece.transform.localScale = generatedHull.transform.lossyScale;
        filter.sharedMesh = generatedMesh;
        collider.sharedMesh = generatedMesh;
        Destroy(generatedHull);

        piece.gameObject.SetActive(true);
        piece.ResetForReuse();
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.AddExplosionForce(cutForce, piece.transform.position, 1f);
        piece.StartDissolve();
    }

    private DissolvablePiece CreatePiece()
    {
        GameObject obj = new GameObject("Fruit Piece");
        obj.SetActive(false);
        obj.transform.SetParent(transform, false);
        obj.AddComponent<MeshFilter>();
        obj.AddComponent<MeshRenderer>();
        MeshCollider collider = obj.AddComponent<MeshCollider>();
        collider.convex = true;
        obj.AddComponent<Rigidbody>();
        DissolvablePiece piece = obj.AddComponent<DissolvablePiece>();
        obj.SetActive(true);
        piece.Configure(dissolveMaterial, strategy);
        piece.Finished += ReleasePiece;
        obj.SetActive(false);
        return piece;
    }

    private void ReleasePiece(DissolvablePiece piece)
    {
        MeshFilter filter = piece.GetComponent<MeshFilter>();
        Mesh mesh = filter.sharedMesh;
        piece.GetComponent<MeshCollider>().sharedMesh = null;
        filter.sharedMesh = null;
        if (mesh != null) Destroy(mesh);
        piece.gameObject.SetActive(false);
        piece.transform.SetParent(transform, false);
        inactive.Push(piece);
    }
}
