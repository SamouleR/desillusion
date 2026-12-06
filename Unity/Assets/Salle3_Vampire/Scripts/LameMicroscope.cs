using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Lame de verre (salle 3). Elle devient « préparée » quand on frotte le mouchoir dessus :
/// les deux objets se touchent et bougent l'un par rapport à l'autre pendant « dureeFrottement » secondes.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class LameMicroscope : MonoBehaviour
{
    public Transform mouchoir;
    public float distanceContact = 0.08f;
    public float vitesseMin = 0.05f;
    public float dureeFrottement = 1.5f;
    public Color couleurPreparee = new Color(0.85f, 0.35f, 0.45f);

    public bool Preparee { get; private set; }

    float temps;
    Vector3 posRelPrec;
    Renderer rend;
    XRGrabInteractable grab;
    XRGrabInteractable grabMouchoir;

    void Awake()
    {
        rend = GetComponentInChildren<Renderer>();
        grab = GetComponent<XRGrabInteractable>();
        if (mouchoir != null) grabMouchoir = mouchoir.GetComponentInParent<XRGrabInteractable>();
    }

    void Update()
    {
        if (Preparee || mouchoir == null) return;

        Vector3 rel = mouchoir.position - transform.position;
        float vitesse = (rel - posRelPrec).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        posRelPrec = rel;

        bool unDesDeuxEnMain = grab.isSelected || (grabMouchoir != null && grabMouchoir.isSelected);
        if (unDesDeuxEnMain && rel.magnitude <= distanceContact && vitesse >= vitesseMin)
        {
            temps += Time.deltaTime;
            if (Time.frameCount % 15 == 0) Vibrer(0.15f, 0.05f);
            if (temps >= dureeFrottement) Preparer();
        }
    }

    void Preparer()
    {
        Preparee = true;
        if (rend != null)
        {
            var bloc = new MaterialPropertyBlock();
            rend.GetPropertyBlock(bloc);
            bloc.SetColor("_BaseColor", couleurPreparee);
            bloc.SetColor("_Color", couleurPreparee);
            rend.SetPropertyBlock(bloc);
        }
        Vibrer(0.6f, 0.2f);
        Carnet.Ajouter("vampire_lame_preparee");
        Debug.Log("[Salle 3] Lame préparée avec le mouchoir du frère.");
    }

    void Vibrer(float force, float duree)
    {
        if (grab.firstInteractorSelecting is XRBaseInputInteractor a) a.SendHapticImpulse(force, duree);
        if (grabMouchoir != null && grabMouchoir.firstInteractorSelecting is XRBaseInputInteractor b) b.SendHapticImpulse(force, duree);
    }
}
