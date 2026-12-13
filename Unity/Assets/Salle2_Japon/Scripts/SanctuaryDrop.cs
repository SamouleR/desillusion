using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Reserve items stay kinematic only until first use. Run after XRI has
// restored the pre-grab rigidbody flags, before the next physics step.
[DefaultExecutionOrder(500)]
public sealed class SanctuaryDrop : MonoBehaviour
{
    private XRGrabInteractable grip;
    private Rigidbody body;
    private bool pending;
    public static SanctuaryDrop Setup(XRGrabInteractable item,float mass)
    {
        var drop=item.gameObject.AddComponent<SanctuaryDrop>();
        drop.grip=item;
        drop.body=item.GetComponent<Rigidbody>();
        drop.body.mass=mass;
        drop.body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        drop.body.maxDepenetrationVelocity=1.5f;
        drop.body.interpolation=RigidbodyInterpolation.Interpolate;
        item.retainTransformParent=false;
        item.throwOnDetach=false;
        item.selectEntered.AddListener(_=>drop.pending=false);
        item.selectExited.AddListener(_=>drop.pending=true);
        return drop;
    }
    public void Anchor()
    {
        pending=false;
        enabled=false;
        body.useGravity=false;
        body.isKinematic=true;
    }
    public void Fall()
    {
        pending=false;
        if(!enabled || grip.isSelected)return;
        transform.SetParent(null,true);
        body.isKinematic=false;
        body.useGravity=true;
        body.WakeUp();
    }
    private void LateUpdate()
    {
        if(pending)Fall();
    }
}
