using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Texte de la salle 3 sur un morceau de parchemin, en police ancienne (IM Fell English, licence OFL).
/// Le texte s'écrit lettre par lettre, comme à l'encre.
/// Utilisation : var p = Parchemin.Creer(parent, position, "texte"); p.Montrer(); p.Cacher();
/// </summary>
public class Parchemin : MonoBehaviour
{
    public float lettresParSeconde = 45f;
    public float marge = 0.05f;

    TextMeshPro tmp;
    Transform fond;
    Material matFond;
    Coroutine anim;
    float alpha = 1f;

    static TMP_FontAsset police;
    static Texture2D texture;

    public TextMeshPro Texte => tmp;

    /// <summary>Police ancienne, préparée par l'éditeur dans Resources/Polices.</summary>
    public static TMP_FontAsset Police
    {
        get
        {
            if (police == null) police = Resources.Load<TMP_FontAsset>("Polices/IMFellEnglish SDF");
            return police;
        }
    }

    public static Parchemin Creer(Transform parent, Vector3 positionLocale, string texte, float largeur = 0.55f, float taille = 0.45f)
    {
        var go = new GameObject("Parchemin");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = positionLocale;
        var p = go.AddComponent<Parchemin>();
        p.Construire(largeur, taille);
        p.Ecrire(texte, false);
        go.SetActive(false);
        return p;
    }

    void Construire(float largeur, float taille)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Fond parchemin";
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(transform, false);
        q.transform.localPosition = new Vector3(0, 0, 0.002f);
        matFond = new Material(Shader.Find("Sprites/Default")) { mainTexture = TextureParchemin(), color = new Color(0.82f, 0.78f, 0.7f) };
        q.GetComponent<Renderer>().sharedMaterial = matFond;
        q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fond = q.transform;

        var t = new GameObject("Texte");
        t.transform.SetParent(transform, false);
        tmp = t.AddComponent<TextMeshPro>();
        if (Police != null) tmp.font = Police;
        tmp.fontSize = taille;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.2f, 0.11f, 0.05f);
        tmp.rectTransform.sizeDelta = new Vector2(largeur, 0.1f);
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.sortingOrder = 1;
    }

    /// <summary>Change le texte et ajuste la taille du parchemin.</summary>
    public void Ecrire(string texte, bool animer = true)
    {
        tmp.text = texte;
        float l = tmp.rectTransform.sizeDelta.x;
        var pref = tmp.GetPreferredValues(texte, l, 0f);
        float h = Mathf.Max(pref.y, tmp.fontSize * 0.12f);
        tmp.rectTransform.sizeDelta = new Vector2(l, h);
        fond.localScale = new Vector3(l + marge * 2f, h + marge * 2f, 1f);
        if (animer && gameObject.activeInHierarchy) Montrer();
    }

    public void Montrer() => Montrer(true);

    public void Montrer(bool animer)
    {
        gameObject.SetActive(true);
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Apparaitre(animer));
    }

    public void Cacher(float duree = 0.6f)
    {
        if (!gameObject.activeInHierarchy) return;
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Disparaitre(duree));
    }

    /// <summary>Opacité globale (fond + texte).</summary>
    public float Alpha
    {
        get => alpha;
        set
        {
            alpha = value;
            var c = matFond.color; c.a = value; matFond.color = c;
            tmp.alpha = value;
        }
    }

    IEnumerator Apparaitre(bool animer)
    {
        Alpha = 0f;
        tmp.maxVisibleCharacters = animer ? 0 : int.MaxValue;
        for (float a = 0; a < 1f; a += Time.deltaTime / 0.35f) { Alpha = a; yield return null; }
        Alpha = 1f;
        if (!animer) yield break;
        tmp.ForceMeshUpdate();
        int total = tmp.textInfo.characterCount;
        for (float n = 0; n < total; n += Time.deltaTime * lettresParSeconde)
        {
            tmp.maxVisibleCharacters = (int)n;
            yield return null;
        }
        tmp.maxVisibleCharacters = 99999;
    }

    IEnumerator Disparaitre(float duree)
    {
        float depart = Alpha;
        for (float t = 0; t < duree; t += Time.deltaTime) { Alpha = Mathf.Lerp(depart, 0f, t / duree); yield return null; }
        gameObject.SetActive(false);
    }

    /// <summary>Tourne le parchemin vers le joueur (à appeler chaque image si besoin).</summary>
    public void FaireFaceAuJoueur()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var dir = transform.position - cam.transform.position;
        dir.y = 0f; // reste vertical : plus lisible et moins « collé » à la tête
        if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
    }

    static Texture2D TextureParchemin()
    {
        if (texture != null) return texture;
        const int L = 256, H = 128;
        texture = new Texture2D(L, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Parchemin" };
        var px = new Color[L * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < L; x++)
            {
                float u = x / (float)L, v = y / (float)H;
                float taches = Mathf.PerlinNoise(u * 6f, v * 3f) * 0.6f + Mathf.PerlinNoise(u * 25f, v * 12f) * 0.4f;
                var c = Color.Lerp(new Color(0.93f, 0.86f, 0.68f), new Color(0.78f, 0.66f, 0.45f), taches * 0.7f);
                // bords brunis et irréguliers
                float bord = Mathf.Min(Mathf.Min(u, 1 - u) * 2f, Mathf.Min(v, 1 - v) * 4f);
                float irregulier = bord - 0.12f * Mathf.PerlinNoise(u * 18f + 5f, v * 9f + 2f);
                c = Color.Lerp(new Color(0.45f, 0.3f, 0.15f), c, Mathf.Clamp01(irregulier * 5f));
                c.a = Mathf.Clamp01(irregulier * 14f);
                px[y * L + x] = c;
            }
        texture.SetPixels(px);
        texture.Apply();
        return texture;
    }
}
