using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Loupe du médecin (salle 3). Une vraie loupe : quand on la tient, une petite caméra filme
/// ce qu'il y a derrière le verre, grossi, et l'affiche sur le verre.
/// Les indices du corps sont sur le calque « Loupe » : invisibles à l'œil nu, visibles seulement à travers le verre.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class Loupe : MonoBehaviour
{
    public const string NomCalque = "Loupe";

    public Transform verre;
    [Tooltip("Matériau URP Unlit qui affiche l'image de la loupe")]
    public Material materiauImage;
    public float rayonVerre = 0.045f;
    public float grossissement = 3f;
    public int resolution = 512;
    [Tooltip("Verre du modèle 3D, caché quand l'image grossie s'affiche (sinon il la masque)")]
    public Renderer[] cacherQuandActif;

    XRGrabInteractable grab;
    Camera cam;
    LineRenderer anneau;
    float progresDemande, progresAffiche, flash;
    const int PointsAnneau = 48;
    RenderTexture rt;
    Transform image;
    int calque = -1;
    Camera camPrincipaleReglee;

    public static Loupe Instance { get; private set; }
    public bool EnMain => grab != null && grab.isSelected;
    public Vector3 PositionVerre => verre != null ? verre.position : transform.position;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        Instance = this;
        calque = LayerMask.NameToLayer(NomCalque);
        CreerCamera();
        CreerImage();
        CreerAnneau();
    }

    /// <summary>Anneau doré autour du verre : il se remplit pendant l'examen d'un signe, puis clignote quand c'est trouvé.</summary>
    void CreerAnneau()
    {
        var go = new GameObject("Anneau d'examen");
        go.transform.SetParent(transform, false);
        anneau = go.AddComponent<LineRenderer>();
        anneau.useWorldSpace = false;
        anneau.loop = false;
        anneau.positionCount = 0;
        anneau.widthMultiplier = 0.0035f;
        anneau.numCapVertices = 2;
        anneau.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        anneau.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        anneau.startColor = anneau.endColor = new Color(1f, 0.78f, 0.35f, 0.9f);
    }

    /// <summary>Appelé chaque image par un indice examiné (0 à 1). Le plus avancé gagne.</summary>
    public void Progression(float p) => progresDemande = Mathf.Max(progresDemande, p);

    /// <summary>Signe trouvé : l'anneau se ferme et clignote, la manette vibre.</summary>
    public void Confirmer()
    {
        flash = 1f;
        Vibrer(0.7f, 0.25f);
    }

    void MettreAJourAnneau(Quaternion rot, Vector3 centre)
    {
        progresAffiche = Mathf.MoveTowards(progresAffiche, progresDemande, Time.deltaTime * 4f);
        progresDemande = 0f;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.6f);
        float p = flash > 0f ? 1f : progresAffiche;
        int n = Mathf.CeilToInt(p * PointsAnneau);
        if (n < 2) { anneau.positionCount = 0; return; }
        anneau.transform.SetPositionAndRotation(centre, rot);
        float r = rayonVerre * (1.08f + 0.25f * flash);
        anneau.positionCount = n;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI / 2f - i * Mathf.PI * 2f / PointsAnneau;
            anneau.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
        }
        var c = Color.Lerp(new Color(1f, 0.78f, 0.35f, 0.85f), new Color(1f, 0.95f, 0.75f, 1f), flash);
        anneau.startColor = anneau.endColor = c;
        anneau.widthMultiplier = 0.0035f + 0.004f * flash;
    }

    void OnDestroy()
    {
        if (rt != null) rt.Release();
    }

    void CreerCamera()
    {
        rt = new RenderTexture(resolution, resolution, 16) { name = "Image loupe" };
        var go = new GameObject("Caméra loupe");
        go.transform.SetParent(transform, false);
        cam = go.AddComponent<Camera>();
        cam.targetTexture = rt;
        cam.stereoTargetEye = StereoTargetEyeMask.None;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.enabled = false;
    }

    void CreerImage()
    {
        var go = new GameObject("Image dans le verre");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = Disque(32);
        var r = go.AddComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (materiauImage != null)
        {
            var m = new Material(materiauImage);
            m.mainTexture = rt;
            r.sharedMaterial = m;
        }
        image = go.transform;
        image.localScale = Vector3.one * rayonVerre * 2f;
        go.SetActive(false);
    }

    void LateUpdate()
    {
        MasquerIndicesPourLesYeux();
        var oeil = Camera.main;
        bool actif = EnMain && oeil != null && materiauImage != null;
        if (cam.enabled != actif) cam.enabled = actif;
        if (image.gameObject.activeSelf != actif)
        {
            image.gameObject.SetActive(actif);
            if (cacherQuandActif != null) foreach (var r in cacherQuandActif) if (r != null) r.enabled = !actif;
        }
        if (!actif) { if (anneau != null) anneau.positionCount = 0; progresDemande = 0f; progresAffiche = 0f; return; }

        // La caméra regarde dans l'axe œil -> verre, comme une vraie loupe
        Vector3 centre = PositionVerre;
        Vector3 dir = centre - oeil.transform.position;
        float d = Mathf.Max(dir.magnitude, 0.05f);
        dir.Normalize();
        Vector3 haut = Vector3.ProjectOnPlane(oeil.transform.up, dir);
        if (haut.sqrMagnitude < 0.001f) haut = Vector3.up;
        var rot = Quaternion.LookRotation(dir, haut);

        cam.transform.SetPositionAndRotation(centre, rot);
        float angleVerre = 2f * Mathf.Atan(rayonVerre / d) * Mathf.Rad2Deg;
        cam.fieldOfView = Mathf.Clamp(angleVerre / grossissement, 2f, 40f);

        image.SetPositionAndRotation(centre - dir * 0.013f, rot); // devant le verre bombé du modèle
        MettreAJourAnneau(rot, centre - dir * 0.014f);
    }

    /// <summary>La caméra du joueur ne voit pas le calque « Loupe ».</summary>
    void MasquerIndicesPourLesYeux()
    {
        var oeil = Camera.main;
        if (calque < 0 || oeil == null || oeil == camPrincipaleReglee) return;
        oeil.cullingMask &= ~(1 << calque);
        camPrincipaleReglee = oeil;
    }

    /// <summary>
    /// Vrai si le point est derrière le verre, assez près, dans un cône assez large autour de l'axe œil -> verre.
    /// Volontairement tolérant : on n'a pas besoin de viser au millimètre, ni en casque ni au simulateur.
    /// </summary>
    public bool Voit(Vector3 point, float distanceMax = 0.45f, float angleMax = 22f)
    {
        if (!cam.enabled) return false;
        Vector3 axe = cam.transform.forward;
        Vector3 versPoint = point - PositionVerre;
        float d = versPoint.magnitude;
        if (d > distanceMax || d < 0.005f) return false;
        // Tout près du verre, le cône s'élargit (on « colle » la loupe au signe)
        float tolerance = angleMax + Mathf.Lerp(18f, 0f, Mathf.InverseLerp(0.04f, 0.2f, d));
        return Vector3.Angle(axe, versPoint) <= tolerance;
    }

    public void Vibrer(float force = 0.5f, float duree = 0.15f)
    {
        if (grab != null && grab.firstInteractorSelecting is XRBaseInputInteractor main)
            main.SendHapticImpulse(force, duree);
    }

    /// <summary>Disque de rayon 0.5, visible des deux côtés, UV 0..1.</summary>
    static Mesh Disque(int segments)
    {
        var v = new Vector3[segments + 1];
        var uv = new Vector2[segments + 1];
        v[0] = Vector3.zero; uv[0] = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            float x = Mathf.Cos(a) * 0.5f, y = Mathf.Sin(a) * 0.5f;
            v[i + 1] = new Vector3(x, y, 0);
            uv[i + 1] = new Vector2(0.5f + x, 0.5f + y);
        }
        var t = new int[segments * 6];
        for (int i = 0; i < segments; i++)
        {
            int a = i + 1, b = (i + 1) % segments + 1;
            t[i * 6] = 0; t[i * 6 + 1] = a; t[i * 6 + 2] = b;
            t[i * 6 + 3] = 0; t[i * 6 + 4] = b; t[i * 6 + 5] = a;
        }
        var m = new Mesh { name = "Disque loupe", vertices = v, uv = uv, triangles = t };
        m.RecalculateBounds();
        return m;
    }
}
