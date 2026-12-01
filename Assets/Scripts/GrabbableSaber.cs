using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(SliceObject))]
public class GrabbableSaber : XRGrabInteractable
{
    SliceObject blade;
    Transform rack;
    Pose restPose;

    protected override void Awake()
    {
        base.Awake();
        rack = transform.parent;
        restPose = new Pose(transform.localPosition, transform.localRotation);
        blade = GetComponent<SliceObject>();
        blade.enabled = false;
    }

    protected override void Grab()
    {
        base.Grab();
        blade.velocityEstimator.BeginEstimatingVelocity();
        blade.enabled = true;
    }

    protected override void Drop()
    {
        blade.enabled = false;
        blade.velocityEstimator.FinishEstimatingVelocity();
        base.Drop();
        if (rack && transform.parent == rack)
            transform.SetLocalPositionAndRotation(restPose.position, restPose.rotation);
    }
}
