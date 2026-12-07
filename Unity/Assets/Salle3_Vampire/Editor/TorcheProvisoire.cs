using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Torche provisoire de la salle 3 (en attendant le modèle Blender de Jan) : manche en bois, tête noire,
/// flamme en particules et vraie lumière qui vacille. Elle attend sur son support près du départ :
/// dans la vraie pièce, ce support sera imprimé en 3D et tiendra la manette.
/// </summary>
public static class TorcheProvisoire
{
    const string MatDir = "Assets/Salle3_Vampire/Materiaux/Greybox";

    public static GameObject Creer(Transform root, Material bois, Material reel)
    {
        // Support (objet réel : cyan)
        var support = GameObject.CreatePrimitive(PrimitiveType.Cube);
        support.name = "Support de la torche (support réel imprimé)";
        support.transform.SetParent(root, false);
        support.transform.localPosition = new Vector3(0.45f, 0.45f, -0.8f);
        support.transform.localScale = new Vector3(0.08f, 0.9f, 0.08f);
        support.GetComponent<Renderer>().sharedMaterial = reel;

        var torche = new GameObject("Torche (à ramasser)");
        torche.transform.SetParent(root, false);
        torche.transform.localPosition = new Vector3(0.45f, 0.82f, -0.8f); // le bas du manche est dans le support

        var manche = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        manche.name = "Manche";
        Object.DestroyImmediate(manche.GetComponent<Collider>());
        manche.transform.SetParent(torche.transform, false);
        manche.transform.localPosition = new Vector3(0, 0.21f, 0);
        manche.transform.localScale = new Vector3(0.034f, 0.21f, 0.034f);
        manche.GetComponent<Renderer>().sharedMaterial = bois;

        var tete = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tete.name = "Tête (chiffon et poix)";
        Object.DestroyImmediate(tete.GetComponent<Collider>());
        tete.transform.SetParent(torche.transform, false);
        tete.transform.localPosition = new Vector3(0, 0.46f, 0);
        tete.transform.localScale = new Vector3(0.06f, 0.05f, 0.06f);
        tete.GetComponent<Renderer>().sharedMaterial = MatTete();

        var feu = new GameObject("Flamme");
        feu.transform.SetParent(torche.transform, false);
        feu.transform.localPosition = new Vector3(0, 0.51f, 0);
        Flamme(feu);

        var lum = new GameObject("Lumière torche");
        lum.transform.SetParent(torche.transform, false);
        lum.transform.localPosition = new Vector3(0, 0.6f, 0);
        var l = lum.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.58f, 0.24f);
        l.intensity = 0.8f; l.range = 2.8f;
        // Ombres : seulement si l'asset URP autorise les ombres des lumières additionnelles (à tester sur le Quest)
        l.shadows = LightShadows.Soft;
        var flamme = torche.AddComponent<TorcheFlamme>();
        flamme.lumiere = l; flamme.intensite = 0.8f; flamme.portee = 2.8f;

        var col = torche.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 0.26f, 0); col.height = 0.54f; col.radius = 0.035f;
        var rb = torche.AddComponent<Rigidbody>();
        rb.mass = 0.6f; rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        var prise = new GameObject("Prise (manche)").transform;
        prise.SetParent(torche.transform, false);
        prise.localPosition = new Vector3(0, 0.14f, 0);
        prise.localRotation = Quaternion.Euler(-40f, 0, 0); // la torche pointe vers le haut et un peu devant
        var grab = torche.AddComponent<XRGrabInteractable>();
        grab.attachTransform = prise;
        grab.useDynamicAttach = false;
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grab.throwOnDetach = false;
        torche.AddComponent<LibererApresPrise>();
        return torche;
    }

    static Material MatTete()
    {
        string path = $"{MatDir}/GB_TorcheTete.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(0.07f, 0.05f, 0.04f));
        m.SetFloat("_Smoothness", 0.35f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.35f, 0.1f, 0.02f)); // braises
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Flamme(GameObject go)
    {
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f; main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startColor = new Color(1f, 0.75f, 0.35f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; // la flamme traîne quand on bouge la torche
        main.maxParticles = 60;
        main.gravityModifier = -0.15f;
        var em = ps.emission; em.rateOverTime = 45f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.02f;
        sh.rotation = new Vector3(-90f, 0, 0);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.85f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.5f), new GradientColorKey(new Color(0.6f, 0.12f, 0.03f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var taille = ps.sizeOverLifetime; taille.enabled = true;
        taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.8f), new Keyframe(0.3f, 1f), new Keyframe(1, 0.2f)));

        string path = $"{MatDir}/GB_Flamme.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", HabillageCrypte.TextureDouce());
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f); // additif : la flamme brille
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
