using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Fait balancer le corps de la lanterne sous son anse quand on la porte :
/// un petit pendule qui réagit aux accélérations de la main (on va vite à droite, elle part à gauche puis revient).
/// À mettre sur la lanterne attrapable ; « pivot » = point d'accroche de l'anse, parent du corps.
/// </summary>
public class BalancementLanterne : MonoBehaviour
{
    public Transform pivot;
    [Tooltip("Longueur du pendule (m)")] public float longueur = 0.2f;
    [Tooltip("Amortissement : plus haut = s'arrête plus vite")] public float amortissement = 2.5f;
    [Tooltip("Angle max (degrés)")] public float angleMax = 55f;

    XRGrabInteractable grab;
    Vector2 angle, vitesseAngle;     // angle du pendule en radians, sur les axes X et Z du monde
    Vector3 posPrec, vitPrec;

    void Awake() => grab = GetComponent<XRGrabInteractable>();

    void Start()
    {
        posPrec = pivot.position;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 vit = (pivot.position - posPrec) / dt;
        Vector3 acc = (vit - vitPrec) / dt;
        posPrec = pivot.position;
        vitPrec = vit;

        if (grab == null || !grab.isSelected)
        {
            angle = Vector2.zero;
            vitesseAngle = Vector2.zero;
            pivot.localRotation = Quaternion.identity;
            return;
        }

        float g = 9.81f;
        Vector2 accH = new Vector2(acc.x, acc.z);
        accH = Vector2.ClampMagnitude(accH, 40f);
        Vector2 accAngle = (-g * angle - accH) / longueur - amortissement * vitesseAngle;
        vitesseAngle += accAngle * dt;
        angle += vitesseAngle * dt;
        angle = Vector2.ClampMagnitude(angle, angleMax * Mathf.Deg2Rad);

        Vector3 bas = new Vector3(Mathf.Sin(angle.x), -1f, Mathf.Sin(angle.y)).normalized;
        float lacet = transform.eulerAngles.y;
        pivot.rotation = Quaternion.FromToRotation(Vector3.down, bas) * Quaternion.Euler(0, lacet, 0);
    }
}
