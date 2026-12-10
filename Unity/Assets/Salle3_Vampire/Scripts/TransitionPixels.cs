using System.Collections;
using UnityEngine;

/// <summary>
/// Transition en pixels : la vue se couvre de gros pixels sombres (bleu nuit à noir) qui apparaissent
/// au hasard jusqu'à l'écran noir (versNoir = true), ou disparaissent depuis le noir (versNoir = false).
/// Une seule grille de carrés posée devant la caméra, en un seul mesh : léger sur le Quest.
/// Réutilisable par les autres salles : yield return TransitionPixels.Fondu(Camera.main, 2.5f, true, clip);
/// </summary>
public static class TransitionPixels
{
    const float Distance = 0.15f;

    /// <param name="colonnes">Nombre de pixels en largeur : 28 = gros pixels, 96 = tout petits pixels</param>
    public static IEnumerator Fondu(Camera cam, float duree, bool versNoir, AudioClip son = null, int colonnes = 28)
    {
        int Colonnes = Mathf.Clamp(colonnes, 8, 128);
        int Lignes = Mathf.Max(6, Mathf.RoundToInt(Colonnes * 0.62f));
        var go = new GameObject("Transition en pixels");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0, 0, Distance);
        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        var mat = new Material(Shader.Find("Sprites/Default")) { renderQueue = 4000 };
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        if (son != null)
        {
            var a = go.AddComponent<AudioSource>();
            a.clip = son; a.spatialBlend = 0f; a.volume = 0.6f; a.Play();
        }

        // Taille de la grille : un peu plus que le champ de vision (casque ~100°)
        float fov = Mathf.Max(cam.fieldOfView, 100f);
        float h = 2f * Distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 1.3f;
        float w = h * Mathf.Max(cam.aspect, 1.2f) * 1.3f;
        float cw = w / Colonnes, ch = h / Lignes;

        int n = Colonnes * Lignes;
        var seuils = new float[n];
        var centres = new Vector3[n];
        var verts = new Vector3[n * 4];
        var couleurs = new Color[n * 4];
        var tris = new int[n * 6];
        var bases = new Color[n];
        var rnd = new System.Random(7);
        for (int i = 0; i < n; i++)
        {
            int cx = i % Colonnes, cy = i / Colonnes;
            centres[i] = new Vector3((cx + 0.5f) * cw - w / 2f, (cy + 0.5f) * ch - h / 2f, 0);
            // les bords partent un peu avant le centre de la vue
            float bord = Mathf.Max(Mathf.Abs(cx - Colonnes / 2f) / (Colonnes / 2f), Mathf.Abs(cy - Lignes / 2f) / (Lignes / 2f));
            seuils[i] = Mathf.Clamp01((float)rnd.NextDouble() * 0.7f + (1f - bord) * 0.25f);
            var c = Color.Lerp(new Color(0.02f, 0.03f, 0.07f), new Color(0.08f, 0.14f, 0.28f), (float)rnd.NextDouble() * 0.6f);
            bases[i] = c;
            for (int k = 0; k < 4; k++) couleurs[i * 4 + k] = c;
            tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 2; tris[i * 6 + 2] = i * 4 + 1;
            tris[i * 6 + 3] = i * 4 + 2; tris[i * 6 + 4] = i * 4 + 3; tris[i * 6 + 5] = i * 4 + 1;
        }
        var mesh = new Mesh { name = "Pixels" };
        mesh.MarkDynamic();
        mesh.vertices = verts; mesh.colors = couleurs; mesh.triangles = tris;
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(w, h, 1f));
        mf.sharedMesh = mesh;

        for (float t = 0f; ; t += Time.unscaledDeltaTime)
        {
            float p = Mathf.Clamp01(t / duree);
            float prog = versNoir ? p : 1f - p;
            for (int i = 0; i < n; i++)
            {
                // chaque pixel grandit de 0 à sa taille pleine (et passe au noir) quand la progression dépasse son seuil
                float s = Mathf.Clamp01((prog * 1.25f - seuils[i]) / 0.25f);
                float demiW = cw * 0.5f * s * 1.02f, demiH = ch * 0.5f * s * 1.02f;
                var c0 = centres[i];
                verts[i * 4] = c0 + new Vector3(-demiW, -demiH);
                verts[i * 4 + 1] = c0 + new Vector3(demiW, -demiH);
                verts[i * 4 + 2] = c0 + new Vector3(-demiW, demiH);
                verts[i * 4 + 3] = c0 + new Vector3(demiW, demiH);
                float noir = Mathf.Clamp01((prog - 0.75f) / 0.25f);
                var c = Color.Lerp(bases[i], Color.black, noir);
                for (int k = 0; k < 4; k++) couleurs[i * 4 + k] = c;
            }
            mesh.vertices = verts; mesh.colors = couleurs;
            if (p >= 1f) break;
            yield return null;
        }
        if (!versNoir) Object.Destroy(go);
    }
}
