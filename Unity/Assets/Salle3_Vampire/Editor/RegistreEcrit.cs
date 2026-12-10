using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Registre : une page manuscrite glissée dans le livre ouvert, sur la page de droite.
/// La phrase de l'indice s'y écrit à l'encre quand on a regardé le registre assez longtemps
/// (plus de parchemin qui flotte au-dessus).
/// </summary>
public static class RegistreEcrit
{
    const string Police = "Assets/Salle3_Vampire/Resources/Polices/IMFellEnglish SDF.asset";
    const string Papier = "Assets/Salle3_Vampire/Modeles/Finale/Lettre_Papier.png";

    public static void Poser(Transform livre)
    {
        var indice = livre != null ? livre.GetComponent<IndiceObjet>() : null;
        if (indice == null) return;
        foreach (var t0 in livre.GetComponentsInChildren<Transform>(true))
            if (t0 != null && t0.name == "Page manuscrite") Object.DestroyImmediate(t0.gameObject);

        // limites du modèle du livre (sans le cube de base, caché)
        var rendus = livre.GetComponentsInChildren<MeshRenderer>();
        Bounds b = default; bool premier = true;
        foreach (var r in rendus)
        {
            if (!r.enabled || r.transform == livre) continue;
            if (premier) { b = r.bounds; premier = false; } else b.Encapsulate(r.bounds);
        }
        if (premier) { Debug.LogWarning("[Salle 3] Registre : modèle du livre introuvable"); return; }

        // page de droite vue depuis le pupitre : le lecteur regarde vers -X, sa droite est +Z
        Vector3 normale = livre.up;
        Vector3 droite = Vector3.ProjectOnPlane(Vector3.forward, normale).normalized;
        Vector3 hautPage = Vector3.Cross(droite, normale).normalized; // vers le haut de la page, loin du lecteur
        if (Vector3.Dot(hautPage, Vector3.left) < 0f) hautPage = -hautPage;
        float demiLargeur = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(droite.x), Mathf.Abs(droite.y), Mathf.Abs(droite.z))));
        Vector3 cible = b.center + droite * demiLargeur * 0.4f;

        // surface de la page : rayon vers le livre, avec des collisions temporaires
        var temp = new System.Collections.Generic.List<MeshCollider>();
        foreach (var r in rendus)
        {
            if (r.transform == livre) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            temp.Add(r.gameObject.AddComponent<MeshCollider>());
        }
        Physics.SyncTransforms();
        Vector3 point = cible + normale * 0.01f;
        if (Physics.Raycast(cible + normale * 0.3f, -normale, out var impact, 0.6f) && impact.collider is MeshCollider mc && temp.Contains(mc))
            point = impact.point;
        foreach (var c in temp) Object.DestroyImmediate(c);

        // rangée dans le support du modèle (échelle 1) : sous le cube écrasé du livre, la page serait déformée
        var support = livre.Find("Modèle Registre") ?? livre.parent;
        var page = new GameObject("Page manuscrite").transform;
        page.SetParent(support, false);
        page.position = point + normale * 0.014f; // au-dessus de la courbure de la page près du dos
        // le quad regarde vers -Z local : on tourne la page face au plafond, le haut vers le fond du pupitre
        page.rotation = Quaternion.LookRotation(-normale, hautPage) * Quaternion.Euler(0, 0, -4f);
        var ls = support.lossyScale;
        page.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);

        var feuille = GameObject.CreatePrimitive(PrimitiveType.Quad);
        feuille.name = "Feuille";
        Object.DestroyImmediate(feuille.GetComponent<Collider>());
        feuille.transform.SetParent(page, false);
        feuille.transform.localScale = new Vector3(0.13f, 0.17f, 1f);
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Salle3_Vampire/Modeles/Finale/Page_Registre.mat");
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, "Assets/Salle3_Vampire/Modeles/Finale/Page_Registre.mat"); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Papier);
        if (tex != null) mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", new Color(0.95f, 0.9f, 0.8f));
        mat.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(mat);
        feuille.GetComponent<Renderer>().sharedMaterial = mat;

        var t = new GameObject("Encre").AddComponent<TextMeshPro>();
        t.transform.SetParent(page, false);
        t.transform.localPosition = new Vector3(0, 0.005f, -0.0008f);
        var police = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Police);
        if (police != null) t.font = police;
        t.fontSize = 0.1f;
        t.color = new Color(0.15f, 0.07f, 0.03f);
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.rectTransform.sizeDelta = new Vector2(0.1f, 0.13f);
        t.text = "";
        indice.ecriture = t;
    }
}
