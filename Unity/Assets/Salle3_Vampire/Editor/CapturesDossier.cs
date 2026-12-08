using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Captures du jeu pour le dossier (Full HD, dans Unity/Captures/Dossier).
/// Une lumière chaude suit la caméra, comme la lanterne que le joueur tient.
/// Pour la vue « loupe », la loupe est posée au-dessus de la bouche du corps et son image grossie est simulée.
/// </summary>
public static class CapturesDossier
{
    const int L = 1920, H = 1080;

    [MenuItem("Désillusion/Salle 3 : captures pour le dossier")]
    static void Captures()
    {
        string dossier = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures", "Dossier");
        Directory.CreateDirectory(dossier);

        // Les particules sont pré-simulées.
        var particules = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        foreach (var ps in particules) ps.Simulate(8f, true, true);

        var labo = GameObject.Find("Lumière labo (fin d'enquête)");
        bool laboActif = labo != null && labo.activeSelf;

        Prendre(dossier, "1_vue_ensemble", new Vector3(0.9f, 1.65f, -1.45f), new Vector3(-0.2f, 0.9f, 0.7f), 72f, false);
        Prendre(dossier, "2_cercueil", new Vector3(0.6f, 1.45f, 0.15f), new Vector3(-0.15f, 0.85f, 1.05f), 58f, false);
        var bouche = GameObject.Find("Signe : bouche");
        Vector3 cibleLoupe = bouche != null ? bouche.transform.position : new Vector3(-0.7f, 0.874f, 1f);
        Prendre(dossier, "3_loupe", cibleLoupe + new Vector3(0.28f, 0.45f, -0.38f), cibleLoupe, 50f, true);
        if (labo != null) labo.SetActive(true);
        Prendre(dossier, "4_laboratoire", new Vector3(0.25f, 1.5f, -0.65f), new Vector3(1.25f, 0.95f, 0.1f), 58f, false);
        var microscope = GameObject.Find("Microscope d’époque");
        if (microscope != null)
        {
            var cible = microscope.transform.position + Vector3.up * 0.20f;
            Prendre(dossier, "12_microscope", cible + new Vector3(-0.53f, 0.27f, -0.34f), cible, 43f, false,
                intensiteLumiere: 0.55f);
        }
        Prendre(dossier, "14_accessoires_labo", new Vector3(0.62f, 1.48f, -0.04f),
            new Vector3(1.26f, 0.93f, 0.22f), 55f, false, intensiteLumiere: 0.8f);
        Prendre(dossier, "15_sacoche_et_loupe", new Vector3(-0.26f, 0.76f, -0.19f),
            new Vector3(-0.53f, 0.19f, 0.45f), 47f, false, intensiteLumiere: 0.95f);
        Prendre(dossier, "27_bibliotheque", new Vector3(-0.35f, 1.45f, -0.75f), new Vector3(-1.5f, 0.95f, -0.97f), 55f, false, intensiteLumiere: 1.2f);
        Prendre(dossier, "28_titres_livres", new Vector3(-1.05f, 1.0f, -0.97f), new Vector3(-1.45f, 0.92f, -0.97f), 50f, false, intensiteLumiere: 0.8f);
        Prendre(dossier, "29_sacoche_loupe_dedans", new Vector3(-0.62f, 0.75f, 0.02f), new Vector3(-0.62f, 0.05f, 0.42f), 50f, false, intensiteLumiere: 0.9f);
        Prendre(dossier, "30_thermometre_de_biais", new Vector3(-0.2f, 1.5f, -0.9f), new Vector3(-1.05f, 1.42f, -1.57f), 55f, false, intensiteLumiere: 1.0f);
        Prendre(dossier, "31_toiles_sans_lumiere", new Vector3(0.2f, 1.6f, -0.6f), new Vector3(-0.2f, 1.7f, 1.6f), 80f, false, false);
        Prendre(dossier, "32_coffre_pieux_tableau", new Vector3(0.45f, 1.5f, 0.35f), new Vector3(1.1f, 1.0f, 1.45f), 60f, false, intensiteLumiere: 1.2f);
        Prendre(dossier, "33_ail_porte_cimetiere", new Vector3(0.1f, 1.5f, -0.4f), new Vector3(0.2f, 1.6f, -1.6f), 75f, false, intensiteLumiere: 1.2f);
        Prendre(dossier, "34_mur_est_tableau_table", new Vector3(0.0f, 1.55f, -0.2f), new Vector3(1.6f, 1.4f, 0.0f), 70f, false, intensiteLumiere: 1.2f);
        Prendre(dossier, "35_mur_ouest_abbaye_chandelier", new Vector3(0.3f, 1.5f, -0.2f), new Vector3(-1.5f, 1.4f, 0.8f), 75f, false, intensiteLumiere: 1.2f);
        Prendre(dossier, "36_thermometre_de_pres", new Vector3(-1.0f, 1.5f, -1.15f), new Vector3(-1.05f, 1.45f, -1.59f), 50f, false, intensiteLumiere: 0.8f);
        Prendre(dossier, "37_bougie_pupitre", new Vector3(-0.8f, 1.55f, -0.6f), new Vector3(-1.4f, 1.2f, -0.1f), 60f, false, false);
        Prendre(dossier, "38_candelabre_coin", new Vector3(0.55f, 1.5f, -0.55f), new Vector3(1.36f, 0.95f, -1.36f), 60f, false, false);
        Prendre(dossier, "39_torche_depart", new Vector3(-0.3f, 1.55f, 0.45f), new Vector3(-1.0f, 1.35f, 1.58f), 60f, false, false);
        Prendre(dossier, "40_pupitre_lettres", new Vector3(-0.7f, 1.65f, -0.1f), new Vector3(-1.3f, 1.15f, -0.15f), 60f, false, false);
        Prendre(dossier, "16_crane", new Vector3(0.38f, 0.50f, -0.08f),
            new Vector3(0.73f, 0.10f, 0.51f), 37f, false, intensiteLumiere: 0.9f);
        if (labo != null) labo.SetActive(laboActif);
        Prendre(dossier, "5_tableau_et_registre", new Vector3(-0.2f, 1.55f, -0.2f), new Vector3(-1.45f, 1.2f, 0.65f), 62f, false);
        var tableau = GameObject.Find(TableauCartesSalle3.Nom);
        var cartes = tableau != null ? tableau.transform.Find("Cartes d'explication")?.gameObject : null;
        if (cartes != null)
        {
            bool actif = cartes.activeSelf;
            try
            {
                cartes.SetActive(true);
                Prendre(dossier, "24_tableau_du_medecin", new Vector3(-0.12f, 1.52f, 0.63f),
                    new Vector3(-1.52f, 1.41f, 1.03f), 44f, false, lumiereJoueur: false);
            }
            finally { cartes.SetActive(actif); }
        }
        var indiceRegistre = GameObject.Find("2 Registre et lettres")?.transform.Find("Registre")?.GetComponent<IndiceObjet>();
        var courrier = indiceRegistre != null ? indiceRegistre.aAfficher : null;
        if (courrier != null)
        {
            bool actif = courrier.activeSelf;
            courrier.SetActive(true);
            Vector3 cible = courrier.transform.position + new Vector3(0f, 0.02f, 0.14f);
            Prendre(dossier, "17_courrier_des_brown", cible + new Vector3(0.40f, 0.54f, -0.04f),
                cible, 42f, false, intensiteLumiere: 0.65f);
            courrier.SetActive(actif);
        }
        var plaque = GameObject.Find(PapiersSalle3.NomPlaque);
        if (plaque != null)
        {
            Vector3 cible = plaque.transform.position;
            Prendre(dossier, "18_plaque_de_mercy", cible + new Vector3(0.16f, 0.17f, -0.75f),
                cible, 32f, false, lumiereJoueur: false);
        }
        var fiche = GameObject.Find("Fiche du prélèvement d’Edwin Brown");
        if (fiche != null)
        {
            Vector3 cible = fiche.transform.position;
            Prendre(dossier, "19_fiche_de_prelevement", cible + new Vector3(-0.18f, 0.34f, -0.07f),
                cible, 35f, false, intensiteLumiere: 0.48f);
        }

        // Vue réelle du jeu : la torche dans la main droite, aucune lumière ajoutée
        var torche = GameObject.Find("Torche (à ramasser)");
        if (torche != null)
        {
            var oeil = new Vector3(0f, 1.6f, -0.6f);
            var avant = torche.transform.position; var rot = torche.transform.rotation;
            torche.transform.position = oeil + new Vector3(0.28f, -0.55f, 0.3f);
            torche.transform.rotation = Quaternion.Euler(20f, 0, -10f);
            if (labo != null) labo.SetActive(false); // début de partie : le labo est encore dans le noir
            Prendre(dossier, "6_torche_en_main_vers_cercueil", oeil, new Vector3(0f, 0.8f, 1f), 90f, false, false);
            Prendre(dossier, "7_torche_en_main_vers_labo", oeil, new Vector3(1.25f, 0.9f, 0.1f), 90f, false, false);
            torche.transform.position = avant; torche.transform.rotation = rot;
            // La torche sur son support de départ, vue du joueur
            Prendre(dossier, "8_torche_sur_support", oeil, avant, 70f, false, false);
            Prendre(dossier, "9_torche_sur_support_gros_plan", avant + new Vector3(-0.6f, 0.1f, 0.15f), avant, 45f, false, false);
            if (labo != null) labo.SetActive(laboActif);
        }

        // Vraies conditions : torche sur son support, aucune lumière ajoutée
        Prendre(dossier, "10_fenetre_et_lune_sans_torche", new Vector3(0.3f, 1.6f, -0.9f), new Vector3(0f, 1.3f, 1.4f), 75f, false, false);
        Prendre(dossier, "11_fenetre_gros_plan", new Vector3(0.15f, 1.55f, 0.6f), new Vector3(0f, 1.85f, 1.7f), 60f, false, false);

        var illusion = Object.FindFirstObjectByType<IllusionCrypte>();
        if (illusion != null && illusion.esprit != null)
        {
            try
            {
                illusion.esprit.enabled = true;
                illusion.AppliquerPose(false, 1.65f);
                Prendre(dossier, "20_esprit_sous_la_fenetre", new Vector3(0.13f, 1.55f, -0.23f),
                    new Vector3(0.06f, 1.22f, 1.32f), 48f, false, intensiteLumiere: 0.39f);
                illusion.AppliquerPose(true, 2.45f);
                Prendre(dossier, "21_adieu_au_cercueil", new Vector3(-0.19f, 1.57f, 0.04f),
                    new Vector3(-0.74f, 1.27f, 1.25f), 50f, false, intensiteLumiere: 0.34f);
            }
            finally
            {
                illusion.esprit.enabled = false;
                illusion.AppliquerPose(false, 0f);
            }
        }
        foreach (var ps in particules) ps.Clear(true);
        Debug.Log("[Salle 3] Captures du dossier dans " + dossier);
    }

