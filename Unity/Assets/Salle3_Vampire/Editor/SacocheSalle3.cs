using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : sacoche du médecin ouverte au pied du cercueil, la loupe rangée dedans.
/// Modèle « Bloodied Medical Bag » (Kevin Lopez Cuevas, CC BY-NC : usage non commercial, projet d'école).
/// La boîte est à l'arrière (couvercle levé, côté cercueil), le tissu des instruments déplié vers le joueur.
/// </summary>
public static class SacocheSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab/SacocheMedecin";
    const float Echelle = 1.4f;
    public static readonly Vector3 Position = new Vector3(-0.62f, 0f, 0.42f);
    // Place de la loupe dans le repère du modèle (sur le tissu, entre les instruments)
    static readonly Vector3 PlaceLoupe = new Vector3(-0.15f, 0.03f, 0.10f);

    /// <summary>Pose la sacoche et met la loupe dedans. Renvoie la sacoche.</summary>
    public static Transform Poser(Transform parent, Transform loupe)
    {
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/SacocheMedecin.obj");
        if (obj == null) { Debug.LogWarning("[Salle 3] Sacoche introuvable : " + Dossier); return null; }
        var sac = (GameObject)PrefabUtility.InstantiatePrefab(obj);
        sac.name = "Sacoche du médecin";
        sac.transform.SetParent(parent, false);
        sac.transform.position = Position;
        sac.transform.rotation = Quaternion.Euler(0, -90f, 0);
        sac.transform.localScale = Vector3.one * Echelle;

        var mat = ModelesSketchfab.MatPBR("SacocheMedecin", "SacocheMedecin_lambert1", false);
        foreach (var r in sac.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mf = r.GetComponent<MeshFilter>();
            r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }

        if (loupe != null)
        {
            loupe.position = sac.transform.TransformPoint(PlaceLoupe);
            loupe.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
        Debug.Log("[Salle 3] Sacoche du médecin posée, loupe rangée dedans.");
        return sac.transform;
    }
}
