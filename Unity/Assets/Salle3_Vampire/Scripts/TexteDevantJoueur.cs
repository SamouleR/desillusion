using System.Collections;
using UnityEngine;

/// <summary>
/// Affiche une phrase sur parchemin devant le joueur (intro, aides). Le parchemin reste fixe dans la pièce
/// là où il apparaît (plus confortable en VR qu'un texte collé à la tête), puis s'efface.
/// Utilisation : TexteDevantJoueur.Afficher("...", 6f);
/// </summary>
public class TexteDevantJoueur : MonoBehaviour
{
    static TexteDevantJoueur instance;
    Parchemin parchemin;
    Coroutine cycle;

    public static void Afficher(string texte, float duree = 6f, Color? couleur = null, bool animer = true)
    {
        if (instance == null)
        {
            instance = new GameObject("Texte devant le joueur").AddComponent<TexteDevantJoueur>();
            instance.parchemin = Parchemin.Creer(instance.transform, Vector3.zero, "", 0.6f, 0.42f);
        }
        instance.Montrer(texte, duree, animer);
    }

    public static void Cacher()
    {
        if (instance == null) return;
        if (instance.cycle != null) instance.StopCoroutine(instance.cycle);
        instance.parchemin.Cacher(0.3f);
    }

    void Montrer(string texte, float duree, bool animer)
    {
        if (cycle != null) StopCoroutine(cycle);
        Placer();
        parchemin.gameObject.SetActive(true);
        parchemin.Ecrire(texte, false);
        parchemin.Montrer(animer);
        float tempsEcriture = animer ? texte.Length / parchemin.lettresParSeconde : 0f;
        cycle = StartCoroutine(Cycle(duree + tempsEcriture));
    }

    void Placer()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var t = cam.transform;
        var devant = Vector3.ProjectOnPlane(t.forward, Vector3.up);
        if (devant.sqrMagnitude < 0.01f) devant = Vector3.ProjectOnPlane(t.up, Vector3.up);
        devant.Normalize();
        transform.position = t.position + devant * 1.0f + Vector3.down * 0.2f;
        transform.rotation = Quaternion.LookRotation(devant);
    }

    IEnumerator Cycle(float duree)
    {
        yield return new WaitForSeconds(duree);
        parchemin.Cacher(0.8f);
    }
}
