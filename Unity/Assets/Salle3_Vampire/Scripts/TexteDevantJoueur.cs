using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Affiche une phrase devant le joueur (intro, aides). Le texte reste fixe dans la pièce
/// là où il apparaît (plus confortable en VR qu'un texte collé à la tête), puis s'efface.
/// Utilisation : TexteDevantJoueur.Afficher("...", 6f);
/// </summary>
public class TexteDevantJoueur : MonoBehaviour
{
    static TexteDevantJoueur instance;
    TextMeshPro tmp;
    Coroutine cycle;

    public static void Afficher(string texte, float duree = 6f, Color? couleur = null)
    {
        if (instance == null)
        {
            instance = new GameObject("Texte devant le joueur").AddComponent<TexteDevantJoueur>();
            instance.Creer();
        }
        instance.Montrer(texte, duree, couleur ?? new Color(0.85f, 0.9f, 1f));
    }

    public static void Cacher()
    {
        if (instance == null) return;
        if (instance.cycle != null) instance.StopCoroutine(instance.cycle);
        instance.tmp.alpha = 0f;
    }

    void Creer()
    {
        tmp = gameObject.AddComponent<TextMeshPro>();
        tmp.fontSize = 0.45f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(1.1f, 0.5f);
        tmp.fontStyle = FontStyles.Italic;
        tmp.alpha = 0f;
    }

    void Montrer(string texte, float duree, Color couleur)
    {
        if (cycle != null) StopCoroutine(cycle);
        tmp.text = texte;
        tmp.color = new Color(couleur.r, couleur.g, couleur.b, 0f);
        Placer();
        cycle = StartCoroutine(Cycle(duree));
    }

    void Placer()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var t = cam.transform;
        var devant = Vector3.ProjectOnPlane(t.forward, Vector3.up);
        if (devant.sqrMagnitude < 0.01f) devant = Vector3.ProjectOnPlane(t.up, Vector3.up);
        devant.Normalize();
        transform.position = t.position + devant * 1.1f + Vector3.down * 0.15f;
        transform.rotation = Quaternion.LookRotation(transform.position - t.position);
    }

    IEnumerator Cycle(float duree)
    {
        for (float a = 0; a < 1f; a += Time.deltaTime / 0.5f) { tmp.alpha = a; yield return null; }
        tmp.alpha = 1f;
        yield return new WaitForSeconds(duree);
        for (float a = 1f; a > 0; a -= Time.deltaTime / 0.8f) { tmp.alpha = a; yield return null; }
        tmp.alpha = 0f;
    }
}
