using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Outil de test (salle 3) : rejoue le parcours étape par étape en mode Play, sans casque.
/// Lancement : créer Unity/Commandes/test_parcours.txt puis lancer Play (pilote : « play »).
/// Vérifie l'ordre des objectifs du carnet, que les cartes n'apparaissent qu'avec tous les indices,
/// et fait une capture du carnet ouvert dans Unity/Captures/Tests.
/// </summary>
[InitializeOnLoad]
static class TestParcoursSalle3
{
    static TestParcoursSalle3() => EditorApplication.playModeStateChanged += Etat;

    static void Etat(PlayModeStateChange etat)
    {
        if (etat != PlayModeStateChange.EnteredPlayMode) return;
        var marqueur = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Commandes", "test_parcours.txt");
        var marqueurCarnet = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Commandes", "test_carnet.txt");
        var marqueurFin = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Commandes", "test_fin.txt");
        if (File.Exists(marqueurFin))
        {
            File.Delete(marqueurFin);
            UnityEngine.Object.FindFirstObjectByType<ArriveeSalle3>().StartCoroutine(FilmFin());
            return;
        }
        if (File.Exists(marqueurCarnet))
        {
            File.Delete(marqueurCarnet);
            UnityEngine.Object.FindFirstObjectByType<ArriveeSalle3>().StartCoroutine(FilmCarnet());
            return;
        }
        if (!File.Exists(marqueur)) return;
        File.Delete(marqueur);
        var arrivee = UnityEngine.Object.FindFirstObjectByType<ArriveeSalle3>();
        arrivee.StartCoroutine(Parcours(arrivee));
    }

