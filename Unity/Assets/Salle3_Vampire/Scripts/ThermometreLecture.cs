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
        TexteDevantJoueur.Afficher("Le thermomètre indique -8 °C.\nIl gèle dans cette crypte.", 4f);
        Debug.Log("[Salle 3] Thermomètre lu : -8 °C.");
    }
}
