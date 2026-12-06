using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Phases 4 et sortie de la salle 3.
/// - Quand les bacilles ont été vus : les cartes d'explication apparaissent.
/// - Quand les 3 cartes sont justes : la silhouette du vampire se dissout, le corps devient une planche,
///   la voix du père change (texte pour l'instant), la salle est terminée.
/// - Puis des particules bleues entourent le joueur et la salle 4 se charge.
/// </summary>
public class RevelationCrypte : MonoBehaviour
{
    public GameObject cartes;
    public SocketCarte[] emplacements;
    public Renderer silhouette;
    public Renderer corps;
    public Color couleurPlanche = new Color(0.93f, 0.88f, 0.75f);
    public Transform positionPhrase;
    public string phraseFinale = "« Ce n'est pas elle...\nc'est en nous. »";
    public string sceneSuivante = "Salle4_Futur";
    public float attenteAvantSortie = 6f;

    bool revele;

    void Awake()
    {
        if (cartes != null) cartes.SetActive(false);
    }

    void OnEnable()
    {
        Carnet.EntreeAjoutee += SurCarnet;
        SocketCarte.CarteJuste += SurCarte;
    }

    void OnDisable()
    {
        Carnet.EntreeAjoutee -= SurCarnet;
        SocketCarte.CarteJuste -= SurCarte;
    }

    void SurCarnet(string id)
    {
        if (id == "vampire_bacilles_vus" && cartes != null) cartes.SetActive(true);
    }

    void SurCarte(SocketCarte _)
    {
        if (revele) return;
        foreach (var e in emplacements) if (e == null || !e.Juste) return;
        revele = true;
        StartCoroutine(Reveler());
    }

    IEnumerator Reveler()
    {
        Debug.Log("[Salle 3] Révélation : ce n'est pas un vampire, c'est la tuberculose.");
        Carnet.Ajouter("vampire_revelation");

        // la silhouette se dissout
        if (silhouette != null)
        {
            var m = silhouette.material;
            Color c = m.color;
            for (float t = 0; t < 2f; t += Time.deltaTime)
            {
                m.color = new Color(c.r, c.g, c.b, Mathf.Lerp(c.a, 0f, t / 2f));
                silhouette.transform.localScale *= 1f + Time.deltaTime * 0.3f;
                yield return null;
            }
            silhouette.gameObject.SetActive(false);
        }

        // le corps devient une planche anatomique (greybox : changement de couleur)
        if (corps != null)
        {
            var bloc = new MaterialPropertyBlock();
            corps.GetPropertyBlock(bloc);
            bloc.SetColor("_BaseColor", couleurPlanche);
            bloc.SetColor("_Color", couleurPlanche);
            corps.SetPropertyBlock(bloc);
        }

        // la voix du père change (texte en attendant l'enregistrement)
        if (positionPhrase != null)
        {
            var go = new GameObject("Phrase du père");
            go.transform.position = positionPhrase.position;
            var txt = go.AddComponent<TextMeshPro>();
            txt.text = phraseFinale;
            txt.fontSize = 0.8f;
            txt.alignment = TextAlignmentOptions.Center;
            txt.rectTransform.sizeDelta = new Vector2(1.6f, 0.5f);
            txt.color = new Color(0.85f, 0.92f, 1f);
            if (Camera.main != null)
                go.transform.rotation = Quaternion.LookRotation(go.transform.position - Camera.main.transform.position);
        }

        var salle = FindFirstObjectByType<Salle>();
        if (salle != null) salle.Terminer();

        yield return new WaitForSeconds(attenteAvantSortie);

        // sortie : particules bleues autour du joueur, puis salle 4
        if (Camera.main != null) CreerParticules(Camera.main.transform.position);
        yield return new WaitForSeconds(3f);
        if (!string.IsNullOrEmpty(sceneSuivante)) SceneManager.LoadScene(sceneSuivante);
    }

    void CreerParticules(Vector3 centre)
    {
        var go = new GameObject("Particules bleues (sortie)");
        go.transform.position = centre;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = new Color(0.4f, 0.7f, 1f, 0.9f);
        main.startSize = 0.03f;
        main.startSpeed = 0.15f;
        main.startLifetime = 3f;
        main.maxParticles = 1500;
        var em = ps.emission;
        em.rateOverTime = 400f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1.2f;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        rend.material = new Material(shader) { color = new Color(0.4f, 0.7f, 1f) };
        ps.Play();
    }
}