    static void Prendre(string dossier, string nom, Vector3 pos, Vector3 cible, float fov, bool avecLoupe,
        bool lumiereJoueur = true, float intensiteLumiere = 2.6f)
    {
        var camGo = new GameObject("Cam capture");
        var cam = camGo.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(cible);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.03f, 0.06f);
        int calqueLoupe = LayerMask.NameToLayer(Loupe.NomCalque);
        if (calqueLoupe >= 0) cam.cullingMask &= ~(1 << calqueLoupe);

        var lumGo = new GameObject("Lanterne du joueur (capture)");
        var lum = lumGo.AddComponent<Light>();
        lum.enabled = lumiereJoueur;
        lum.type = LightType.Point; lum.color = new Color(1f, 0.7f, 0.35f);
        lum.intensity = intensiteLumiere; lum.range = 5f; lum.shadows = LightShadows.Soft;
        lumGo.transform.position = pos + cam.transform.right * 0.25f - Vector3.up * 0.35f;

        GameObject[] temporaires = null;
        Transform loupe = null; Vector3 loupePos = default; Quaternion loupeRot = default;
        if (avecLoupe) temporaires = PreparerLoupe(cam, cible, out loupe, out loupePos, out loupeRot);

        var rt = new RenderTexture(L, H, 24) { antiAliasing = 8 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(L, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, L, H), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(dossier, nom + ".png"), tex.EncodeToPNG());

