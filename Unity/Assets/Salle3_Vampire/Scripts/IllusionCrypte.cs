using System.Collections;
using UnityEngine;

/// <summary>Joue les deux apparitions aux moments où l’enquête change de sens.</summary>
public class IllusionCrypte : MonoBehaviour
{
    public Transform ancrageEsprit;
    public Renderer esprit;
    [Tooltip("Os du modèle riggé (MercyRig) : la jupe reste allongée quand elle se redresse, le cou et la tête tournent vers le joueur")]
    public Transform osJupe, osCou, osTete;
    [Tooltip("MercyMeshy (squelette Mixamo) : les cuisses restent allongées sous le drap quand elle s'assoit")] public Transform[] osJambes;
    [Tooltip("Hauteur des hanches dans le modèle, pieds = 0 (m)")] public float hanche = 0.88f;
    [Tooltip("MercyMeshy : bras (gauche, droit), avant-bras (gauche, droit) et haut du dos, pour un réveil naturel")]
    public Transform[] osBras, osAvantBras;
    public Transform osBuste;
    public AudioSource froissement;
    public VueMicroscope microscope;
    public Light bougie;
    [Tooltip("Gémissement de Mercy entendu (sans la voir) quand le corps a été examiné")] public AudioSource gemissement;
    [Tooltip("Décoche cette option pour des apparitions immobiles avec les mêmes fondus.")]
    public bool glissement = true;

    static readonly Vector3 Fenetre = new Vector3(0.25f, 0.20f, 1.385f);
    static readonly Vector3 TeteCercueil = new Vector3(-0.88f, 0.15f, 1.35f);
    static readonly int Opacite = Shader.PropertyToID("_Opacite");
    static readonly int Dissolution = Shader.PropertyToID("_Dissolution");

    MaterialPropertyBlock propriete;
    Coroutine premiere;
    bool corpsExamine;
    bool conclu;
    float intensiteBougie;

    void Awake()
    {
        propriete = new MaterialPropertyBlock();
        if (esprit != null) esprit.enabled = false;
        if (bougie != null) intensiteBougie = bougie.intensity;
    }

    void OnEnable() => Carnet.EntreeAjoutee += SurCarnet;

    void OnDisable()
    {
        Carnet.EntreeAjoutee -= SurCarnet;
        ArreterPremiere();
        if (bougie != null) bougie.intensity = intensiteBougie;
    }

    void SurCarnet(string id)
    {
        if (id != "vampire_corps_examine" || corpsExamine || conclu || esprit == null) return;
        corpsExamine = true;
        // on ne la voit pas encore : on l'entend seulement gémir, depuis le cercueil
        if (gemissement != null) gemissement.Play();
    }

    void Update()
    {
        if (bougie != null)
            bougie.intensity = intensiteBougie * LumiereProgression.Pour(this) * (0.8f + 0.25f * Mathf.PerlinNoise(Time.time * 6f, 0f));
    }

    public IEnumerator Dissoudre()
    {
        if (conclu) yield break;
        conclu = true;
        ArreterPremiere();
        if (esprit != null) yield return Jouer(true);
    }

