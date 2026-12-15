using UnityEngine;
using EzySlice;

public class SliceObject : MonoBehaviour
{
    public Transform startSlicePoint;
    public Transform endSlicePoint;
    public VelocityEstimator velocityEstimator;
    public Material crossSectionMaterial;
    public float cutForce = 2000;
    public LayerMask sliceableLayer;
    [SerializeField] private FruitPiecePool piecePool;
    [SerializeField] private Material dissolveMaterial;
    [SerializeField] private DissolvablePiece.Strategy dissolveStrategy = DissolvablePiece.Strategy.MaterialInstance;

    private void Awake()
    {
        if (piecePool == null) piecePool = FindFirstObjectByType<FruitPiecePool>();
        if (piecePool == null && dissolveMaterial != null)
        {
            GameObject poolObject = new GameObject("Fruit Piece Pool");
            poolObject.SetActive(false);
            piecePool = poolObject.AddComponent<FruitPiecePool>();
            piecePool.Initialize(dissolveMaterial, dissolveStrategy);
            poolObject.SetActive(true);
        }
        int bombLayer = LayerMask.NameToLayer("Bomb");
        if (bombLayer >= 0)
        {
            sliceableLayer |= 1 << bombLayer;
        }
        else
        {
            Debug.LogWarning("The Bomb layer is missing; bombs cannot be sliced.", this);
        }
    }

    void FixedUpdate()
    {
        bool hasHit = Physics.Linecast(startSlicePoint.position, endSlicePoint.position, out RaycastHit hit, sliceableLayer);
        if (hasHit)
        {
            GameObject target = hit.transform.gameObject;
            Slice(target);
        }
    }

    public void Slice(GameObject target)
    {
        if (!target.TryGetComponent(out SliceableObject sliceableObject) || !sliceableObject.isActiveAndEnabled)
            return;

        Vector3 velocity = velocityEstimator.GetVelocityEstimate();
        Vector3 planeNormal = Vector3.Cross(endSlicePoint.position - startSlicePoint.position, velocity);
        planeNormal.Normalize();

        SlicedHull hull = target.Slice(endSlicePoint.position, planeNormal);
        if (hull != null && sliceableObject.TryResolve())
        {
            GameObject upperHull = hull.CreateUpperHull(target, crossSectionMaterial);

            GameObject lowerHull = hull.CreateLowerHull(target, crossSectionMaterial);


            sliceableObject.IsSliced();

            // Juice particles
            var sliceFx = sliceableObject.GetSliceEffect();
            if (sliceFx != null)
            {
                TemporaryEffectPool.Play(sliceFx, upperHull.transform.position, Quaternion.identity);
            }

            // Destroy main fruit
            ProjectilePool.Return(target);

            // Destroy sliced parts after 2 sec
            if (piecePool != null)
            {
                piecePool.Show(upperHull, cutForce);
                piecePool.Show(lowerHull, cutForce);
            }
            else
            {
                SetupSlicedComponent(upperHull);
                SetupSlicedComponent(lowerHull);
                Destroy(upperHull, 2f);
                Destroy(lowerHull, 2f);
            }
        }
    }

    public void SetupSlicedComponent(GameObject slicedObject)
    {
        Rigidbody rb = slicedObject.AddComponent<Rigidbody>();
        MeshCollider collider = slicedObject.AddComponent<MeshCollider>();
        collider.convex = true;
        rb.AddExplosionForce(cutForce, slicedObject.transform.position, 1);
    }
}
