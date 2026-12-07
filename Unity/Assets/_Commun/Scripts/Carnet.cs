using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Carnet de progression partagé par les 4 salles.
/// Il survit aux changements de scène et stocke des identifiants (ex. "prehistoire", "vampire").
/// Utilisation depuis n'importe quel script : Carnet.Ajouter("vampire");
/// Affichage (CarnetVisuel, bouton X) : seules les entrées décrites avec Carnet.Decrire(...) apparaissent
/// dans le carnet du joueur, rangées par salle. Carnet.Objectif = ce que le joueur doit faire maintenant.
/// </summary>
public class Carnet : MonoBehaviour
{
    public static Carnet Instance { get; private set; }

    /// <summary>Appelé à chaque nouvelle découverte (pour l'UI, le son, etc.).</summary>
    public static event Action<string> EntreeAjoutee;

    readonly List<string> entrees = new List<string>();
    public IReadOnlyList<string> Entrees => entrees;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public static void Ajouter(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (Instance == null) new GameObject("Carnet").AddComponent<Carnet>();
        if (Instance.entrees.Contains(id)) return;

        Instance.entrees.Add(id);
        Debug.Log($"[Carnet] Nouvelle entrée : {id}");
        EntreeAjoutee?.Invoke(id);
    }

    /// <summary>Vide le carnet (reset entre deux visiteurs).</summary>
    public static void Vider()
    {
        if (Instance != null) Instance.entrees.Clear();
        objectif = "";
    }

    public static bool Contient(string id) => Instance != null && Instance.entrees.Contains(id);

    // ---------- textes affichés dans le carnet du joueur ----------

    public struct Description { public string salle; public string texte; }
    static readonly Dictionary<string, Description> descriptions = new Dictionary<string, Description>();

    /// <summary>Texte affiché dans le carnet quand l'entrée « id » est trouvée. À appeler au début de chaque salle.</summary>
    public static void Decrire(string id, string salle, string texte)
    {
        descriptions[id] = new Description { salle = salle, texte = texte };
        if (!ordreDescriptions.Contains(id)) ordreDescriptions.Add(id);
        SalleCourante = salle;
    }

    static readonly List<string> ordreDescriptions = new List<string>();
    /// <summary>Identifiants décrits, dans l'ordre où les salles les ont déclarés.</summary>
    public static IReadOnlyList<string> OrdreDescriptions => ordreDescriptions;
    /// <summary>Nom de la salle en cours (la dernière qui a décrit ses entrées).</summary>
    public static string SalleCourante { get; private set; } = "";

    public static bool Decrite(string id, out Description d) => descriptions.TryGetValue(id, out d);

    /// <summary>Ce que le joueur doit faire maintenant (une ligne, affichée en bas de la page du carnet).</summary>
    public static string Objectif
    {
        get => objectif;
        set { if (objectif == value) return; objectif = value; ObjectifChange?.Invoke(value); }
    }
    static string objectif = "";
    public static event Action<string> ObjectifChange;
}
