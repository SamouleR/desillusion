using UnityEditor;

/// <summary>La liaison avec la régie passe par le réseau : le casque doit avoir la permission Internet (Android).</summary>
static class ReglagesReseau
{
    [InitializeOnLoadMethod]
    static void Verifier()
    {
        if (!PlayerSettings.Android.forceInternetPermission)
            PlayerSettings.Android.forceInternetPermission = true;
    }
}
