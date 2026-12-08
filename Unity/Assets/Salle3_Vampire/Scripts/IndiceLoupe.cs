using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Zone du corps à examiner à la loupe (salle 3).
/// Le détail (« detail ») est sur le calque « Loupe » : on ne le voit qu'à travers le verre.
/// Le joueur le garde au centre de la loupe pendant « dureeExamen » secondes :
/// le signe est noté dans le carnet, le détail devient visible à l'œil nu et une courte phrase apparaît.
/// </summary>
public class IndiceLoupe : MonoBehaviour
{
    [Tooltip("Identifiant ajouté au carnet, ex. vampire_signe_bouche")]
    public string idCarnet;

    [Tooltip("Phrase courte affichée quand le signe est trouvé")]
    public string phrase = "Du sang à la bouche ?";

    [Tooltip("Petits objets du signe, sur le calque Loupe")]
    public GameObject detail;
    public float distance = 0.45f;
    public float dureeExamen = 0.9f;
    [Tooltip("Son joué quand le signe est trouvé, facultatif")] public AudioClip sonTrouve;

    public bool Trouve { get; private set; }
    public static event Action<IndiceLoupe> SigneTrouve;

    float temps;
    Parchemin texte;

    void Start()
    {
        texte = Parchemin.Creer(transform, new Vector3(0, 0.22f, 0), phrase, 0.4f, 0.36f);
    }

    void Update()
    {
        if (Trouve) { TournerTexteVersJoueur(); return; }
        var loupe = Loupe.Instance;
        if (loupe == null || !loupe.EnMain) { temps = 0; return; }

        if (loupe.Voit(transform.position, distance))
        {
            if (temps == 0f) loupe.Vibrer(0.15f, 0.05f);
            temps += Time.deltaTime;
            loupe.Progression(temps / dureeExamen);
            if (temps >= dureeExamen) Decouvrir(loupe);
        }
        else temps = Mathf.Max(0f, temps - Time.deltaTime * 0.5f); // on ne repart pas de zéro au moindre tremblement
    }

    void Decouvrir(Loupe loupe)
    {
        Trouve = true;
        Carnet.Ajouter(idCarnet);
        loupe.Confirmer();
        if (sonTrouve != null) AudioSource.PlayClipAtPoint(sonTrouve, transform.position, 0.6f);
        StartCoroutine(Pulsation());
        if (texte != null) texte.Montrer();
        if (detail != null)
            foreach (var t in detail.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        Debug.Log($"[Salle 3] Signe trouvé : {phrase}");
        SigneTrouve?.Invoke(this);
    }

    /// <summary>Le signe devient visible à l'œil nu avec une courte pulsation de lumière chaude.</summary>
    System.Collections.IEnumerator Pulsation()
    {
        var go = new GameObject("Pulsation du signe");
        go.transform.SetParent(transform, false);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.72f, 0.45f);
        l.range = 0.35f;
        l.shadows = LightShadows.None;
        for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
        {
            l.intensity = Mathf.Sin(t * Mathf.PI) * 1.2f;
            yield return null;
        }
        Destroy(go);
    }

    void TournerTexteVersJoueur()
    {
        if (texte != null) texte.FaireFaceAuJoueur();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Trouve ? Color.green : new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, 0.03f);
    }
}
