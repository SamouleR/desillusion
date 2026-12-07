using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Liaison casque -> PC de régie, sur le réseau local (UDP). Créée toute seule au lancement : rien à poser dans les scènes.
/// Le casque envoie : entrée dans une salle, chaque découverte du carnet, un signe de vie toutes les 2 s.
/// Il reçoit : « reset » (visiteur suivant, retour à la salle 1) et « aller » (tests, aller à une salle).
/// Adresse du PC : apprise toute seule (annonce de la régie), sinon envoi en broadcast sur le réseau,
/// sinon l'adresse fixe « ipRegie » (à remplir si le réseau bloque le broadcast).
/// </summary>
public class LiaisonRegie : MonoBehaviour
{
    public const int PortEvenements = 9050, PortAnnonce = 9051, PortCommandes = 9052;

    [Tooltip("Adresse IP du PC de régie, si la détection automatique ne marche pas sur ce réseau")]
    public string ipRegie = "";
    public float intervallePresence = 2f;

    [Serializable]
    class Message { public string type; public string salle; public string id; public string scene; public int port; }

    UdpClient envoi, ecouteCommandes, ecouteAnnonce;
    Thread filCommandes, filAnnonce;
    readonly ConcurrentQueue<Message> aTraiter = new ConcurrentQueue<Message>();
    volatile string ipConnue;
    float prochainePresence;

    public static LiaisonRegie Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Creer()
    {
        if (Instance != null) return;
        var go = new GameObject("Liaison régie");
        DontDestroyOnLoad(go);
        go.AddComponent<LiaisonRegie>();
    }

    void Awake()
    {
        Instance = this;
        if (Application.isEditor && string.IsNullOrEmpty(ipRegie)) ipRegie = "127.0.0.1"; // régie sur le même PC
        try
        {
            envoi = new UdpClient { EnableBroadcast = true };
            ecouteCommandes = new UdpClient(PortCommandes);
            filCommandes = new Thread(() => Ecouter(ecouteCommandes, false)) { IsBackground = true };
            filCommandes.Start();
            ecouteAnnonce = new UdpClient();
            ecouteAnnonce.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            ecouteAnnonce.Client.Bind(new IPEndPoint(IPAddress.Any, PortAnnonce));
            filAnnonce = new Thread(() => Ecouter(ecouteAnnonce, true)) { IsBackground = true };
            filAnnonce.Start();
        }
        catch (Exception e) { Debug.LogWarning("[Régie] Réseau indisponible : " + e.Message); }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += SceneChargee;
        Carnet.EntreeAjoutee += Decouverte;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= SceneChargee;
        Carnet.EntreeAjoutee -= Decouverte;
    }

    void Start() => Envoyer(new Message { type = "salle", salle = SceneManager.GetActiveScene().name });

    void SceneChargee(Scene s, LoadSceneMode mode) => Envoyer(new Message { type = "salle", salle = s.name });
    void Decouverte(string id) => Envoyer(new Message { type = "carnet", id = id });

    void Update()
    {
        if (Time.unscaledTime >= prochainePresence)
        {
            prochainePresence = Time.unscaledTime + intervallePresence;
            Envoyer(new Message { type = "present", salle = SceneManager.GetActiveScene().name });
        }
        while (aTraiter.TryDequeue(out var m)) Executer(m);
    }

    void Executer(Message m)
    {
        Debug.Log($"[Régie] Commande reçue : {m.type} {m.scene}");
        if (m.type == "reset")
        {
            Carnet.Vider();
            Envoyer(new Message { type = "reset" });
            SceneManager.LoadScene(0);
        }
        else if (m.type == "aller" && !string.IsNullOrEmpty(m.scene))
            SceneManager.LoadScene(m.scene);
    }

    public void Envoyer(object msg)
    {
        if (envoi == null) return;
        var data = Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg));
        string cible = !string.IsNullOrEmpty(ipConnue) ? ipConnue : ipRegie;
        try
        {
            if (!string.IsNullOrEmpty(cible)) envoi.Send(data, data.Length, cible, PortEvenements);
            else envoi.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, PortEvenements));
        }
        catch (Exception e) { Debug.LogWarning("[Régie] Envoi impossible : " + e.Message); }
    }

    void Ecouter(UdpClient client, bool annonce)
    {
        var de = new IPEndPoint(IPAddress.Any, 0);
        while (true)
        {
            try
            {
                var data = client.Receive(ref de);
                var m = JsonUtility.FromJson<Message>(Encoding.UTF8.GetString(data));
                if (m == null) continue;
                if (annonce) { if (m.type == "regie") ipConnue = de.Address.ToString(); }
                else { ipConnue = de.Address.ToString(); aTraiter.Enqueue(m); }
            }
            catch (ObjectDisposedException) { return; }
            catch (SocketException) { return; }
            catch (Exception) { /* message illisible : on ignore */ }
        }
    }

    void OnDestroy()
    {
        envoi?.Close();
        ecouteCommandes?.Close();
        ecouteAnnonce?.Close();
    }
}
