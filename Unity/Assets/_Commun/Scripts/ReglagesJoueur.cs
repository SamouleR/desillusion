using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// À mettre sur le « Joueur VR » d'une scène.
/// - Prise à distance désactivée : il faut tendre la main (et se baisser) pour attraper un objet.
///   Le rayon de téléportation n'est pas concerné.
/// - Fondu au noir quand la tête entre dans un objet du décor (on ne peut pas bloquer
///   le corps réel du joueur, alors on lui cache l'intérieur de l'objet).
/// </summary>
public class ReglagesJoueur : MonoBehaviour
{
    [Tooltip("Décoché : on ne peut attraper qu'à portée de main (dans le casque)")]
    public bool priseADistance = false;

    [Tooltip("Coché : prise à distance quand même dans l'éditeur, pour développer sans casque. N'a aucun effet dans le jeu final.")]
    public bool priseADistanceDansEditeur = true;

    [Tooltip("Rayon (m) autour des yeux qui déclenche le fondu au noir")]
    public float rayonTete = 0.12f;

    [Tooltip("Vitesse du fondu (par seconde)")]
    public float vitesseFondu = 6f;

    Camera cam;
    Material matFondu;
    float alpha;
    readonly Collider[] touches = new Collider[8];

    void Start()
    {
        foreach (var nf in GetComponentsInChildren<NearFarInteractor>(true))
            nf.enableFarCasting = priseADistance || (Application.isEditor && priseADistanceDansEditeur);

        cam = GetComponentInChildren<Camera>();
        if (cam == null) return;

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Fondu tête";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0, 0, cam.nearClipPlane + 0.02f);
        quad.transform.localScale = Vector3.one * 0.5f;
        matFondu = new Material(Shader.Find("Sprites/Default"));
        matFondu.color = new Color(0, 0, 0, 0);
        matFondu.renderQueue = 4000;
        quad.GetComponent<Renderer>().sharedMaterial = matFondu;
    }

    void LateUpdate()
    {
        if (cam == null || matFondu == null) return;
        float cible = TeteDansUnObjet() ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, cible, vitesseFondu * Time.deltaTime);
        matFondu.color = new Color(0, 0, 0, alpha);
    }

    bool TeteDansUnObjet()
    {
        int n = Physics.OverlapSphereNonAlloc(cam.transform.position, rayonTete, touches, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = touches[i];
            if (c.transform.IsChildOf(transform)) continue;                       // le joueur lui-même
            if (c.GetComponentInParent<XRGrabInteractable>() != null) continue;   // objets qu'on manipule
            return true;
        }
        return false;
    }
}
