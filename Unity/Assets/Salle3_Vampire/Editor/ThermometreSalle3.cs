using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : thermomètre à alcool d'époque, fait par script : planchette en bois, plaque émaillée graduée
/// (Modeles/Thermometre/Thermometre_Echelle.png, de -30 à +40 °C), tube de verre et colonne rouge arrêtée à -8 °C.
/// On le lit en s'approchant (ThermometreLecture), sans cliquer.
/// </summary>
public static class ThermometreSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Thermometre";
    // Repères de l'échelle dans la texture (0 = haut, 1 = bas), calculés à la création de l'image
    const float V40 = 0.1465f, VMoins30 = 0.8594f;
    const float Temperature = -8f;

    /// <summary>Crée le thermomètre, face vers « normale », centré en « position ». Renvoie sa racine.</summary>
    public static GameObject Creer(Transform parent, Vector3 position, Vector3 normale, Material bois, Material verre)
    {
        var racine = new GameObject("Thermomètre").transform;
        racine.SetParent(parent, false);
        racine.position = position;
        racine.rotation = Quaternion.LookRotation(-normale, Vector3.up); // +Z vers le mur, la face regarde la pièce

        const float hPlaque = 0.232f, lPlaque = 0.058f;
        Boite("Planchette", racine, new Vector3(0, 0, 0.006f), new Vector3(0.074f, 0.3f, 0.012f), bois);

        var plaque = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plaque.name = "Plaque graduée";
        Object.DestroyImmediate(plaque.GetComponent<Collider>());
        plaque.transform.SetParent(racine, false);
        plaque.transform.localPosition = new Vector3(0, 0, -0.0005f);
        plaque.transform.localScale = new Vector3(lPlaque, hPlaque, 1f);
        var matPlaque = Materiau("Plaque", Color.white, 0.35f);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/Thermometre_Echelle.png");
        matPlaque.SetTexture("_BaseMap", tex);
        plaque.GetComponent<Renderer>().sharedMaterial = matPlaque;

        // Hauteur (locale) d'un repère de la texture
        float Y(float v) => (0.5f - v) * hPlaque;
        float yHaut = Y(V40) + 0.006f;
        float yBulbe = Y(VMoins30) - 0.014f;
        float yAlcool = Y(VMoins30 + (V40 - VMoins30) * ((Temperature + 30f) / 70f));
        float xTube = lPlaque * 0.03f;

        var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tube.name = "Tube de verre";
        Object.DestroyImmediate(tube.GetComponent<Collider>());
        tube.transform.SetParent(racine, false);
        tube.transform.localPosition = new Vector3(xTube, (yHaut + yBulbe) / 2f, -0.0045f);
        tube.transform.localScale = new Vector3(0.0065f, (yHaut - yBulbe) / 2f, 0.0065f);
        tube.GetComponent<Renderer>().sharedMaterial = VerreTransparent();
        tube.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var rouge = Materiau("Alcool rouge", new Color(0.55f, 0.05f, 0.04f), 0.6f);
        var colonne = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        colonne.name = "Colonne d'alcool (-8 °C)";
        Object.DestroyImmediate(colonne.GetComponent<Collider>());
        colonne.transform.SetParent(racine, false);
        colonne.transform.localPosition = new Vector3(xTube, (yAlcool + yBulbe) / 2f, -0.0045f);
        colonne.transform.localScale = new Vector3(0.0036f, (yAlcool - yBulbe) / 2f, 0.0028f);
        colonne.GetComponent<Renderer>().sharedMaterial = rouge;

        var bulbe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulbe.name = "Réservoir";
        Object.DestroyImmediate(bulbe.GetComponent<Collider>());
        bulbe.transform.SetParent(racine, false);
        bulbe.transform.localPosition = new Vector3(xTube, yBulbe, -0.0045f);
        bulbe.transform.localScale = Vector3.one * 0.011f;
        bulbe.GetComponent<Renderer>().sharedMaterial = rouge;

        // Deux petites attaches en laiton qui tiennent le tube
        var laiton = Materiau("Attaches", new Color(0.45f, 0.33f, 0.15f), 0.55f, 0.7f);
        foreach (float y in new[] { yHaut - 0.012f, yBulbe + 0.03f })
            Boite("Attache", racine, new Vector3(xTube, y, -0.004f), new Vector3(0.014f, 0.004f, 0.006f), laiton);

        foreach (var r in racine.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        racine.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.074f, 0.3f, 0.02f);
        racine.gameObject.AddComponent<ThermometreLecture>();
        return racine.gameObject;
    }

    static void Boite(string nom, Transform parent, Vector3 pos, Vector3 taille, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // Verre vraiment transparent : sinon le tube cache la colonne rouge
    static Material VerreTransparent()
    {
        var m = Materiau("TubeVerre", new Color(0.85f, 0.92f, 0.95f, 0.18f), 0.92f);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Materiau(string nom, Color c, float lisse, float metal = 0f)
    {
        string chemin = $"{Dossier}/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }
}
