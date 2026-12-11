using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Fallback joueur desktop : garantit qu'on peut lancer la salle même sans XR Origin.</summary>
public class PrehistoirePlayerBootstrap : MonoBehaviour
{
    CharacterController controller;
    Transform playerRoot;
    Transform view;
    float pitch;
    float fallSpeed;
    public float speed = 2.2f;

    void Awake()
    {
        bool headset = Application.platform == RuntimePlatform.Android || UnityEngine.XR.XRSettings.isDeviceActive;
        var valley = PrehistoireValleyGameplay.Current;
        Vector3 spawn = valley != null ? valley.spawn : new Vector3(0f, .05f, -3.4f);
        var savedRig = GameObject.Find("Joueur VR - Quest 3") ?? GameObject.Find("Joueur VR");
        if (savedRig != null)
        {
            if (!headset) savedRig.SetActive(false);
            else
            {
                if (savedRig.GetComponent<PrehistoireVRModeSelector>() == null)
                    savedRig.AddComponent<PrehistoireVRModeSelector>();
                if (savedRig.GetComponent<PrehistoireVRInteraction>() == null)
                    savedRig.AddComponent<PrehistoireVRInteraction>();
                if (valley != null) savedRig.transform.position = spawn;
                foreach (var behaviour in savedRig.GetComponentsInChildren<Behaviour>(true))
                    if (behaviour.GetType().Name == "ContinuousMoveProvider") behaviour.enabled = true;
            }
        }
        if (headset && Camera.main == null)
        {
            // A runtime fallback keeps existing builds playable even before the
            // editor has saved the XR Origin instance into the scene.
            var prefab = Resources.Load<GameObject>("Prehistoire/XROriginSalle1");
            if (prefab != null)
            {
                var rig = Instantiate(prefab);
                rig.name = "Joueur VR - Quest 3";
                rig.transform.position = spawn;
                rig.AddComponent<PrehistoireVRModeSelector>();
                rig.AddComponent<PrehistoireVRInteraction>();
            }
        }
        var existing = Camera.main;
        if (existing != null)
        {
            view = existing.transform;
            controller = existing.GetComponentInParent<CharacterController>();
            playerRoot = controller != null ? controller.transform : existing.transform;
            return;
        }
        var player = new GameObject("Joueur desktop - exploration de la caverne");
        player.transform.position = spawn;
        controller = player.AddComponent<CharacterController>();
        playerRoot = player.transform;
        controller.height = 1.7f; controller.radius = .28f; controller.center = new Vector3(0f, .85f, 0f);
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform);
        cameraObject.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        cameraObject.transform.localRotation = Quaternion.identity;
        var cam = cameraObject.AddComponent<Camera>(); cam.fieldOfView = 78f; cam.nearClipPlane = .03f;
        cameraObject.AddComponent<AudioListener>();
        view = cameraObject.transform;
    }

    void Update()
    {
        // The Starter Assets XR Origin owns headset movement and gravity.
        if (Application.platform == RuntimePlatform.Android || UnityEngine.XR.XRSettings.isDeviceActive)
            return;
        if (controller == null || view == null) return;
        Vector3 input = Vector3.zero;
        float movementSpeed = PrehistoireValleyGameplay.Current != null ? Mathf.Max(speed, 3.2f) : speed;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if ((Keyboard.current.wKey.isPressed || Keyboard.current.zKey.isPressed)) input += Vector3.forward;
            if (Keyboard.current.sKey.isPressed) input += Vector3.back;
            if ((Keyboard.current.aKey.isPressed || Keyboard.current.qKey.isPressed)) input += Vector3.left;
            if (Keyboard.current.dKey.isPressed) input += Vector3.right;
            if (Keyboard.current.leftShiftKey.isPressed) movementSpeed *= 1.55f;
        }
#endif
        Vector3 move = playerRoot.TransformDirection(input.normalized) * movementSpeed;
        fallSpeed = controller.isGrounded ? -.5f : Mathf.Max(-12f, fallSpeed - 12f * Time.deltaTime);
        move.y = fallSpeed;
        controller.Move(move * Time.deltaTime);
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (Physics.Raycast(view.position, view.forward, out var hit, 3f))
            {
                var pickup = hit.collider.GetComponentInParent<ScenarioPickup>();
                if (pickup != null) pickup.Collect();
                var stone = hit.collider.GetComponentInParent<PierreRituel>();
                if (stone != null) stone.rituel?.Toucher(stone.index);
                var hearth = hit.collider.GetComponentInParent<ScenarioHearth>();
                if (hearth != null) hearth.Prepare();
            }
            Cursor.lockState = CursorLockMode.Locked;
        }
        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = Mouse.current.delta.ReadValue() * .08f;
            playerRoot.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -75f, 75f);
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.None;
#endif
    }
}
