using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Arrival over the valley, two almond-shaped blinks, and a grounded wake-up.</summary>
public class PrehistoireOpeningSequence : MonoBehaviour
{
    public float duration = 15f;
    static readonly Vector3[] Flight = {
        new Vector3(-15f, 9.5f, -43f), new Vector3(-8.5f, 6.6f, -33f),
        new Vector3(6f, 4.5f, -24f), new Vector3(2.2f, 2.3f, -15.5f),
        new Vector3(0f, 1.65f, -9.1f)
    };
    static readonly Vector3[] Looks = {
        new Vector3(0f, 2.6f, -29f), new Vector3(0f, 2.4f, -23f),
        new Vector3(0f, 2.2f, -13f), new Vector3(0f, 1.9f, -8f),
        new Vector3(0f, 1.65f, -4f)
    };
    const int Width = 512, Height = 256;
    readonly Texture2D[] masks = new Texture2D[21];
    Camera playerCamera;
    PrehistoirePlayerBootstrap input;
    RawImage vrImage;
    GameObject vrCanvas;
    float veil = 1f, opening = 1f;
    bool running;
    public bool IsRunning => running;
    public Camera SequenceCamera { get; private set; }

    IEnumerator Start()
    {
        yield return null;
        playerCamera = Camera.main;
        if (playerCamera == null) yield break;
        running = true;
        input = FindFirstObjectByType<PrehistoirePlayerBootstrap>();
        if (input != null) input.enabled = false;
        bool vr = Application.platform == RuntimePlatform.Android || UnityEngine.XR.XRSettings.isDeviceActive;
        if (vr)
        {
            // Never move the tracked head against the player in a headset.
            CreateVRMask();
            veil = 0f;
            yield return Wake(true);
            yield break;
        }
        var valley = PrehistoireValleyGameplay.Current;
        Vector3[] flight = Flight, looks = Looks;
        if (valley != null)
        {

            flight = new[] {
                new Vector3(-7.3f,4.7f,-48),new Vector3(-5.4f,3.8f,-43),
                new Vector3(-2.2f,2.4f,-37),new Vector3(-1.6f,1.9f,-31),
                new Vector3(1.3f,2.4f,-25),new Vector3(.35f,1.65f,-19),
                new Vector3(-.25f,1.65f,-13),new Vector3(.35f,1.72f,-7),
                new Vector3(.2f,1.68f,-1),new Vector3(-.5f,1.65f,2.4f)};
            looks = new[] {
                new Vector3(-4,2.8f,-42),new Vector3(-1,1.9f,-36),
                new Vector3(-4,1.2f,-31),new Vector3(-3.7f,1.4f,-28),
                new Vector3(0,1.8f,-18),new Vector3(0,1.6f,-13),
                new Vector3(.4f,1.7f,-7),new Vector3(0,1.7f,-1),
                new Vector3(.8f,1.45f,4),new Vector3(.4f,1.8f,7)};
        }
        var listener = playerCamera.GetComponent<AudioListener>();
        if (listener != null) listener.enabled = false;
        playerCamera.enabled = false;
        var rig = new GameObject("Caméra d'ouverture - vallée et grotte");
        rig.transform.SetParent(transform);
        var flyCamera = rig.AddComponent<Camera>();
        SequenceCamera = flyCamera;
        flyCamera.fieldOfView = 65f;
        flyCamera.nearClipPlane = .03f;
        rig.transform.position = flight[0];
        rig.transform.rotation = Quaternion.LookRotation(looks[0] - flight[0]);
        rig.AddComponent<AudioListener>();
        float elapsed = 0f;
        float travelTime = valley != null ? Mathf.Max(30f,duration) : duration;
        while (elapsed < travelTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(1f, travelTime));
            float phase = t * (flight.Length - 1);
            int segment = Mathf.Min(Mathf.FloorToInt(phase), flight.Length - 2);
            float u = phase - segment;
            rig.transform.position = Curve(flight,segment,u);
            Vector3 gaze = Curve(looks,segment,u);
            rig.transform.rotation = Quaternion.LookRotation(gaze - rig.transform.position);
            veil = t < .09f ? 1f - t / .09f : t > .97f ? (t - .97f) / .03f : 0f;
            yield return null;
        }
        veil = 1f;
        yield return new WaitForSeconds(.3f);
        flyCamera.enabled = false;
        SequenceCamera = null;
        rig.GetComponent<AudioListener>().enabled = false;
        Destroy(rig);
        playerCamera.enabled = true;
        if (listener != null) listener.enabled = true;
        veil = 0f;
        yield return Wake(false);
    }

    static Vector3 Curve(Vector3[] points,int i,float t)
    {
        Vector3 a=points[Mathf.Max(0,i-1)], b=points[i], c=points[i+1], d=points[Mathf.Min(points.Length-1,i+2)];
        return .5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);
    }

    IEnumerator Wake(bool vr)
    {
        var vrRig = vr ? playerCamera.GetComponentInParent<PrehistoireVRModeSelector>() : null;
        if (vrRig != null) vrRig.SetWakeLock(true);
        var eye = playerCamera.transform;
        Vector3 upright = eye.localPosition;
        Quaternion level = eye.localRotation;
        opening = 0f;
        float time = 0f;
        while (time < 4f)
        {
            time += Time.deltaTime;
            opening = time < .32f ? 0f :
                time < .72f ? Mathf.SmoothStep(0f, .37f, (time - .32f) / .4f) :
                time < 1.02f ? Mathf.SmoothStep(.37f, 0f, (time - .72f) / .3f) :
                time < 1.65f ? Mathf.SmoothStep(0f, .65f, (time - 1.02f) / .63f) :
                time < 1.88f ? Mathf.SmoothStep(.65f, .08f, (time - 1.65f) / .23f) :
                Mathf.SmoothStep(.08f, 1f, (time - 1.88f) / 2.12f);
            if (!vr)
            {
                float stand = Mathf.SmoothStep(0f, 1f, (time - 1.4f) / 2.5f);
                float sway = Mathf.Sin(stand * Mathf.PI * 2f) * .035f * (1f - stand);
                eye.localPosition = upright + new Vector3(sway, Mathf.Lerp(-.85f, 0f, stand), -.12f * (1f - stand));
                eye.localRotation = Quaternion.Slerp(level * Quaternion.Euler(-28f, 0f, -7f), level, stand);
            }
            if (vrImage != null)
            {
                vrImage.texture = EyeMask(opening);
                vrImage.enabled = opening < .99f;
            }
            yield return null;
        }
        if (!vr) { eye.localPosition = upright; eye.localRotation = level; }
        opening = 1f;
        running = false;
        if (input != null) input.enabled = true;
        if (vrCanvas != null) Destroy(vrCanvas);
        if (vrRig != null) vrRig.SetWakeLock(false);
    }

    Texture2D EyeMask(float amount)
    {
        int index = Mathf.Clamp(Mathf.RoundToInt(amount * 20f), 0, 20);
        if (masks[index] != null) return masks[index];
        var pixels = new Color32[Width * Height];
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            float u = (x + .5f) / Width, v = (y + .5f) / Height;
            float dx = Mathf.Min(Mathf.Abs(u - .265f), Mathf.Abs(u - .735f)) / .235f;
            float almond = Mathf.Pow(Mathf.Max(0f, 1f - dx * dx), .8f);
            float inside = .40f * (index / 20f) * almond - Mathf.Abs(v - .5f);
            float alpha = 1f - Mathf.SmoothStep(-.012f, .012f, inside);
            pixels[y * Width + x] = new Color32(5, 3, 3, (byte)(255f * alpha));
        }
        var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
        { name = "Paupières en amande " + index, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return masks[index] = texture;
    }

    void CreateVRMask()
    {
        vrCanvas = new GameObject("Paupières VR - caméra suivie", typeof(RectTransform), typeof(Canvas));
        vrCanvas.transform.SetParent(playerCamera.transform, false);
        vrCanvas.transform.localPosition = new Vector3(0f, 0f, .35f);
        vrCanvas.transform.localScale = Vector3.one * .001f;
        var canvas = vrCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = playerCamera;
        canvas.sortingOrder = 32000;
        vrCanvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1100f, 700f);
        var image = new GameObject("Ouverture des yeux", typeof(RectTransform), typeof(RawImage));
        image.transform.SetParent(vrCanvas.transform, false);
        vrImage = image.GetComponent<RawImage>();
        vrImage.rectTransform.anchorMin = Vector2.zero;
        vrImage.rectTransform.anchorMax = Vector2.one;
        vrImage.rectTransform.offsetMin = Vector2.zero;
        vrImage.rectTransform.offsetMax = Vector2.zero;
        vrImage.raycastTarget = false;
    }

    void OnGUI()
    {
        if (!running || Application.platform == RuntimePlatform.Android || UnityEngine.XR.XRSettings.isDeviceActive) return;
        var saved = GUI.color;
        if (veil > .001f)
        {
            GUI.color = new Color(.015f, .012f, .012f, veil);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }
        if (opening < .99f)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), EyeMask(opening));
        }
        GUI.color = saved;
    }

    void OnDestroy()
    {
        foreach (var mask in masks) if (mask != null) Destroy(mask);
    }
}
