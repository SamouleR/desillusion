using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class SanctuaryMallet : MonoBehaviour
{
    public Transform head;
    public CapsuleCollider bell;
    public XRGrabInteractable grip;
    private Vector3 previous;
    private float cooldown;
    private bool swinging, separated;
    public System.Action Hit;

    private void Awake()
    {
        grip.attachTransform.localRotation=Quaternion.Euler(-22f,0,0);
        SanctuaryDrop.Setup(grip,.55f);
        grip.selectEntered.AddListener(_=>swinging=false);
    }

    private void LateUpdate()
    {
        if(!grip.isSelected)return;
        Vector3 p=head.position;
        if(!swinging){previous=p;swinging=true;separated=false;}
        float distance=Vector3.Distance(bell.ClosestPoint(p),p);
        Vector3 delta=p-previous;
        float length=delta.magnitude;
        bool hit=distance<.054f;
        if(!hit && length>.01f && length<.45f)
            hit=bell.Raycast(new Ray(previous,delta),out _,length);
        if(separated && hit && Time.time>=cooldown && length>.10f*Time.deltaTime)
        {
            cooldown=Time.time+.55f;
            separated=false;
            Hit?.Invoke();
        }
        if(distance>.095f)separated=true;
        previous=p;
    }
}
