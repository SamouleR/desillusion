using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Handle motion is measured along the fixed cabinet rail in world space.
// Never use the ray hit point on the moving drawer as the reference frame.
public sealed class SanctuaryDrawer : MonoBehaviour
{
    public Vector3 travel;
    public Collider[] pulls;
    public float Fraction {get; private set;}
    private Transform hand;
    private Vector3 closed, direction, start;
    private float initial;
    private XRSimpleInteractable grip;

    private void Awake()
    {
        closed=transform.localPosition;
        direction=transform.parent.TransformVector(travel);
        grip=pulls[0].gameObject.AddComponent<XRSimpleInteractable>();
        grip.enabled=false;
        grip.colliders.Clear();
        foreach(var c in pulls) grip.colliders.Add(c);
        grip.selectEntered.AddListener(a=>{
            hand=a.interactorObject.transform;
            start=hand.position;
            initial=Fraction;
        });
        grip.selectExited.AddListener(_=>hand=null);
        grip.enabled=true;
    }

    private void Update()
    {
        if(!hand || !grip.isSelected) return;
        Fraction=Mathf.Clamp01(initial+Vector3.Dot(hand.position-start,direction)/direction.sqrMagnitude);
        transform.localPosition=closed+travel*Fraction;
    }
}
