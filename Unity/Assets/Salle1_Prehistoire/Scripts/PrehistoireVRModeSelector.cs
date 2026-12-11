using UnityEngine;
using UnityEngine.XR;

/// <summary>Uses the XRI rig in a headset and lets the desktop fallback spawn otherwise.</summary>
[DefaultExecutionOrder(-500)]
public sealed class PrehistoireVRModeSelector : MonoBehaviour
{
    readonly System.Collections.Generic.List<Behaviour> pausedMovement = new System.Collections.Generic.List<Behaviour>();

    void Awake()
    {
        bool headset = Application.platform == RuntimePlatform.Android || XRSettings.isDeviceActive;
        if (!headset) gameObject.SetActive(false);
    }

    public void SetWakeLock(bool locked)
    {
        if (locked)
        {
            if (pausedMovement.Count != 0) return;
            foreach (var behaviour in GetComponentsInChildren<Behaviour>(true))
            {
                string type = behaviour.GetType().Name;
                if (!behaviour.enabled || !(type.Contains("MoveProvider") ||
                    type.Contains("TurnProvider") || type.Contains("TeleportationProvider") ||
                    type.Contains("ClimbProvider"))) continue;
                behaviour.enabled = false;
                pausedMovement.Add(behaviour);
            }
            return;
        }
        foreach (var behaviour in pausedMovement)
            if (behaviour != null) behaviour.enabled = true;
        pausedMovement.Clear();
    }
}
