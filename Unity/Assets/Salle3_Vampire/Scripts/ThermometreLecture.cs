using UnityEngine;

/// <summary>
/// Thermomètre de la salle 3 : pas besoin de cliquer. Quand le joueur s'approche et le regarde,
/// il lit lui-même la colonne rouge sur l'échelle (-8 °C) et l'indice est noté dans le carnet.
/// </summary>
public class ThermometreLecture : MonoBehaviour
{
    public string idCarnet = "vampire_froid";
    [Tooltip("Distance tête - thermomètre (m) pour pouvoir lire l'échelle")] public float distanceLecture = 1.1f;
    [Tooltip("Angle max (degrés) entre le regard et le thermomètre")] public float angleLecture = 30f;
    public float tempsLecture = 0.8f;
    [Tooltip("Bruitage de givre (et voix off si présente) quand le joueur lit -8 °C : pas de texte")] public AudioSource sonLecture;
    public AudioSource voixOff;

    float temps;
    bool lu;

    void Update()
    {
        if (lu) return;
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 vers = transform.position - cam.transform.position;
        bool regarde = vers.magnitude <= distanceLecture && Vector3.Angle(cam.transform.forward, vers) <= angleLecture;
        temps = regarde ? temps + Time.deltaTime : 0f;
        if (temps < tempsLecture) return;
        lu = true;
        Carnet.Ajouter(idCarnet);
        if (sonLecture != null) sonLecture.Play();
        if (voixOff != null && voixOff.clip != null) voixOff.PlayDelayed(0.4f);
        Debug.Log("[Salle 3] Thermomètre lu : -8 °C.");
    }
}
