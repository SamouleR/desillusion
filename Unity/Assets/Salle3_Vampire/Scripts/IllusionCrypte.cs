using System.Collections;
using UnityEngine;

/// <summary>Joue les deux apparitions aux moments où l’enquête change de sens.</summary>
public class IllusionCrypte : MonoBehaviour
{
    public Transform ancrageEsprit;
    public MeshRenderer esprit;
    public AudioSource froissement;
    public VueMicroscope microscope;
    public Light bougie;
    [Tooltip("Décoche cette option pour des apparitions immobiles avec les mêmes fondus.")]
    public bool glissement = true;

    static readonly Vector3 Fenetre = new Vector3(0.25f, 0.20f, 1.385f);
    static readonly Vector3 TeteCercueil = new Vector3(-0.88f, 0.15f, 1.35f);
    static readonly int Opacite = Shader.PropertyToID("_Opacite");
    static readonly int Dissolution = Shader.PropertyToID("_Dissolution");

    MaterialPropertyBlock propriete;
    Coroutine premiere;
    bool corpsExamine;
    bool conclu;
    float intensiteBougie;

    void Awake()
    {
        propriete = new MaterialPropertyBlock();
        if (esprit != null) esprit.enabled = false;
        if (bougie != null) intensiteBougie = bougie.intensity;
    }

    void OnEnable() => Carnet.EntreeAjoutee += SurCarnet;

    void OnDisable()
    {
        Carnet.EntreeAjoutee -= SurCarnet;
        ArreterPremiere();
        if (bougie != null) bougie.intensity = intensiteBougie;
    }

    void SurCarnet(string id)
    {
        if (id != "vampire_corps_examine" || corpsExamine || conclu || esprit == null) return;
        corpsExamine = true;
        premiere = StartCoroutine(Jouer(false));
    }

    void Update()
    {
        if (bougie != null)
            bougie.intensity = intensiteBougie * LumiereProgression.Facteur * (0.8f + 0.25f * Mathf.PerlinNoise(Time.time * 6f, 0f));
    }

    public IEnumerator Dissoudre()
    {
        if (conclu) yield break;
        conclu = true;
        ArreterPremiere();
        if (esprit != null) yield return Jouer(true);
    }

    void ArreterPremiere()
    {
        if (premiere != null) StopCoroutine(premiere);
        premiere = null;
        if (esprit != null) esprit.enabled = false;
        if (froissement != null) froissement.Stop();
    }

    IEnumerator Jouer(bool finale)
    {
        float debut = Time.time;
        // La première scène laisse le dernier indice de la loupe apparaître avant de demander le regard.
        if (!finale)
        {
            yield return new WaitForSeconds(0.65f);
            while (DansLeMicroscope() && Time.time - debut < 6f) yield return null;
            if (DansLeMicroscope()) { premiere = null; yield break; }
        }

        Vector3 ancrage = finale ? TeteCercueil : Fenetre;
        AppliquerPose(finale, 0f);
        if (froissement != null)
        {
            froissement.transform.localPosition = ancrage + Vector3.up * 1.18f;
            froissement.pitch = finale ? 0.82f : 1f;
            froissement.volume = finale ? 0.25f : 0.38f;
            froissement.Play();
        }

        // Le son vient du lieu de l’apparition. Le joueur a le temps de s’y tourner librement.
        debut = Time.time;
        float attenteMax = finale ? 2.2f : 3.8f;
        while (Time.time - debut < attenteMax && (Time.time - debut < 0.35f || !DansLeChamp(ancrage)))
            yield return null;

        debut = Time.time;
        esprit.enabled = true;
        Debug.Log(finale ? "[Salle 3] Esprit : adieu près du cercueil." : "[Salle 3] Esprit : présence sous la fenêtre.");
        while (Time.time - debut < Duree(finale) && (finale || !DansLeMicroscope()))
        {
            AppliquerPose(finale, Time.time - debut);
            yield return null;
        }
        esprit.enabled = false;
        if (!finale) premiere = null;
    }

    bool DansLeMicroscope() => microscope != null && microscope.ObservationEnCours;

    bool DansLeChamp(Vector3 ancrage)
    {
        var camera = Camera.main;
        if (camera == null) return false;
        Vector3 point = camera.WorldToViewportPoint(transform.TransformPoint(ancrage + Vector3.up * 1.2f));
        return point.z > 0.2f && point.x > 0.05f && point.x < 0.95f && point.y > 0.12f && point.y < 0.93f;
    }

    static float Duree(bool finale) => finale ? 3.7f : 4.1f;

    /// <summary>Échantillonne la pose et le fondu, en jeu et pour les captures de la salle.</summary>
    public void AppliquerPose(bool finale, float secondes)
    {
        if (esprit == null) return;
        float duree = Duree(finale);
        float t = Mathf.Clamp01(secondes / duree);
        float arrivee = 1f - Mathf.Pow(1f - Mathf.Clamp01(secondes / (finale ? 0.82f : 1.05f)), 3f);
        float depart = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(duree - (finale ? 1.75f : 1.18f), duree, secondes));
        float avance = glissement ? Mathf.SmoothStep(0f, 1f, t) : 0f;
        Vector3 ancrage = finale ? TeteCercueil : Fenetre;
        Vector3 deplacement = finale ? new Vector3(0.12f, 0.065f, 0.015f) : new Vector3(-0.47f, 0.025f, -0.035f);
        ancrageEsprit.localPosition = ancrage + deplacement * avance;
        ancrageEsprit.localRotation = Quaternion.Euler(0f, finale ? 148f + avance * 16f : 113f + avance * 46f, 0f);

        propriete ??= new MaterialPropertyBlock();
        propriete.SetFloat(Opacite, (finale ? 0.95f : 0.85f) * arrivee * (1f - depart));
        propriete.SetFloat(Dissolution, 0.76f * (1f - arrivee) + 1.04f * depart);
        esprit.SetPropertyBlock(propriete);
    }
}