        Object.DestroyImmediate(tex);
        cam.targetTexture = null; rt.Release();
        Object.DestroyImmediate(camGo); Object.DestroyImmediate(lumGo);
        if (temporaires != null) foreach (var t in temporaires) if (t != null) Object.DestroyImmediate(t);
        if (loupe != null)
        {
            loupe.position = loupePos; loupe.rotation = loupeRot;
            var lc = loupe.GetComponent<Loupe>();
            if (lc != null && lc.cacherQuandActif != null) foreach (var r in lc.cacherQuandActif) if (r != null) r.enabled = true;
        }
    }

    /// <summary>Tient la loupe entre la caméra et la bouche du corps, et calcule son image grossie.</summary>
    static GameObject[] PreparerLoupe(Camera oeil, Vector3 cible, out Transform loupeT, out Vector3 ancienPos, out Quaternion ancienneRot)
    {
        var comp = Object.FindFirstObjectByType<Loupe>();
        loupeT = comp != null ? comp.transform : null;
        ancienPos = loupeT != null ? loupeT.position : default;
        ancienneRot = loupeT != null ? loupeT.rotation : default;
        if (comp == null || comp.verre == null) return null;

        // Verre à 40 % du chemin œil -> cible, face à la caméra, manche vers le bas
        Vector3 o = oeil.transform.position;
        Vector3 pVerre = Vector3.Lerp(o, cible, 0.55f);
        Vector3 versOeil = (o - pVerre).normalized;
        loupeT.rotation = Quaternion.LookRotation(versOeil, Vector3.up) * Quaternion.Euler(0, 0, 12f);
        loupeT.position += pVerre - comp.verre.position;

        // Caméra de la loupe (même calcul qu'en jeu)
        float d = Vector3.Distance(o, pVerre);
        var rt = new RenderTexture(1024, 1024, 24) { antiAliasing = 4 };
        var camGo = new GameObject("Cam loupe (capture)");
        var cam = camGo.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(pVerre, Quaternion.LookRotation(-versOeil, oeil.transform.up));
        cam.fieldOfView = 2f * Mathf.Atan(comp.rayonVerre / d) * Mathf.Rad2Deg / comp.grossissement;
        cam.nearClipPlane = 0.01f; cam.farClipPlane = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        var lum = new GameObject("Lumière loupe (capture)").AddComponent<Light>();
        lum.type = LightType.Point; lum.color = new Color(1f, 0.75f, 0.45f); lum.intensity = 0.8f; lum.range = 1f;
        lum.transform.position = pVerre + Vector3.up * 0.15f;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = null;

        if (comp.cacherQuandActif != null) foreach (var r in comp.cacherQuandActif) if (r != null) r.enabled = false;
        var disque = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(disque.GetComponent<Collider>());
        disque.name = "Image loupe (capture)";
        var mat = new Material(comp.materiauImage != null ? comp.materiauImage : new Material(Shader.Find("Universal Render Pipeline/Unlit")));
        mat.mainTexture = rt;
        mat.SetTexture("_BaseMap", rt);
        // Masque rond : on découpe le quad avec une texture alpha ronde
        mat.SetTexture("_BaseMap", Rond(rt));
        mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.5f); mat.EnableKeyword("_ALPHATEST_ON");
        disque.GetComponent<Renderer>().sharedMaterial = mat;
        disque.transform.SetPositionAndRotation(pVerre + versOeil * 0.013f, Quaternion.LookRotation(-versOeil, oeil.transform.up));
        disque.transform.localScale = Vector3.one * comp.rayonVerre * 2f;
        return new[] { camGo, lum.gameObject, disque };
    }

    /// <summary>Copie l'image de la loupe en rond (fond transparent) pour le quad.</summary>
    static Texture2D Rond(RenderTexture rt)
    {
        RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        RenderTexture.active = null;
        var px = t.GetPixels();
        int n = rt.width;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                if (dx * dx + dy * dy > 0.25f) px[y * n + x].a = 0f; else px[y * n + x].a = 1f;
            }
        t.SetPixels(px); t.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures", "debug_image_loupe.png"), t.EncodeToPNG());
        return t;
    }
}
