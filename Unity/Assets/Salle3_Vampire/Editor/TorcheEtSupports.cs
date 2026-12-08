using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Salle 3 : la torche (modèle Sketchfab « Medieval torch », CC BY) et ses supports muraux.
/// - La torche se prend en « prise collante » (un appui pour prendre, un autre pour lâcher).
/// - Elle commence sur le support de départ (dans la vraie pièce : support imprimé qui tient la manette gauche).
/// - On peut la poser sur n'importe quel support : elle continue d'éclairer.
/// La torche et le support sont modélisés ensemble : on garde la torche d'un côté, le support de l'autre,
/// et la position « posée » du modèle sert de point d'accroche.
/// </summary>
public static class TorcheEtSupports
{
    const string Fbx = "Assets/Salle3_Vampire/Modeles/Sketchfab/TorcheMedievale/TorcheMedievale.fbx";
    const string Flipbook = "Assets/Salle3_Vampire/Modeles/Sketchfab/TorcheMurale/TorcheMurale_FlammeAnimee.png";
    const string MatDir = "Assets/Salle3_Vampire/Materiaux/Greybox";
    const string NomTorche = "t17_low3", NomSupport = "Torch_support";

    struct Emplacement { public string nom; public Vector3 pos; public Vector3 versLaPiece; }

    // Supports collés aux murs (x, z = ±1,6 : face intérieure). Le premier est celui du départ.
    static readonly Emplacement[] Supports =
    {
        new Emplacement { nom = "Support de départ, près du cercueil (support réel imprimé)", pos = new Vector3(-1.0f, 1.3f, 1.58f), versLaPiece = Vector3.back },
        new Emplacement { nom = "Support de l'entrée", pos = new Vector3(1.58f, 1.25f, -0.9f), versLaPiece = Vector3.left },
        new Emplacement { nom = "Support du labo", pos = new Vector3(1.58f, 1.45f, 0.65f), versLaPiece = Vector3.left },
        new Emplacement { nom = "Support du pupitre", pos = new Vector3(-1.58f, 1.5f, -0.45f), versLaPiece = Vector3.right },
    };

    public static GameObject Creer(Transform root)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        if (fbx == null) { Debug.LogWarning("[Salle 3] Modèle de torche introuvable : " + Fbx); return null; }
        ModelesSketchfab.ReglerImports();
        var mat = ModelesSketchfab.MatPBR("TorcheMedievale", "TorcheMedievale", false);

        var groupe = new GameObject("Torche et supports").transform;
        groupe.SetParent(root, false);

