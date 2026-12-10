using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Un objet qui ne sert plus se défait en tout petits pixels puis disparaît (salle 3).
/// À poser sur l'objet : il disparaît quelques secondes après l'entrée du carnet indiquée
/// (ex. la loupe une fois le corps examiné, le registre une fois lu).
/// Utilisable aussi directement : DisparitionPixels.Disparaitre(objet).
/// </summary>
public class DisparitionPixels : MonoBehaviour
{
    [Tooltip("Entrée du carnet après laquelle l'objet ne sert plus")] public string apres;
    [Tooltip("Délai avant de disparaître (s)")] public float delai = 4f;
    [Tooltip("Autres objets qui partent en même temps (ex. le texte de l'indice)")] public GameObject[] avec;
    [Tooltip("Ne fait partir que les textes (la phrase de l'indice, « avec ») : l'objet reste jusqu'à la fin de la salle")] public bool texteSeulement = true;

    void OnEnable() => Carnet.EntreeAjoutee += SurCarnet;
    void OnDisable() => Carnet.EntreeAjoutee -= SurCarnet;

    void SurCarnet(string id)
    {
        if (id != apres) return;
        StartCoroutine(Plus(delai));
    }

    IEnumerator Plus(float attente)
    {
        yield return new WaitForSeconds(attente);
        var indice = GetComponent<IndiceObjet>();
        if (indice != null && indice.Texte != null) Disparaitre(indice.Texte.gameObject);
        if (avec != null) foreach (var a in avec) if (a != null) Disparaitre(a);
        if (!texteSeulement) Disparaitre(gameObject);
    }

    /// <summary>Lâche l'objet s'il est tenu, puis le défait en pixels et le cache.</summary>
    public static void Disparaitre(GameObject go, float duree = 1.4f)
    {
        if (go == null || !go.activeInHierarchy) return;
        foreach (var it in go.GetComponentsInChildren<XRBaseInteractable>())
        {
            if (it.isSelected && it.interactionManager != null)
                foreach (var main in it.interactorsSelecting.ToArray()) it.interactionManager.SelectExit(main, it);
            it.enabled = false;
        }
        foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
        var hote = new GameObject("Disparition de " + go.name).AddComponent<Hote>();
        hote.StartCoroutine(Defaire(go, duree, hote.gameObject));
    }

    class Hote : MonoBehaviour { }

    static IEnumerator Defaire(GameObject go, float duree, GameObject hote)
    {
        var rends = go.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) { go.SetActive(false); Object.Destroy(hote); yield break; }
        var b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        Pixels(b, duree);
        Vector3 echelle = go.transform.localScale;
        for (float t = 0f; t < duree; t += Time.deltaTime)
        {
            float k = t / duree;
            go.transform.localScale = echelle * Mathf.Lerp(1f, 0.92f, k);
            if (k > 0.55f) foreach (var r in rends) if (r != null) r.enabled = Random.value > (k - 0.55f) * 2.2f; // l'objet « grésille » avant de partir
            yield return null;
        }
        go.SetActive(false);
        go.transform.localScale = echelle;
        Object.Destroy(hote);
    }

    static Material matPixels;

    /// <summary>Petits pixels carrés qui se détachent du volume donné et s'envolent doucement.</summary>
    public static void Pixels(Bounds forme, float duree, Color? teinte = null, float taille = 0.008f)
    {
        var go = new GameObject("Pixels");
        go.transform.position = forme.center;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = duree; main.loop = false; main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
        main.startSize = new ParticleSystem.MinMaxCurve(taille * 0.6f, taille * 1.4f);
        main.startColor = teinte ?? new Color(1f, 0.85f, 0.6f, 1f);
        main.gravityModifier = -0.02f;
        main.maxParticles = 1500;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        float volume = Mathf.Max(0.001f, forme.size.x * forme.size.y + forme.size.y * forme.size.z + forme.size.x * forme.size.z);
        em.rateOverTime = Mathf.Clamp(volume * 9000f, 80f, 900f) / duree;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = forme.size;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.material = MateriauPixels();
        ps.Play();
        Object.Destroy(go, duree + 2f);
    }

    /// <summary>Pixels carrés nets, lumineux (additifs).</summary>
    public static Material MateriauPixels()
    {
        if (matPixels != null) return matPixels;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) tex.SetPixel(x, y, Color.white);
        tex.Apply();
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        matPixels = new Material(sh);
        matPixels.SetTexture("_BaseMap", tex);
        matPixels.mainTexture = tex;
        matPixels.SetFloat("_Surface", 1f);
        matPixels.SetFloat("_Blend", 2f);
        matPixels.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        matPixels.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        matPixels.SetFloat("_ZWrite", 0f);
        matPixels.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        matPixels.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return matPixels;
    }
}
