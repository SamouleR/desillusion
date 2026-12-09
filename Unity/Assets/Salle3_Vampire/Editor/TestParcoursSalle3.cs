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
                            "vampire_lame_preparee", "vampire_lame_posee", "vampire_bacilles_vus", "vampire_registre" };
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

        // --- Mission finale (comme si les 3 cartes étaient justes) ---
        if (revel.boite == null || revel.bougieFinale == null) { Debug.LogWarning("[Test] Pas de mission finale."); yield break; }
        float lumAvant = LumiereProgression.Facteur;
        revel.StartCoroutine("MissionFinale");
        yield return new WaitForSeconds(3f);
        Debug.Log($"[Test] Boîte d'allumettes visible : {revel.boite.gameObject.activeInHierarchy} | objectif : {Carnet.Objectif} | lumière {lumAvant:0.00}");
        var b = revel.bougieFinale;
        var camTest = new GameObject("Caméra de test").AddComponent<Camera>();
        camTest.nearClipPlane = 0.01f; camTest.fieldOfView = 55f; camTest.enabled = false;
        camTest.transform.position = b.lettre.position + new Vector3(0.42f, 0.42f, -0.05f);
        camTest.transform.LookAt(b.lettre.position + new Vector3(0f, 0.04f, -0.08f));
        Capturer(camTest, Path.Combine(dossier, "finale_1_eteinte.png"));
        revel.boite.Craquer();
        revel.boite.transform.position += b.meche.position - revel.boite.flamme.transform.position + Vector3.up * 0.02f;
        yield return new WaitForSeconds(0.5f);
        Debug.Log($"[Test] Allumette craquée : {revel.boite.Allumee} | bougie allumée par la flamme : {b.Allumee}");
        if (!b.Allumee) throw new InvalidOperationException("La flamme de l'allumette n'allume pas la bougie");
        yield return new WaitForSeconds(3f);
        Capturer(camTest, Path.Combine(dossier, "finale_2_lettre.png"));
        float t0 = Time.time;
        while (!b.Lue && Time.time - t0 < 20f) yield return null;
        Debug.Log($"[Test] Lettre lue : {b.Lue}");
        yield return new WaitForSeconds(2.0f);
        camTest.transform.position = new Vector3(0.2f, 1.6f, 0.2f);
        camTest.transform.LookAt(new Vector3(-0.85f, 1.2f, 1.2f));
        Capturer(camTest, Path.Combine(dossier, "finale_3_esprit.png"));
        yield return new WaitForSeconds(1.5f);
        Capturer(camTest, Path.Combine(dossier, "finale_4_souffle.png"));
        Debug.Log($"[Test] Après le souffle : bougie {b.Allumee}, allumette {revel.boite.Allumee}, lumière {LumiereProgression.Facteur:0.00}");
        Debug.Log("[Test] Mission finale OK.");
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
