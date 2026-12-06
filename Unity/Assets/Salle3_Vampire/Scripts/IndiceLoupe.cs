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
    public float distance = 0.35f;
    public float dureeExamen = 1f;

    public bool Trouve { get; private set; }
    public static event Action<IndiceLoupe> SigneTrouve;

    float temps;
    TextMeshPro texte;

    void Start()
    {
        var go = new GameObject("Texte indice");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0, 0.2f, 0);
        texte = go.AddComponent<TextMeshPro>();
        texte.text = phrase;
        texte.fontSize = 0.6f;
        texte.alignment = TextAlignmentOptions.Center;
        texte.rectTransform.sizeDelta = new Vector2(0.8f, 0.2f);
        texte.color = new Color(1f, 0.9f, 0.7f);
        go.SetActive(false);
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
            if (temps >= dureeExamen) Decouvrir(loupe);
        }
        else temps = 0;
    }

    void Decouvrir(Loupe loupe)
    {
        Trouve = true;
        Carnet.Ajouter(idCarnet);
        loupe.Vibrer();
        if (texte != null) texte.gameObject.SetActive(true);
        if (detail != null)
            foreach (var t in detail.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        Debug.Log($"[Salle 3] Signe trouvé : {phrase}");
        SigneTrouve?.Invoke(this);
    }

    void TournerTexteVersJoueur()
    {
        if (texte == null || Camera.main == null) return;
        var t = texte.transform;
        t.rotation = Quaternion.LookRotation(t.position - Camera.main.transform.position);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Trouve ? Color.green : new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, 0.03f);
    }
}