        // --- Supports muraux, chacun avec un point d'accroche ---
        SocketTorche premier = null;
        Pose poseTorcheDansSupport = default;
        foreach (var e in Supports)
        {
            var s = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(s, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            s.name = e.nom;
            s.transform.SetParent(groupe, false);
            s.transform.position = e.pos;
            s.transform.rotation = Quaternion.LookRotation(e.versLaPiece, Vector3.up) * RotationModele;
            var t = s.transform.Find(NomTorche);
            // pose de la torche dans le support (repère du support), avant de l'enlever
            poseTorcheDansSupport = new Pose(t.localPosition, t.localRotation);
            Object.DestroyImmediate(t.gameObject);
            foreach (var r in s.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            var accroche = new GameObject("Accroche").transform;
            accroche.SetParent(s.transform, false);
            var zone = new GameObject("Zone d'accroche");
            zone.transform.SetParent(s.transform, false);
            zone.transform.localPosition = poseTorcheDansSupport.position + Vector3.up * 0.2f;
            var col = zone.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = 0.15f;
            var socket = zone.AddComponent<SocketTorche>();
            socket.attachTransform = accroche;
            socket.showInteractableHoverMeshes = false;
            socket.recycleDelayTime = 0.5f;
            if (premier == null) premier = socket;
        }

        // --- La torche ---
        var torche = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        PrefabUtility.UnpackPrefabInstance(torche, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        torche.name = "Torche (à ramasser)";
        torche.transform.SetParent(groupe, false);
        var sup = torche.transform.Find(NomSupport);
        if (sup != null) Object.DestroyImmediate(sup.gameObject);
        var maille = torche.transform.Find(NomTorche);
        foreach (var r in torche.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        // Axe et extrémités de la torche, calculés sur les sommets (le manche est en bas, la tête en haut)
        var mf = maille.GetComponent<MeshFilter>();
        var pts = mf.sharedMesh.vertices.Select(v => torche.transform.InverseTransformPoint(maille.TransformPoint(v))).ToArray();
        float yMax = pts.Max(p => p.y), yMin = pts.Min(p => p.y);
        var tete = Moyenne(pts.Where(p => p.y > yMax - 0.04f));
        var bas = Moyenne(pts.Where(p => p.y < yMin + 0.04f));
        var axe = (tete - bas).normalized;

        // Prise : au premier tiers du manche ; la torche pointe vers le haut et un peu devant dans la main
        var prise = new GameObject("Prise (manche)").transform;
        prise.SetParent(torche.transform, false);
        prise.localPosition = Vector3.Lerp(bas, tete, 0.3f);
        prise.localRotation = Quaternion.LookRotation(axe, Vector3.forward) * Quaternion.Euler(40f, 0, 0);

        // Le point d'accroche de chaque support = la prise quand la torche est posée dans le support
        foreach (var sock in groupe.GetComponentsInChildren<SocketTorche>())
        {
            var acc = sock.attachTransform;
            acc.localPosition = poseTorcheDansSupport.position + poseTorcheDansSupport.rotation * prise.localPosition;
            acc.localRotation = poseTorcheDansSupport.rotation * prise.localRotation;
        }

        // Flamme (flipbook animé) + étincelles + lumière
        var feu = new GameObject("Flamme");
        feu.transform.SetParent(torche.transform, false);
        feu.transform.localPosition = tete + axe * 0.02f;
        FlammeAnimee(feu);

        var lumGo = new GameObject("Lumière torche");
        lumGo.transform.SetParent(torche.transform, false);
        lumGo.transform.localPosition = tete + axe * 0.12f;
        var l = lumGo.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.56f, 0.22f);
        l.intensity = 0.75f; l.range = 2.3f; l.shadows = LightShadows.None; // ombres des lumières secondaires désactivées sur Quest
        var flamme = torche.AddComponent<TorcheFlamme>();
        flamme.lumiere = l; flamme.intensite = 0.75f; flamme.portee = 2.3f;

        // Physique et prise
        var capsule = torche.AddComponent<CapsuleCollider>();
        capsule.center = (tete + bas) / 2f; capsule.radius = 0.035f; capsule.height = Vector3.Distance(tete, bas) + 0.04f;
        capsule.direction = 1;
        var rb = torche.AddComponent<Rigidbody>();
        rb.mass = 0.7f; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        var grab = torche.AddComponent<XRGrabInteractable>();
        grab.attachTransform = prise;
        grab.useDynamicAttach = false;
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near; // prise au rayon : la torche vient dans la main
        grab.throwOnDetach = false;
        torche.AddComponent<PriseCollante>();

        // Départ : posée sur le premier support
        if (premier != null)
        {
            premier.startingSelectedInteractable = grab;
            var acc = premier.attachTransform;
            torche.transform.rotation = acc.rotation * Quaternion.Inverse(prise.localRotation);
            torche.transform.position = acc.position - torche.transform.rotation * prise.localPosition;
        }
        return torche;
    }

    // Le support du modèle a sa plaque murale vers -Z : +Z regarde la pièce (à vérifier sur les photos)
    static readonly Quaternion RotationModele = Quaternion.Euler(0f, 180f, 0f);

    static Vector3 Moyenne(System.Collections.Generic.IEnumerable<Vector3> pts)
    {
        var s = Vector3.zero; int n = 0;
        foreach (var p in pts) { s += p; n++; }
        return n > 0 ? s / n : Vector3.zero;
    }

    static void FlammeAnimee(GameObject go)
    {
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.duration = 1f;
        main.startLifetime = 0.8f; main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.24f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; // la flamme traîne un peu quand on bouge
        main.maxParticles = 12;
        var em = ps.emission; em.rateOverTime = 7f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.01f;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.y = new ParticleSystem.MinMaxCurve(0.08f, 0.12f); vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var anim = ps.textureSheetAnimation; anim.enabled = true;
        anim.numTilesX = 4; anim.numTilesY = 4;
        anim.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0, 1, 1));
        anim.cycleCount = 2;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.VerticalBillboard; // la flamme reste droite
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        string path = $"{MatDir}/GB_FlammeAnimee.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Flipbook));
        m.SetColor("_BaseColor", new Color(1.4f, 1.1f, 0.9f, 1f));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        r.sharedMaterial = m;
    }
}
