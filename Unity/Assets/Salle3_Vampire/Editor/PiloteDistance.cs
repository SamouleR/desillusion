using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Outil de travail (salle 3) : permet de piloter l'éditeur sans prendre la main sur l'écran.
/// Toutes les ~1,5 s, l'éditeur regarde Unity/Commandes/commande.txt. Une commande par ligne :
///   refresh            recompile et réimporte (comme Ctrl+R)
///   menu Chemin/Menu   lance un menu (ex. menu Désillusion/Salle 3 : générer la greybox de la crypte)
///   play / stop        lance ou arrête le mode Play
/// Le résultat (et les erreurs de la console) est écrit dans Unity/Commandes/resultat.txt.
/// Le dossier Commandes est ignoré par Git. Rien ne s'exécute si le fichier n'existe pas.
/// </summary>
[InitializeOnLoad]
static class PiloteDistance
{
    static readonly string Dossier = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Commandes");
    static string Commande => Path.Combine(Dossier, "commande.txt");
    static string Resultat => Path.Combine(Dossier, "resultat.txt");
    static double prochain;

    static PiloteDistance()
    {
        Directory.CreateDirectory(Dossier);
        EditorApplication.update += Tick;
        Application.logMessageReceived += Journal;
        CompilationPipeline.assemblyCompilationFinished += (asm, msgs) =>
        {
            foreach (var m in msgs)
                if (m.type == CompilerMessageType.Error) Ecrire($"ERREUR DE COMPILATION {m.file}:{m.line} {m.message}");
        };
        Ecrire("pilote prêt (après compilation)");
    }

    static void Journal(string message, string pile, LogType type)
    {
        if (type == LogType.Log && !message.StartsWith("[")) return; // seulement nos logs « [Salle 3] » etc.
        if (type == LogType.Warning && !message.StartsWith("[")) return;
        Ecrire($"{type}: {message}" + (type == LogType.Exception || type == LogType.Error ? "\n   " + pile.Split('\n')[0] : ""));
    }

    static void Ecrire(string ligne)
    {
        try { File.AppendAllText(Resultat, $"{DateTime.Now:HH:mm:ss} {ligne}\n"); } catch { }
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < prochain) return;
        prochain = EditorApplication.timeSinceStartup + 1.5;
        if (!File.Exists(Commande)) return;
        string[] lignes;
        try { lignes = File.ReadAllLines(Commande); File.Delete(Commande); } catch { return; }
        foreach (var brut in lignes)
        {
            var l = brut.Trim();
            if (l.Length == 0) continue;
            Ecrire("> " + l);
            try
            {
                if (l == "refresh") AssetDatabase.Refresh();
                else if (l == "play") EditorApplication.isPlaying = true;
                else if (l == "stop") EditorApplication.isPlaying = false;
                else if (l.StartsWith("menu "))
                {
                    if (!EditorApplication.isPlaying && EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
                    bool ok = EditorApplication.ExecuteMenuItem(l.Substring(5));
                    Ecrire(ok ? "menu exécuté" : "menu introuvable");
                }
                else Ecrire("commande inconnue");
            }
            catch (Exception e) { Ecrire("EXCEPTION " + e.Message); }
        }
    }
}