    static IEnumerator Parcours(ArriveeSalle3 arrivee)
    {
        var revel = UnityEngine.Object.FindFirstObjectByType<RevelationCrypte>();
        var aide = UnityEngine.Object.FindFirstObjectByType<AideSalle3>();
        var dossier = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures", "Tests");
        Directory.CreateDirectory(dossier);
        aide.actif = true;
        yield return null;
        Debug.Log("[Test] Objectif au départ : " + Carnet.Objectif);

        string[] etapes = { "vampire_torche_prise", "vampire_loupe_prise", "vampire_signe_bouche", "vampire_corps_examine",
                            "vampire_lame_preparee", "vampire_lame_posee", "vampire_microscope_net", "vampire_bacilles_vus", "vampire_registre" };
        foreach (var id in etapes)
        {
            Carnet.Ajouter(id);
            yield return null;
            Debug.Log($"[Test] {id} -> objectif : {Carnet.Objectif} | cartes visibles : {revel.cartes.activeSelf}");
            if (revel.cartes.activeSelf) throw new InvalidOperationException("Les cartes apparaissent trop tôt (après " + id + ")");
        }

        // Aide niveau 1 (poussières) sur l'étape en cours : le thermomètre
        aide.ForcerNiveau(1);
        yield return new WaitForSeconds(1.5f);
        var ps = aide.transform.Find("Poussières d'aide")?.GetComponent<ParticleSystem>();
        Debug.Log($"[Test] Poussières d'aide : {(ps != null && ps.isEmitting ? "oui" : "non")} près de {(ps != null ? ps.transform.position.ToString() : "-")}");

        // Carnet ouvert devant la caméra
        CarnetVisuel.Instance.Ouvrir();
        yield return new WaitForSeconds(1.2f);
        var cam = Camera.main;
        var livre = CarnetVisuel.Instance.transform.Find("Livre");
        // position réelle du carnet (en bas à droite de la vue), sans la forcer
        yield return new WaitForEndOfFrame();
        Capturer(cam, Path.Combine(dossier, "carnet_ouvert.png"));
        CarnetVisuel.Instance.Fermer();

        Carnet.Ajouter("vampire_froid");
        yield return null;
        Debug.Log($"[Test] vampire_froid -> cartes visibles : {revel.cartes.activeSelf} | objectif : {Carnet.Objectif}");
        if (!revel.cartes.activeSelf) throw new InvalidOperationException("Les cartes n'apparaissent pas avec tous les indices");
        Debug.Log("[Test] Parcours OK : les cartes n'apparaissent qu'avec les 4 indices, le carnet suit l'enquête.");

        // carnet de Koch
        var camKoch = new GameObject("Caméra Koch").AddComponent<Camera>();
        camKoch.enabled = false; camKoch.nearClipPlane = 0.01f; camKoch.fieldOfView = 50f;
        camKoch.transform.position = new Vector3(0.95f, 1.35f, -0.13f); camKoch.transform.LookAt(new Vector3(1.38f, 0.83f, -0.13f));
        Capturer(camKoch, Path.Combine(dossier, "koch.png"));

        // --- Mission finale (comme si les 3 cartes étaient justes) ---
        if (revel.boite == null || revel.bougieFinale == null) { Debug.LogWarning("[Test] Pas de mission finale."); yield break; }
        var b = revel.bougieFinale;
        var camTest = new GameObject("Caméra de test").AddComponent<Camera>();
        camTest.nearClipPlane = 0.01f; camTest.fieldOfView = 60f; camTest.enabled = false;
        void Vue(Vector3 depuis, Vector3 vers) { camTest.transform.position = depuis; camTest.transform.LookAt(vers); }
        // registre : la phrase s'écrit sur la page glissée dans le livre
        var reg = GameObject.Find("2 Registre et lettres")?.transform.Find("Registre")?.GetComponent<IndiceObjet>();
        if (reg != null)
        {
            reg.Trouver();
            yield return new WaitForSeconds(3f);
            var bl = reg.transform.position;
            Vue(bl + new Vector3(0.55f, 0.45f, 0f), bl);
            yield return new WaitForEndOfFrame();
            Capturer(camTest, Path.Combine(dossier, "registre_ecrit.png"));
            Debug.Log("[Test] Registre écrit : " + (reg.ecriture != null ? reg.ecriture.text : "pas de page"));
        }
        // la porte et l'escalier qui remonte vers la nuit
        Vue(new Vector3(0.3f, 1.55f, 0.6f), new Vector3(0f, 1.3f, -3f));
        yield return new WaitForEndOfFrame();
        Capturer(camTest, Path.Combine(dossier, "porte_escalier.png"));
        Vue(new Vector3(0.1f, 1.5f, -1.2f), new Vector3(0f, 1.6f, -4f));
        yield return new WaitForEndOfFrame();
        Capturer(camTest, Path.Combine(dossier, "escalier_pres.png"));
        // le corps de Mercy dans le cercueil, de près
        if (revel.corps != null)
        {
            var bc = revel.corps.bounds;
            Vue(bc.center + new Vector3(0.15f, 1.1f, -0.9f), bc.center);
            yield return new WaitForEndOfFrame();
            Capturer(camTest, Path.Combine(dossier, "corps_dessus.png"));
            Vue(bc.center + new Vector3(-0.9f, 0.45f, -0.6f), bc.center + new Vector3(-0.5f, 0, 0));
            yield return new WaitForEndOfFrame();
            Capturer(camTest, Path.Combine(dossier, "corps_visage.png"));
        }
        if (LumiereProgression.Instance != null) LumiereProgression.Instance.Enigme();
        yield return new WaitForSeconds(0.35f);
        Vue(new Vector3(0.6f, 1.6f, -0.3f), new Vector3(-1.2f, 1.1f, 0.6f));
        Capturer(camTest, Path.Combine(dossier, "finale_0_vacillement.png"));
        revel.StartCoroutine("MissionFinale");
        yield return new WaitForSeconds(5.5f);
        Debug.Log($"[Test] Boîte visible : {revel.boite.gameObject.activeInHierarchy} | objectif : {Carnet.Objectif}");
        Capturer(camTest, Path.Combine(dossier, "finale_1_nuit.png"));
        Vue(b.lettre.position + new Vector3(0.45f, 0.45f, -0.1f), b.lettre.position + new Vector3(0f, 0.04f, -0.1f));
        var a = revel.boite.AllumetteDeTest();
        var cible = a.transform.position + b.meche.position - a.flamme.transform.position + Vector3.up * 0.01f;
        a.GetComponent<Rigidbody>().position = cible; a.transform.position = cible; // corps cinématique interpolé : déplacer les deux
        yield return new WaitForSeconds(0.5f);
        Debug.Log($"[Test] Allumette enflammée : {a.Allumee} | bougie allumée par l'allumette : {b.Allumee} | bougie liée {a.bougie != null} | distance {Vector3.Distance(a.flamme.transform.position, b.meche.position):0.000} | actif {a.isActiveAndEnabled} | pos {a.transform.position}");
        if (!b.Allumee) throw new InvalidOperationException("La flamme de l'allumette n'allume pas la bougie");
        yield return new WaitForSeconds(3f);
        Capturer(camTest, Path.Combine(dossier, "finale_2_lettre.png"));
        Debug.Log("[Test] La morte se réveille 2,5 s après la bougie (sans attendre la lecture).");
        Vue(new Vector3(0.9f, 1.55f, -0.2f), new Vector3(0f, 1.1f, 1.0f));
        yield return new WaitForSeconds(2.0f);
        Capturer(camTest, Path.Combine(dossier, "finale_3_sortie_du_drap.png")); // allongée
        yield return new WaitForSeconds(3.0f);
        Capturer(camTest, Path.Combine(dossier, "finale_4_regard.png")); // presque assise
        yield return new WaitForSeconds(3.0f);
        Capturer(camTest, Path.Combine(dossier, "finale_5_souffle.png")); // tournée vers le joueur
        yield return new WaitForSeconds(9.0f);
        Capturer(camTest, Path.Combine(dossier, "finale_6_vent.png")); // pixels
        Debug.Log($"[Test] Après le souffle : bougie {b.Allumee}, lumière {LumiereProgression.FacteurApplique:0.00}");
        Debug.Log("[Test] Mission finale OK.");
    }

