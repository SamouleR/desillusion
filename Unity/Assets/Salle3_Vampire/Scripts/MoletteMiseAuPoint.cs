using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Molette de mise au point (salle 3). On l'attrape et on tourne le poignet :
/// la rotation de la main autour de l'axe de la molette fait varier « Valeur » entre 0 et 1.
/// Dans l'éditeur, flèche haut / bas (ou Page haut / bas) tournent aussi la molette (tests sans casque).
/// </summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class MoletteMiseAuPoint : MonoBehaviour
{
    [Tooltip("Rotation totale (degrés) pour aller de 0 à 1")] public float courseDegres = 300f;
    [Range(0, 1)] public float valeur = 0.1f;
    [Tooltip("Partie visuelle qui tourne")] public Transform visuel;
    [Tooltip("Déplacement vertical de la main (m) pour aller de 0 à 1")] public float courseMain = 0.25f;

    public float Valeur => valeur;

    XRSimpleInteractable interactable;
    Vector3 refPrec;
    float hauteurPrec;
    bool enMain;
    float dernierCran;
    [Tooltip("Tic mécanique à chaque cran")] public AudioSource sonCran;

    void Awake() => interactable = GetComponent<XRSimpleInteractable>();

    void Update()
    {
        float delta = 0f;

        if (interactable.isSelected && interactable.firstInteractorSelecting != null)
        {
            Transform main = interactable.firstInteractorSelecting.GetAttachTransform(interactable);
            Vector3 axe = transform.forward;
            Vector3 refActuelle = Vector3.ProjectOnPlane(main.up, axe);
            if (enMain && refActuelle.sqrMagnitude > 0.0001f && refPrec.sqrMagnitude > 0.0001f)
                delta = Vector3.SignedAngle(refPrec, refActuelle, axe);
            if (enMain)
                delta += (main.position.y - hauteurPrec) / courseMain * courseDegres;
            refPrec = refActuelle;
            hauteurPrec = main.position.y;
            enMain = true;
        }
        else enMain = false;

#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.pageUpKey.isPressed || k.upArrowKey.isPressed || k.numpadPlusKey.isPressed) delta += 90f * Time.deltaTime;
            if (k.pageDownKey.isPressed || k.downArrowKey.isPressed || k.numpadMinusKey.isPressed) delta -= 90f * Time.deltaTime;
        }
#endif
        if (Mathf.Approximately(delta, 0f)) return;
        Regler(valeur + delta / courseDegres);

    }

    public void Regler(float v)
    {
        valeur = Mathf.Clamp01(v);
        if (visuel != null) visuel.localRotation = Quaternion.Euler(0, 0, valeur * courseDegres);

        // petit « cran » dans la manette tous les 0,05
        if (Mathf.Abs(valeur - dernierCran) >= 0.05f)
        {
            dernierCran = valeur;
#if UNITY_EDITOR
            Debug.Log($"[Salle 3] Molette : {valeur:0.00}");
#endif
            if (interactable.firstInteractorSelecting is XRBaseInputInteractor m) m.SendHapticImpulse(0.15f, 0.03f);
            if (sonCran != null) { sonCran.pitch = Random.Range(0.92f, 1.08f); sonCran.Play(); }
        }
    }
}
