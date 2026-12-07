using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Outil de vérification (salle 3) : bilan de ce qui coûte cher sur le Quest 3
/// (triangles, matériaux, lumières, transparences, textures). À lancer scène ouverte.
/// Repères Quest 3 visés : ~300-500k triangles visibles, ~100-200 draw calls, peu de transparences.
/// </summary>
static class BilanPerfSalle3
{
    [MenuItem("Désillusion/Salle 3 : bilan performances (Quest)")]
    static void Bilan()
    {
        var sb = new StringBuilder("[Perf] Bilan de la scène\n");
        var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
            .Where(r => r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)).ToList();

        long trisTotal = 0;
        var parObjet = new List<(string nom, long tris)>();
        foreach (var r in renderers)
        {
            Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : (r.TryGetComponent<MeshFilter>(out var mf) ? mf.sharedMesh : null);
            if (m == null) continue;
            long t = 0;
            for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3;
            trisTotal += t;
            parObjet.Add((Chemin(r.transform), t));
        }
        int sousMaillages = renderers.Sum(r => r.sharedMaterials.Length);
        var mats = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToList();
        int transparents = mats.Count(m => m.renderQueue >= 3000);

        sb.AppendLine($"Renderers actifs : {renderers.Count} | sous-maillages (≈ draw calls max) : {sousMaillages}");
        sb.AppendLine($"Triangles (tout, sans culling) : {trisTotal:N0}");
        sb.AppendLine($"Matériaux uniques : {mats.Count} | dont transparents : {transparents}");
        sb.AppendLine("Top 12 des objets les plus lourds :");
        foreach (var o in parObjet.OrderByDescending(o => o.tris).Take(12))
            sb.AppendLine($"  {o.tris,8:N0}  {o.nom}");

        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.gameObject.activeInHierarchy).ToList();
        sb.AppendLine($"Lumières actives : {lights.Count} (temps réel : {lights.Count(l => l.lightmapBakeType != LightmapBakeType.Baked)}, avec ombres : {lights.Count(l => l.shadows != LightShadows.None)})");
        foreach (var l in lights) sb.AppendLine($"  {l.type} {l.intensity:F2} portée {l.range:F1} ombres {l.shadows}  {Chemin(l.transform)}");

        var ps = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        sb.AppendLine($"Systèmes de particules : {ps.Length} | max particules cumulé : {ps.Sum(p => p.main.maxParticles)}");

        var textures = mats.SelectMany(m => m.GetTexturePropertyNames().Select(n => m.GetTexture(n))).Where(t => t != null).Distinct().ToList();
        long memo = textures.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
        sb.AppendLine($"Textures utilisées : {textures.Count} | mémoire éditeur ≈ {memo / 1048576f:F0} Mo | plus de 1024 px : {textures.Count(t => t.width > 1024 || t.height > 1024)}");
        foreach (var t in textures.Where(t => t.width > 1024 || t.height > 1024)) sb.AppendLine($"  {t.width}x{t.height} {AssetDatabase.GetAssetPath(t)}");

        var cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(c => c.enabled).ToList();
        sb.AppendLine($"Caméras actives : {cams.Count} ({string.Join(", ", cams.Select(c => c.name + (c.targetTexture ? " → RT " + c.targetTexture.width : "")))})");
        Debug.Log(sb.ToString());
    }

    static string Chemin(Transform t)
    {
        string c = t.name;
        for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; c = t.name + "/" + c; }
        return c;
    }
}