    /// <summary>Capture l'ouverture du carnet image par image (Captures/Tests/carnet_0..7.png).</summary>
    // Fin en pixels seule : captures à 0, 25, 50, 75 et 95 % (lancement : Commandes/test_fin.txt puis « play »)
    static IEnumerator FilmFin()
    {
        var dossier = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures", "Tests");
        Directory.CreateDirectory(dossier);
        yield return new WaitForSeconds(2f);
        var fin = FinPixels.Lancer(4f);
        float[] moments = { 0.05f, 1f, 2f, 3f, 3.8f };
        float t0 = Time.time;
        for (int i = 0; i < moments.Length; i++)
        {
            while (Time.time - t0 < moments[i]) yield return null;
            yield return new WaitForEndOfFrame();
            Capturer(Camera.main, Path.Combine(dossier, $"fin_{i}.png"));
        }
        Debug.Log("[Test] Fin en pixels filmée, progression " + fin.Progression.ToString("0.00"));
    }

    static IEnumerator FilmCarnet()
    {
        var dossier = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures", "Tests");
        Directory.CreateDirectory(dossier);
        yield return new WaitForSeconds(2f);
        Carnet.Ajouter("vampire_torche_prise"); Carnet.Ajouter("vampire_registre");
        CarnetVisuel.Instance.Ouvrir();
        for (int i = 0; i < 8; i++)
        {
            yield return new WaitForSeconds(0.13f);
            yield return new WaitForEndOfFrame();
            Capturer(Camera.main, Path.Combine(dossier, $"carnet_{i}.png"));
        }
        Debug.Log("[Test] Film du carnet terminé.");
    }

    static void Capturer(Camera cam, string chemin)
    {
        var rt = new RenderTexture(1280, 720, 24);
        var ancien = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(chemin, tex.EncodeToPNG());
        cam.targetTexture = ancien;
        RenderTexture.active = null;
        UnityEngine.Object.Destroy(rt);
        Debug.Log("[Test] Capture : " + chemin);
    }
}
