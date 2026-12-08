#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Outil de développement (éditeur et builds de développement seulement, absent du jeu final) :
/// règle à quelle distance de la main les objets pris sont tenus. Utile au simulateur XR sur PC,
/// où la « main » est placée loin devant la caméra.
/// Touches : + (ou =) pour éloigner, - pour rapprocher, 0 pour revenir au réglage d'origine.
/// Le réglage est gardé d'une partie à l'autre (PlayerPrefs) et s'affiche en haut à gauche de la vue Game.
/// </summary>
public class ReglageDistancePrise : MonoBehaviour
{
    const string Cle = "Desillusion.DistancePrise";
    [Tooltip("Décalage (m) du point de prise vers l'avant de la main : négatif = plus près de soi")]
    public float decalage;
    public float pas = 0.05f;

    readonly Dictionary<Transform, Vector3> origines = new Dictionary<Transform, Vector3>();
    float affichage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Creer()
    {
        if (FindFirstObjectByType<ReglageDistancePrise>() != null) return;
        var go = new GameObject("Réglage distance de prise (dev)");
        DontDestroyOnLoad(go);
        go.AddComponent<ReglageDistancePrise>();
    }

    void Awake() => decalage = PlayerPrefs.GetFloat(Cle, 0f);

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            float avant = decalage;
            if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) decalage += pas;
            if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) decalage -= pas;
            if (k.digit0Key.wasPressedThisFrame || k.numpad0Key.wasPressedThisFrame) decalage = 0f;
            decalage = Mathf.Clamp(decalage, -1.5f, 1.5f);
            if (!Mathf.Approximately(avant, decalage))
            {
                PlayerPrefs.SetFloat(Cle, decalage);
                affichage = 2.5f;
                Debug.Log($"[Dev] Distance de prise : {decalage:+0.00;-0.00;0} m");
            }
        }
#endif
        foreach (var i in FindObjectsByType<XRBaseInteractor>(FindObjectsSortMode.None))
        {
            if (i is XRSocketInteractor) continue;
            var t = i.attachTransform;
            if (t == null || t == i.transform) continue;
            if (!origines.ContainsKey(t)) origines[t] = t.localPosition;
            t.localPosition = origines[t] + Vector3.forward * decalage;
        }
        affichage -= Time.deltaTime;
    }

    void OnGUI()
    {
        if (affichage <= 0f) return;
        GUI.Label(new Rect(10, 10, 420, 24), $"Distance de prise : {decalage:+0.00;-0.00;0} m   (+ / - / 0)");
    }
}
#endif
