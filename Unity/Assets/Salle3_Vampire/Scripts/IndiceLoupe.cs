using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Zone du corps à examiner à la loupe (salle 3).
/// Le joueur garde le verre de la loupe près de la zone pendant « dureeExamen » secondes :
/// le signe est noté dans le carnet et une courte phrase apparaît.
/// </summary>
public class IndiceLoupe : MonoBehaviour
{
    [Tooltip("Identifiant ajouté au carnet, ex. vampire_signe_bouche")]
    public string idCarnet;

    [Tooltip("Phrase courte affichée quand le signe est trouvé")]
    public string phrase = "Du sang à la bouche ?";

    public float distance = 0.18f;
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

        if (Vector3.Distance(loupe.PositionVerre, transform.position) <= distance)
        {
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
        Gizmos.DrawWireSphere(transform.position, distance);
    }
}
