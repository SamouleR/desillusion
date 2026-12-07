using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Phase 1 de la salle 3 : l'illusion. Tout est suggéré, rien n'est montré.
/// - La silhouette du vampire n'existe que du coin de l'œil : dès qu'on la regarde, elle s'efface,
///   puis réapparaît ailleurs quand on détourne le regard.
/// - Le drap se soulève comme une respiration, avec un râle et une vibration des manettes.
/// - La bougie vacille.
/// L'illusion s'arrête à la révélation.
/// </summary>
public class IllusionCrypte : MonoBehaviour
{
    [Header("Silhouette")]
    public Renderer silhouette;
    public Transform[] apparitions;
    public VueMicroscope microscope;
    [Tooltip("Angle (degrés) entre le regard et la silhouette pour qu'elle s'efface")] public float angleRegard = 14f;
    public float alphaMax = 0.3f;
    public Vector2 delaiReapparition = new Vector2(3f, 7f);

    [Header("Corps")]
    public Transform drap;
    public float gonflement = 0.9f;
    public float soulevement = 0.45f;
    public Vector2 delaiRale = new Vector2(8f, 14f);
    public AudioSource sonRale;

    [Header("Bougie")]
    public Light bougie;

    float alpha;
    float prochaineApparition;
    bool visible = true;
    float prochainRale;
    float rale;              // 0..1 pendant un râle
    Vector3 echelleDrap, posDrap;
    float intensiteBougie;
    Material matSil;
    bool active = true;

    void Start()
    {
        if (silhouette != null) matSil = silhouette.material;
        alpha = alphaMax;
        if (drap != null) { echelleDrap = drap.localScale; posDrap = drap.localPosition; }
        if (bougie != null) intensiteBougie = bougie.intensity;
        prochainRale = Time.time + 4f;
    }

    void OnEnable() => Carnet.EntreeAjoutee += SurCarnet;
    void OnDisable() => Carnet.EntreeAjoutee -= SurCarnet;

    void SurCarnet(string id)
    {
        if (id != "vampire_revelation") return;
        active = false;
        if (matSil != null) SetAlpha(alphaMax);   // la révélation fait sa propre dissolution
        if (silhouette != null) silhouette.gameObject.SetActive(true);
        if (drap != null) { drap.localScale = echelleDrap; drap.localPosition = posDrap; }
    }

    void Update()
    {
        if (bougie != null)
            bougie.intensity = intensiteBougie * (0.8f + 0.25f * Mathf.PerlinNoise(Time.time * 6f, 0f));
        if (!active) return;
        MettreAJourSilhouette();
        MettreAJourDrap();
    }

    void MettreAJourSilhouette()
    {
        var cam = Camera.main;
        if (cam == null || matSil == null) return;

        if (microscope != null && microscope.ObservationEnCours)
        {
            visible = false;
            alpha = 0f;
            prochaineApparition = Time.time + delaiReapparition.x;
            SetAlpha(0f);
            return;
        }

        Vector3 vers = silhouette.transform.position - cam.transform.position;
        bool regardee = Vector3.Angle(cam.transform.forward, vers) < angleRegard;

        if (visible && regardee)
        {
            visible = false;
            prochaineApparition = Time.time + Random.Range(delaiReapparition.x, delaiReapparition.y);
        }

        if (!visible && !regardee && Time.time >= prochaineApparition && alpha <= 0.01f)
        {
            // réapparaît à un autre endroit, hors du regard
            if (apparitions != null && apparitions.Length > 0)
            {
                for (int essai = 0; essai < 5; essai++)
                {
                    var p = apparitions[Random.Range(0, apparitions.Length)];
                    if (Vector3.Angle(cam.transform.forward, p.position - cam.transform.position) > 40f)
                    {
                        silhouette.transform.position = p.position;
                        break;
                    }
                }
            }
            visible = true;
        }

        float cible = visible ? alphaMax : 0f;
        float vitesse = visible ? 0.15f : 1.5f;           // apparaît lentement, s'efface vite
        alpha = Mathf.MoveTowards(alpha, cible, vitesse * Time.deltaTime);
        SetAlpha(alpha);
        silhouette.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-vers, Vector3.up));
    }

    void MettreAJourDrap()
    {
        if (drap == null) return;
        if (Time.time >= prochainRale)
        {
            prochainRale = Time.time + Random.Range(delaiRale.x, delaiRale.y);
            rale = 1f;
            if (sonRale != null) sonRale.Play();
            foreach (var m in FindObjectsByType<XRBaseInputInteractor>(FindObjectsSortMode.None))
                m.SendHapticImpulse(0.35f, 0.6f);
            Debug.Log("[Salle 3] Râle du corps");
        }
        rale = Mathf.MoveTowards(rale, 0f, Time.deltaTime / 2.5f);
        float souffle = Mathf.Sin((1f - rale) * Mathf.PI) * rale;   // monte puis redescend
        drap.localScale = new Vector3(echelleDrap.x, echelleDrap.y * (1f + souffle * gonflement), echelleDrap.z);
        drap.localPosition = posDrap + Vector3.up * (souffle * echelleDrap.y * soulevement);
    }

    void SetAlpha(float a)
    {
        var c = matSil.color;
        matSil.color = new Color(c.r, c.g, c.b, a);
    }
}
