using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Carnet de progression partagé par les 4 salles.
/// Il survit aux changements de scène. Pour l'instant il ne stocke que des identifiants
/// (ex. "prehistoire", "vampire") : l'affichage viendra plus tard.
/// Utilisation depuis n'importe quel script : Carnet.Ajouter("vampire");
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
    }

    public static bool Contient(string id) => Instance != null && Instance.entrees.Contains(id);
}
