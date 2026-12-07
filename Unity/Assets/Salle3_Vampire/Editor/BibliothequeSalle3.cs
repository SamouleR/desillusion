using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Salle 3 : bibliothèque ancienne contre le mur ouest, près de la porte.
/// Modèle « Antique wooden bookcase » (Lorenzo Drago, CC BY). Quatre cases à hauteur des yeux
/// sont vidées et remplies de livres dont les titres viennent de Textes/titres_bibliotheque.txt.
/// </summary>
public static class BibliothequeSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab/Bibliotheque";
    const string FichierTitres = "Assets/Salle3_Vampire/Textes/titres_bibliotheque.txt";
    const float Echelle = 0.32f;
    // Piles de livres d'origine remplacées par nos livres (cases à 0,83 m et 1 m de haut)
    static readonly string[] CasesVidees = { "Cube.048", "Cube.062", "Cube.056", "Cube.064" };
    static readonly Color[] Cuirs =
    {
        new Color(0.30f, 0.07f, 0.06f), new Color(0.12f, 0.18f, 0.11f), new Color(0.26f, 0.16f, 0.09f),
        new Color(0.09f, 0.10f, 0.17f), new Color(0.10f, 0.08f, 0.07f), new Color(0.36f, 0.27f, 0.17f),
    };

    public static void Poser(Transform parent)
    {
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/Bibliotheque.obj");
        if (obj == null) { Debug.LogWarning("[Salle 3] Bibliothèque introuvable : " + Dossier); return; }

        var racine = new GameObject("Bibliothèque").transform;
        racine.SetParent(parent, false);
        var meuble = (GameObject)PrefabUtility.InstantiatePrefab(obj);
        meuble.name = "Meuble";
        meuble.transform.SetParent(racine, false);
        // Dos du meuble contre le mur ouest (x = -1,6), façade vers la pièce
        racine.position = new Vector3(-1.595f, 0f, -0.97f);
        racine.rotation = Quaternion.Euler(0, 90f, 0);
        meuble.transform.localScale = Vector3.one * Echelle;

        var matMeuble = ModelesSketchfab.MatPBR("Bibliotheque", "Bibliotheque_bookcase", false);
        var matLivres = ModelesSketchfab.MatPBR("Bibliotheque", "Bibliotheque_book-stacks", false);
        var cases = new List<Bounds>();
        foreach (var r in meuble.GetComponentsInChildren<MeshRenderer>())
        {
            bool pile = r.name.Contains("book-stacks");
            r.sharedMaterial = pile ? matLivres : matMeuble;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var c in CasesVidees)
                if (r.name.StartsWith(c + "_")) { cases.Add(r.bounds); r.gameObject.SetActive(false); }
        }
        if (cases.Count == 0)
            Debug.LogWarning("[Salle 3] Bibliothèque : cases introuvables. Noms : " +
                string.Join(", ", System.Linq.Enumerable.Select(meuble.GetComponentsInChildren<MeshRenderer>(true), r => r.name)));
        // Un seul collider simple pour le meuble (on ne traverse pas, on ne grimpe pas dessus)
        var b = new Bounds(racine.position, Vector3.zero);
        foreach (var r in meuble.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(r.bounds);
        var col = racine.gameObject.AddComponent<BoxCollider>();
        col.center = racine.InverseTransformPoint(b.center) - new Vector3(0, 0, 0.03f);
        col.size = new Vector3(b.size.z, b.size.y, b.size.x * 0.6f);

        var titres = LireTitres();
        int n = 0;
        var mats = new Material[Cuirs.Length];
        for (int i = 0; i < Cuirs.Length; i++) mats[i] = MatCuir(i);
        var police = Resources.Load<TMP_FontAsset>("Polices/IMFellEnglish SDF");
        var rnd = new System.Random(1892);
        foreach (var cell in cases)
        {
            // La case s'étend le long de z (largeur) ; le dos des livres regarde vers +x (la pièce)
            float z = cell.min.z + 0.006f;
            float avant = cell.max.x + 0.07f;
            while (true)
            {
                float epaisseur = 0.022f + (float)rnd.NextDouble() * 0.016f;
                if (z + epaisseur > cell.max.z - 0.004f) break;
                float hauteur = 0.115f + (float)rnd.NextDouble() * 0.035f;
                float profondeur = 0.085f + (float)rnd.NextDouble() * 0.02f;
                string titre = n < titres.Count ? titres[n] : "";
                Livre(racine, new Vector3(avant - profondeur / 2f, cell.min.y + hauteur / 2f + 0.002f, z + epaisseur / 2f),
                      new Vector3(profondeur, hauteur, epaisseur), mats[rnd.Next(mats.Length)], titre, police);
                z += epaisseur + 0.0015f;
                n++;
            }
        }
        Debug.Log($"[Salle 3] Bibliothèque posée : {n} livres, {Mathf.Min(n, titres.Count)} titres.");
    }

    static void Livre(Transform parent, Vector3 centre, Vector3 taille, Material mat, string titre, TMP_FontAsset police)
    {
        // Racine sans échelle (sinon le titre tourné serait déformé), couverture = cube à l'échelle
        var livre = new GameObject(string.IsNullOrEmpty(titre) ? "Livre" : "Livre : " + titre).transform;
        livre.SetParent(parent, true);
        livre.position = centre;
        livre.rotation = Quaternion.identity;
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Couverture";
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        cube.transform.SetParent(livre, false);
        cube.transform.localScale = taille;
        var r = cube.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (string.IsNullOrEmpty(titre)) return;

        livre.gameObject.AddComponent<BoxCollider>().size = taille;
        livre.gameObject.AddComponent<XRSimpleInteractable>();
        livre.gameObject.AddComponent<LivreBibliotheque>().titre = titre;

        // Titre doré sur le dos (côté pièce, +X), écrit de bas en haut comme sur les livres français
        var t = new GameObject("Titre");
        t.transform.SetParent(livre, false);
        t.transform.localPosition = new Vector3(taille.x / 2f + 0.0008f, 0, 0);
        t.transform.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.up) * Quaternion.Euler(0, 0, 90f);
        var tmp = t.AddComponent<TextMeshPro>();
        if (police != null) tmp.font = police;
        tmp.text = titre;
        tmp.color = new Color(0.86f, 0.7f, 0.38f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 0.03f;
        tmp.fontSizeMax = 0.11f;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(taille.y - 0.014f, taille.z * 0.85f);
        tmp.ForceMeshUpdate();
    }

    static List<string> LireTitres()
    {
        var l = new List<string>();
        if (!File.Exists(FichierTitres)) return l;
        foreach (var ligne in File.ReadAllLines(FichierTitres))
            if (!ligne.StartsWith("#")) l.Add(ligne.Trim());
        return l;
    }

    static Material MatCuir(int i)
    {
        string chemin = $"{Dossier}/Cuir_{i}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        m.SetColor("_BaseColor", Cuirs[i]);
        m.SetFloat("_Smoothness", 0.32f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
