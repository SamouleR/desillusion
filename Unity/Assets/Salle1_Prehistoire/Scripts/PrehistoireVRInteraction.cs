using UnityEngine;
using UnityEngine.XR;

/// <summary>Trigger interactions from either Quest controller without requiring UI text.</summary>
public sealed class PrehistoireVRInteraction : MonoBehaviour
{
    Transform leftHand;
    Transform rightHand;
    bool leftPressed;
    bool rightPressed;
    public float reach = 3.2f;

    void OnEnable()
    {
        foreach (var child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Left Controller") leftHand = child;
            if (child.name == "Right Controller") rightHand = child;
        }
    }

    void Update()
    {
        TryHand(XRNode.LeftHand, leftHand, ref leftPressed);
        TryHand(XRNode.RightHand, rightHand, ref rightPressed);
    }

    void TryHand(XRNode node, Transform hand, ref bool wasPressed)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        bool pressed = device.isValid &&
            device.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger;
        if (pressed && !wasPressed && hand != null) Activate(hand);
        wasPressed = pressed;
    }

    void Activate(Transform hand)
    {
        // Nearby objects take priority over a ray that can miss small pieces of flint.
        var near = Physics.OverlapSphere(hand.position, .22f, ~0, QueryTriggerInteraction.Collide);
        foreach (var hit in near)
            if (Use(hit)) return;
        var hits = Physics.RaycastAll(hand.position, hand.forward, reach, ~0,
            QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
            if (Use(hit.collider)) return;
    }

    static bool Use(Collider collider)
    {
        if (collider == null) return false;
        var pickup = collider.GetComponentInParent<ScenarioPickup>();
        if (pickup != null) { pickup.Collect(); return true; }
        var stone = collider.GetComponentInParent<PierreRituel>();
        if (stone != null) { stone.rituel?.Toucher(stone.index); return true; }
        var hearth = collider.GetComponentInParent<ScenarioHearth>();
        if (hearth != null) { hearth.Prepare(); return true; }
        return false;
    }
}