    /// <summary>
    /// Fin de la salle, comme quelqu'un qui se réveille : Mercy apparaît peu à peu, allongée sur le drap,
    /// à la place du corps. Elle se redresse à 90° en s'asseyant (ses jambes restent sous le drap, rien ne dépasse
    /// du cercueil, elle ne vole pas), tourne la tête et le buste vers le joueur, parle (voix off), puis souffle.
    /// Elle reste ensuite assise : elle disparaîtra avec toute la salle (DisparaitreEnPixels).
    /// </summary>
    public IEnumerator SortirDuDrap(Bounds corps, System.Action parler, float dureeParole, System.Action souffler)
    {
        conclu = true;
        ArreterPremiere();
        if (esprit == null || ancrageEsprit == null) { parler?.Invoke(); souffler?.Invoke(); yield break; }
        var cam = Camera.main;
        propriete ??= new MaterialPropertyBlock();
        float drap = corps.max.y - 0.03f;
        Vector3 hanches = new Vector3(corps.center.x, drap, corps.center.z);
        // sens du corps : de la hanche vers la tête du cercueil
        Vector3 versTete = Vector3.ProjectOnPlane(transform.TransformPoint(TeteCercueil) - hanches, Vector3.up);
        if (versTete.sqrMagnitude < 0.01f) versTete = Vector3.left;
        versTete.Normalize();
        hanches += versTete * 0.05f + Vector3.down * 0.04f; // allongée, elle sort du drap au lieu de flotter dessus
        var couchee = Quaternion.LookRotation(Vector3.up, versTete);   // allongée, visage vers le plafond
        var assise = Quaternion.LookRotation(-versTete, Vector3.up);   // assise, regard vers ses pieds
        Vector3 versJoueur = cam != null ? Vector3.ProjectOnPlane(cam.transform.position - hanches, Vector3.up) : -versTete;
        // elle tourne vers le joueur, sans dépasser un quart de tour (le corps reste dans le sens du cercueil)
        var regard = Quaternion.RotateTowards(assise, Quaternion.LookRotation(versJoueur.sqrMagnitude > 0.001f ? versJoueur : -versTete, Vector3.up), 80f);
        if (froissement != null) { froissement.transform.position = hanches + Vector3.up * 0.3f; froissement.pitch = 0.75f; froissement.volume = 0.3f; froissement.Play(); }
        propriete.SetFloat(Coupe, drap - 0.04f); // ce qui passe sous le drap ne se voit pas
        Vector3 cote = Vector3.Cross(Vector3.up, versTete).normalized; // largeur du cercueil
        propriete.SetVector(CoupeCercueil, new Vector4(hanches.x, hanches.z, cote.x, cote.z));
        propriete.SetFloat(CoupeLargeur, Mathf.Max(0.18f, corps.extents.x < corps.extents.z ? corps.extents.x : corps.extents.z) + 0.02f);
        esprit.enabled = true;
        Repos();

        void Placer(Quaternion rot)
        {
            ancrageEsprit.rotation = rot;
            ancrageEsprit.position = hanches - rot * (Vector3.up * hanche);
        }

        // 1. elle apparaît peu à peu, allongée (3 s)
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            float a = Mathf.SmoothStep(0f, 1f, t / 3f);
            Placer(couchee);
            if (osJupe != null && t == 0f) jupeCouchee = osJupe.rotation;
            if (osJambes != null && t == 0f) { jambesCouchees = new Quaternion[osJambes.Length]; for (int j = 0; j < osJambes.Length; j++) jambesCouchees[j] = osJambes[j].rotation; }
            Poser(0.95f * a, 0.9f * (1f - a));
            yield return null;
        }
        // 2. elle se redresse lentement jusqu'à être assise (3 s), comme au réveil
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 3f);
            Placer(Quaternion.Slerp(couchee, assise, k));
            if (osJupe != null) osJupe.rotation = jupeCouchee; // les jambes restent sous le drap
            if (osJambes != null && jambesCouchees != null) for (int j = 0; j < osJambes.Length; j++) osJambes[j].rotation = jambesCouchees[j];
            // les bras suivent avec un peu de retard : les mains glissent sur les cuisses, sans raideur
            Bras(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, t / 3f)), t);
            Poser(0.95f, 0f);
            yield return null;
        }
        for (float t = 0f; t < 0.6f; t += Time.deltaTime) { Bras(1f, 3f + t); yield return null; }
        StartCoroutine(Respirer());
        // 3. elle tourne la tête (et le buste) vers le joueur (1,6 s)
        if (osCou != null && osTete != null)
        {
            // le corps ne bouge plus : seuls le cou et la tête se tournent vers le joueur, puis elle le fixe
            Quaternion cou0 = osCou.localRotation, tete0 = osTete.localRotation;
            Vector3 face = -versTete;
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.8f);
                var (lacet, tangage) = CibleRegard(face, cou0, tete0);
                Orienter(cou0, tete0, face, lacet * k, tangage * k);
                yield return null;
            }
            StartCoroutine(Fixer(cou0, tete0, face));
            regard = assise;
        }
        else
        {
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                Placer(Quaternion.Slerp(assise, regard, Mathf.SmoothStep(0f, 1f, t / 1.6f)));
                yield return null;
            }
        }
        resteRot = regard; resteHanches = hanches;
        // 4. elle parle (voix off, pas de texte), puis souffle
        parler?.Invoke();
        yield return new WaitForSeconds(dureeParole + 0.3f);
        souffler?.Invoke();
    }

    // où est le joueur par rapport à son visage : lacet (gauche-droite) et tangage (haut-bas), limités comme un vrai cou
    (float lacet, float tangage) CibleRegard(Vector3 face, Quaternion cou0, Quaternion tete0)
    {
        var cam = Camera.main;
        if (cam == null) return (0f, 0f);
        Vector3 d = cam.transform.position - osTete.position;
        Vector3 plat = Vector3.ProjectOnPlane(d, Vector3.up);
        if (plat.sqrMagnitude < 0.0001f) return (0f, 0f);
        float lacet = Mathf.Clamp(Vector3.SignedAngle(face, plat, Vector3.up), -80f, 80f);
        float hauteur = Mathf.Atan2(d.y, plat.magnitude) * Mathf.Rad2Deg;
        return (lacet, Mathf.Clamp(-hauteur, -25f, 25f));
    }

    void Orienter(Quaternion cou0, Quaternion tete0, Vector3 face, float lacet, float tangage)
    {
        osCou.localRotation = cou0; osTete.localRotation = tete0;
        osCou.rotation = Quaternion.AngleAxis(lacet * 0.35f, Vector3.up) * osCou.rotation;
        osTete.rotation = Quaternion.AngleAxis(lacet * 0.65f, Vector3.up) * osTete.rotation;
        Vector3 vers = Quaternion.AngleAxis(lacet, Vector3.up) * face;
        Vector3 lateral = Vector3.Cross(Vector3.up, vers).normalized;
        osTete.rotation = Quaternion.AngleAxis(tangage, lateral) * osTete.rotation;
    }

    // elle ne te lâche plus des yeux : la tête suit le joueur, avec un léger retard, jusqu'à ce qu'elle disparaisse
    IEnumerator Fixer(Quaternion cou0, Quaternion tete0, Vector3 face)
    {
        var (lacet, tangage) = CibleRegard(face, cou0, tete0);
        float vL = 0f, vT = 0f;
        while (esprit != null && esprit.enabled)
        {
            var (cL, cT) = CibleRegard(face, cou0, tete0);
            lacet = Mathf.SmoothDampAngle(lacet, cL, ref vL, 0.35f);
            tangage = Mathf.SmoothDampAngle(tangage, cT, ref vT, 0.35f);
            Orienter(cou0, tete0, face, lacet, tangage);
            yield return null;
        }
    }

    Quaternion[] reposBras, reposAvantBras;
    Quaternion reposBuste;

    void Repos()
    {
        if (osBras != null) { reposBras = new Quaternion[osBras.Length]; for (int i = 0; i < osBras.Length; i++) reposBras[i] = osBras[i].localRotation; }
        if (osAvantBras != null) { reposAvantBras = new Quaternion[osAvantBras.Length]; for (int i = 0; i < osAvantBras.Length; i++) reposAvantBras[i] = osAvantBras[i].localRotation; }
        if (osBuste != null) reposBuste = osBuste.localRotation;
    }

    // k = 0 : bras le long du corps ; k = 1 : mains posées sur les cuisses. Un léger tremblement au réveil.
    void Bras(float k, float t)
    {
        if (osBras == null || reposBras == null || ancrageEsprit == null) return;
        Vector3 cote = ancrageEsprit.right, avant = ancrageEsprit.forward;
        float tremble = Mathf.Sin(t * 9f) * 1.2f * (1f - k) * Mathf.Clamp01(t);
        for (int i = 0; i < osBras.Length; i++)
        {
            float sens = i == 0 ? 1f : -1f;
            osBras[i].localRotation = reposBras[i];
            osBras[i].rotation = Quaternion.AngleAxis(-10f * k + tremble, cote) * Quaternion.AngleAxis(sens * -4f * k, avant) * osBras[i].rotation;
            if (osAvantBras != null && reposAvantBras != null && i < osAvantBras.Length)
            {
                osAvantBras[i].localRotation = reposAvantBras[i];
                osAvantBras[i].rotation = Quaternion.AngleAxis(-55f * k, cote) * osAvantBras[i].rotation;
            }
        }
    }

    // une fois assise : elle respire, la tête et les épaules bougent à peine (jusqu'à ce qu'elle disparaisse)
    IEnumerator Respirer()
    {
        if (osBuste == null || ancrageEsprit == null) yield break;
        for (float t = 0f; esprit != null && esprit.enabled; t += Time.deltaTime)
        {
            osBuste.localRotation = reposBuste;
            osBuste.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.7f) * 1.8f, ancrageEsprit.right) * osBuste.rotation;
            Bras(1f, 3.6f + t);
            if (osBras != null && osBras.Length > 0) osBras[0].rotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.3f + 1f) * 1.5f, ancrageEsprit.right) * osBras[0].rotation;
            yield return null;
        }
    }

    static readonly int Coupe = Shader.PropertyToID("_CoupeY");
    static readonly int CoupeCercueil = Shader.PropertyToID("_CoupeCercueil");
    static readonly int CoupeLargeur = Shader.PropertyToID("_CoupeLargeur");
    Quaternion[] jambesCouchees;
    Quaternion resteRot, jupeCouchee; Vector3 resteHanches;

    /// <summary>
    /// Fin : l'esprit se défait peu à peu en tout petits pixels, en même temps que toute la salle
    /// (RevelationCrypte lance TransitionPixels au même moment).
    /// </summary>
    public IEnumerator DisparaitreEnPixels(float duree)
    {
        if (esprit == null || !esprit.enabled) yield break;
        DisparitionPixels.Pixels(esprit.bounds, duree, new Color(0.7f, 0.85f, 1f), 0.005f);
        for (float t = 0f; t < duree; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duree);
            Poser(0.95f * (1f - k * 0.6f), Mathf.Lerp(0f, 1.05f, k));
            yield return null;
        }
        esprit.enabled = false;
    }

    void Regarder(Camera cam, float poids)
    {
        if (cam == null) return;
        Vector3 vers = Vector3.ProjectOnPlane(cam.transform.position - ancrageEsprit.position, Vector3.up);
        if (vers.sqrMagnitude < 0.0001f) return;
        ancrageEsprit.rotation = Quaternion.Slerp(ancrageEsprit.rotation, Quaternion.LookRotation(vers, Vector3.up), poids);
    }

    void Poser(float opacite, float dissolution)
    {
        propriete.SetFloat(Opacite, opacite);
        propriete.SetFloat(Dissolution, dissolution);
        esprit.SetPropertyBlock(propriete);
    }

    void ArreterPremiere()
    {
        if (premiere != null) StopCoroutine(premiere);
        premiere = null;
        if (esprit != null) esprit.enabled = false;
        if (froissement != null) froissement.Stop();
    }

    IEnumerator Jouer(bool finale)
    {
        float debut = Time.time;
        // La première scène laisse le dernier indice de la loupe apparaître avant de demander le regard.
        if (!finale)
        {
            yield return new WaitForSeconds(0.65f);
            while (DansLeMicroscope() && Time.time - debut < 6f) yield return null;
            if (DansLeMicroscope()) { premiere = null; yield break; }
        }

        Vector3 ancrage = finale ? TeteCercueil : Fenetre;
        AppliquerPose(finale, 0f);
        if (froissement != null)
        {
            froissement.transform.localPosition = ancrage + Vector3.up * 1.18f;
            froissement.pitch = finale ? 0.82f : 1f;
            froissement.volume = finale ? 0.25f : 0.38f;
            froissement.Play();
        }

        // Le son vient du lieu de l’apparition. Le joueur a le temps de s’y tourner librement.
        debut = Time.time;
        float attenteMax = finale ? 2.2f : 3.8f;
        while (Time.time - debut < attenteMax && (Time.time - debut < 0.35f || !DansLeChamp(ancrage)))
            yield return null;

        debut = Time.time;
        esprit.enabled = true;
        Debug.Log(finale ? "[Salle 3] Esprit : adieu près du cercueil." : "[Salle 3] Esprit : présence sous la fenêtre.");
        while (Time.time - debut < Duree(finale) && (finale || !DansLeMicroscope()))
        {
            AppliquerPose(finale, Time.time - debut);
            yield return null;
        }
        esprit.enabled = false;
        if (!finale) premiere = null;
    }

    bool DansLeMicroscope() => microscope != null && microscope.ObservationEnCours;

    bool DansLeChamp(Vector3 ancrage)
    {
        var camera = Camera.main;
        if (camera == null) return false;
        Vector3 point = camera.WorldToViewportPoint(transform.TransformPoint(ancrage + Vector3.up * 1.2f));
        return point.z > 0.2f && point.x > 0.05f && point.x < 0.95f && point.y > 0.12f && point.y < 0.93f;
    }

    static float Duree(bool finale) => finale ? 3.7f : 4.1f;

    /// <summary>Échantillonne la pose et le fondu, en jeu et pour les captures de la salle.</summary>
    public void AppliquerPose(bool finale, float secondes)
    {
        if (esprit == null) return;
        float duree = Duree(finale);
        float t = Mathf.Clamp01(secondes / duree);
        float arrivee = 1f - Mathf.Pow(1f - Mathf.Clamp01(secondes / (finale ? 0.82f : 1.05f)), 3f);
        float depart = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(duree - (finale ? 1.75f : 1.18f), duree, secondes));
        float avance = glissement ? Mathf.SmoothStep(0f, 1f, t) : 0f;
        Vector3 ancrage = finale ? TeteCercueil : Fenetre;
        Vector3 deplacement = finale ? new Vector3(0.12f, 0.065f, 0.015f) : new Vector3(-0.47f, 0.025f, -0.035f);
        ancrageEsprit.localPosition = ancrage + deplacement * avance;
        ancrageEsprit.localRotation = Quaternion.Euler(0f, finale ? 148f + avance * 16f : 113f + avance * 46f, 0f);

        propriete ??= new MaterialPropertyBlock();
        propriete.SetFloat(Opacite, (finale ? 0.95f : 0.85f) * arrivee * (1f - depart));
        propriete.SetFloat(Dissolution, 0.76f * (1f - arrivee) + 1.04f * depart);
        esprit.SetPropertyBlock(propriete);
    }
}
