using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;

namespace Scriptformer.Saving;

/// <summary>
/// Lit et écrit les profils des joueurs avec XmlSerializer (sérialisation XML).
/// savesDir est le dossier Data/Saves :
///   - Data/Saves/Players/nom.xml : le profil d'un joueur (PlayerProfile) ;
///   - Data/Saves/players.xml    : la liste des joueurs (PlayerList), lue par les feuilles XSLT.
/// </summary>
public static class SaveManager
{
    /// <summary>Vrai si le nom est accepté par Player.xsd : 1 à 20 lettres, chiffres, - ou _.</summary>
    public static bool IsValidName(string name) =>
        name != null && Regex.IsMatch(name, "^[A-Za-z0-9_-]{1,20}$");

    /// <summary>Charge le profil du joueur, ou en crée un nouveau (vide) s'il n'existe pas encore.</summary>
    public static PlayerProfile LoadOrCreate(string savesDir, string playerName)
    {
        if (!IsValidName(playerName))
            throw new ArgumentException("Nom de joueur invalide : lettres, chiffres, - et _ seulement (20 au maximum).", nameof(playerName));

        string path = ProfilePath(savesDir, playerName);
        if (File.Exists(path))
            return Load<PlayerProfile>(path, PlayerProfile.Namespace);

        return new PlayerProfile { Name = playerName, Created = DateTime.Today };
    }

    /// <summary>Enregistre le profil, puis ajoute le joueur dans players.xml s'il n'y est pas encore.</summary>
    public static void Save(string savesDir, PlayerProfile profile)
    {
        Directory.CreateDirectory(Path.Combine(savesDir, "Players"));
        Write(ProfilePath(savesDir, profile.Name), profile, PlayerProfile.Namespace);

        string listPath = Path.Combine(savesDir, "players.xml");
        PlayerList list = File.Exists(listPath) ? Load<PlayerList>(listPath, PlayerList.Namespace) : new PlayerList();
        if (!list.Players.Exists(p => p.Name == profile.Name))
        {
            list.Players.Add(new PlayerEntry { Name = profile.Name, File = "Players/" + profile.FileName });
            Write(listPath, list, PlayerList.Namespace);
        }
    }

    /// <summary>Chemin du fichier d'un joueur.</summary>
    public static string ProfilePath(string savesDir, string playerName) =>
        Path.Combine(savesDir, "Players", playerName + ".xml");

    // Désérialisation : fichier XML -> objet.
    private static T Load<T>(string path, string ns)
    {
        var serializer = new XmlSerializer(typeof(T), ns);
        using XmlReader reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return (T)serializer.Deserialize(reader);
    }

    // Sérialisation : objet -> fichier XML (indenté, sans les préfixes xsi/xsd ajoutés par défaut).
    private static void Write<T>(string path, T value, string ns)
    {
        var serializer = new XmlSerializer(typeof(T), ns);
        var namespaces = new XmlSerializerNamespaces();
        namespaces.Add("", ns);
        using XmlWriter writer = XmlWriter.Create(path, new XmlWriterSettings { Indent = true });
        serializer.Serialize(writer, value, namespaces);
    }
}
