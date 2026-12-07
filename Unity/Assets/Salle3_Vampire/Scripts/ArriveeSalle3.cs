using System.Collections;
using UnityEngine;

/// <summary>
/// Arrivée dans la salle 3 : l'écran part du noir (la salle de Jayson finit dans le noir),
/// la crypte apparaît doucement, puis quelques phrases posent la situation.
/// L'aide ne démarre qu'après l'intro.
/// </summary>
public class ArriveeSalle3 : MonoBehaviour
{
    public float noirAuDebut = 1f;
    public float dureeFondu = 3f;
    [TextArea] public string[] phrases =
    {
        "Nouvelle-Angleterre, hiver 1892.",
        "Dans cette famille, trois personnes sont mortes.\nLe frère tousse à son tour.",
        "Le village accuse la dernière enterrée.\nOn a ouvert sa tombe.",
    };
    public float dureeParPhrase = 6.5f;
    [Tooltip("Après l'intro : la mission et les boutons (texte seul, sans voix)")]
    [TextArea] public string[] consignes =
    {
        "Ta mission : comprendre ce qui a vraiment tué Mercy.\nPrends d'abord la torche, au mur.",
        "Bouton X : ton carnet.\nBouton B ou Y : un indice si tu bloques.",
    };
    [Tooltip("Voix ou son d'intro, facultatif")]
    public AudioSource sonIntro;
    public AudioSource narrateur;
    public AudioClip[] voixPhrases;
    public AideSalle3 aide;

    Material matNoir;

    IEnumerator Start()
    {
        if (aide != null) aide.actif = false;

        Camera cam = null;
        while ((cam = Camera.main) == null) yield return null;

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Fondu d'arrivée";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0, 0, cam.nearClipPlane + 0.03f);
        quad.transform.localScale = Vector3.one * 0.6f;
        matNoir = new Material(Shader.Find("Sprites/Default")) { color = Color.black, renderQueue = 4001 };
        quad.GetComponent<Renderer>().sharedMaterial = matNoir;

        if (sonIntro != null) sonIntro.Play();
        yield return new WaitForSeconds(noirAuDebut);
        for (float t = 0; t < dureeFondu; t += Time.deltaTime)
        {
            matNoir.color = new Color(0, 0, 0, 1f - t / dureeFondu);
            yield return null;
        }
        Destroy(quad);

        for (int i = 0; i < phrases.Length; i++)
        {
            string p = phrases[i];
            if (string.IsNullOrEmpty(p)) continue;
            var clip = voixPhrases != null && i < voixPhrases.Length ? voixPhrases[i] : null;
            if (narrateur == null || clip == null)
            {
                TexteDevantJoueur.Afficher(p, dureeParPhrase - 1.3f);
                yield return new WaitForSeconds(dureeParPhrase);
                continue;
            }

            float duree = Mathf.Max(3.2f, clip.length + 1.25f);
            TexteDevantJoueur.Afficher(p, duree - 0.8f, animer: false);
            narrateur.clip = clip;
            narrateur.Play();
            yield return new WaitForSeconds(duree);
        }

        foreach (var c in consignes)
        {
            if (string.IsNullOrEmpty(c)) continue;
            TexteDevantJoueur.Afficher(c, 4.5f, new Color(1f, 0.92f, 0.75f));
            yield return new WaitForSeconds(4.5f + c.Length / 45f + 0.6f);
        }

        if (aide != null) aide.actif = true;
    }

    void OnDestroy()
    {
        if (matNoir != null) Destroy(matNoir);
    }
}
