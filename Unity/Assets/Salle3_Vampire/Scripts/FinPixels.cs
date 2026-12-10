using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Fin de la salle 3 : toute la vue (décor et objets) se défait en tout petits pixels, peu à peu.
/// Les pixels sont dans le monde (Resources/FinPixels.shader), pas plaqués sur l'écran.
/// La passe est ajoutée par script à la caméra : aucun réglage URP partagé n'est modifié.
/// FinPixels.Lancer(8f) ; Progression va de 0 à 1.
/// </summary>
public class FinPixels : MonoBehaviour
{
    static readonly int Prop = Shader.PropertyToID("_FinPixels");
    static readonly int Taille = Shader.PropertyToID("_TaillePixel");
    Material mat;
    Passe passe;
    float t, duree = 8f, taille = 0.015f;

    public float Progression => Mathf.Clamp01(t / duree);

    public static FinPixels Lancer(float duree, float taille = 0.015f)
    {
        var go = new GameObject("Fin en pixels");
        go.SetActive(false);
        var f = go.AddComponent<FinPixels>();
        f.duree = Mathf.Max(0.1f, duree);
        f.taille = taille;
        go.SetActive(true);
        return f;
    }

    void OnEnable()
    {
        var sh = Resources.Load<Shader>("FinPixels");
        if (sh == null) { Debug.LogError("[Salle 3] Resources/FinPixels.shader introuvable"); enabled = false; return; }
        mat = new Material(sh);
        mat.SetFloat(Prop, 0f);
        mat.SetFloat(Taille, taille);
        passe = new Passe(mat) { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
        passe.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Color);
        RenderPipelineManager.beginCameraRendering += Avant;
        // sans post-traitement, la caméra dessine parfois directement à l'écran : la passe ne pourrait pas relire l'image
        foreach (var cam in Camera.allCameras)
        {
            var d = cam.GetUniversalAdditionalCameraData();
            if (d != null) { d.renderPostProcessing = true; d.requiresDepthTexture = true; }
        }
    }

    void OnDisable() => RenderPipelineManager.beginCameraRendering -= Avant;

    void OnDestroy() { if (mat != null) Destroy(mat); }

    void Update()
    {
        t += Time.deltaTime;
        float k = Progression;
        mat.SetFloat(Prop, Mathf.Lerp(0f, 1.12f, k * k * (3f - 2f * k)));
        mat.SetFloat(Taille, taille);
    }

    void Avant(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam.cameraType != CameraType.Game) return;
        var donnees = cam.GetUniversalAdditionalCameraData();
        if (donnees != null && donnees.scriptableRenderer != null) donnees.scriptableRenderer.EnqueuePass(passe);
    }

    class Passe : ScriptableRenderPass
    {
        readonly Material m;
        bool averti;
        public Passe(Material m) { this.m = m; requiresIntermediateTexture = true; }

        public override void RecordRenderGraph(RenderGraph rg, ContextContainer frame)
        {
            var res = frame.Get<UniversalResourceData>();
            if (res.isActiveTargetBackBuffer) { if (!averti) { averti = true; Debug.LogWarning("[Salle 3] Fin en pixels : la caméra dessine directement à l'écran, effet ignoré."); } return; }
            var src = res.activeColorTexture;
            var desc = rg.GetTextureDesc(src);
            desc.name = "Fin en pixels";
            desc.clearBuffer = false;
            var dst = rg.CreateTexture(desc);
            rg.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(src, dst, m, 0), "Fin en pixels");
            res.cameraColor = dst;
        }
    }
}
