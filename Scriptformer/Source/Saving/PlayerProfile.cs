using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using Scriptformer.Gameplay;

namespace Scriptformer.Saving;

/// <summary>Comment une partie s'est terminée.</summary>
public enum GameResult
{
    [XmlEnum("completed")] Completed,   // sortie atteinte
    [XmlEnum("abandoned")] Abandoned    // le joueur a quitté avant la fin
}

/// <summary>
/// Le profil d'un joueur, enregistré dans Data/Saves/Players/nom.xml avec XmlSerializer.
/// Le fichier respecte le schéma Player.xsd.
///
/// Ce que contient l'objet sérialisé :
///   - des listes : CompletedLevels et Games ;
///   - des énumérations : GameResult et GameEnding (dans chaque partie) ;
///   - des données en lecture seule : les listes (propriétés sans set : on ne peut pas
///     les remplacer, seulement les remplir) et FileName (calculé, non sauvegardé) ;
///   - des données en lecture-écriture : le nom, la date de création, les statistiques.
/// </summary>
[XmlRoot("player", Namespace = Namespace)]
public class PlayerProfile
{
    /// <summary>Le namespace des fichiers joueurs (celui de Player.xsd).</summary>
    public const string Namespace = "http://www.example.org/player";

    /// <summary>Nom du joueur : sert aussi de nom de fichier.</summary>
    [XmlAttribute("name")]
    public string Name { get; set; }

    /// <summary>Date de création du profil (sans l'heure).</summary>
    [XmlAttribute("created", DataType = "date")]
    public DateTime Created { get; set; }

    /// <summary>Les statistiques, mises à jour après chaque partie.</summary>
    [XmlElement("statistics")]
    public PlayerStatistics Statistics { get; set; } = new PlayerStatistics();

    /// <summary>Numéros des niveaux terminés au moins une fois (lecture seule : on ajoute dedans).</summary>
    [XmlArray("completedLevels")]
    [XmlArrayItem("level")]
    public List<int> CompletedLevels { get; } = new List<int>();

    /// <summary>Toutes les parties terminées ou abandonnées (lecture seule : on ajoute dedans).</summary>
    [XmlArray("games")]
    [XmlArrayItem("game")]
    public List<GameRecord> Games { get; } = new List<GameRecord>();

    /// <summary>Une partie en cours (facultatif). Le jeu ne l'écrit pas encore, mais la garde si elle existe.</summary>
    [XmlElement("savedGame")]
    public SavedGame SavedGame { get; set; }

    /// <summary>Nom du fichier du joueur (calculé, donc pas sauvegardé).</summary>
    [XmlIgnore]
    public string FileName => Name + ".xml";

    /// <summary>Ajoute une partie au profil et met les statistiques à jour.</summary>
    public void AddGame(GameRecord game)
    {
        Games.Add(game);

        Statistics.GamesPlayed++;
        Statistics.TotalScore += game.Score;
        Statistics.TotalAttempts += game.Attempts;
        Statistics.TotalDeaths += game.Deaths;
        if (game.Score > Statistics.BestScore)
            Statistics.BestScore = game.Score;

        // une partie finie = le niveau 1 est terminé (le jeu n'a qu'un niveau)
        if (game.Result == GameResult.Completed && !CompletedLevels.Contains(1))
            CompletedLevels.Add(1);
    }
}

/// <summary>Les statistiques d'un joueur (attributs de &lt;statistics&gt;).</summary>
public class PlayerStatistics
{
    /// <summary>Nombre de parties jouées (finies ou abandonnées).</summary>
    [XmlAttribute("gamesPlayed")] public int GamesPlayed { get; set; }
    /// <summary>Meilleur score obtenu.</summary>
    [XmlAttribute("bestScore")] public int BestScore { get; set; }
    /// <summary>Somme des scores de toutes les parties.</summary>
    [XmlAttribute("totalScore")] public int TotalScore { get; set; }
    /// <summary>Nombre total de scripts lancés.</summary>
    [XmlAttribute("totalAttempts")] public int TotalAttempts { get; set; }
    /// <summary>Nombre total de morts.</summary>
    [XmlAttribute("totalDeaths")] public int TotalDeaths { get; set; }
}

/// <summary>Une partie terminée ou abandonnée (élément &lt;game&gt;).</summary>
public class GameRecord
{
    /// <summary>Date et heure de la fin de la partie.</summary>
    [XmlAttribute("date")] public DateTime Date { get; set; }
    /// <summary>Score obtenu.</summary>
    [XmlAttribute("score")] public int Score { get; set; }
    /// <summary>Sortie atteinte ou partie abandonnée.</summary>
    [XmlAttribute("result")] public GameResult Result { get; set; }
    /// <summary>La fin obtenue (none si la partie est abandonnée).</summary>
    [XmlAttribute("ending")] public GameEnding Ending { get; set; }
    /// <summary>Vrai si le générateur a été détruit.</summary>
    [XmlAttribute("generatorDestroyed")] public bool GeneratorDestroyed { get; set; }
    /// <summary>Nombre de scripts lancés pendant la partie.</summary>
    [XmlAttribute("attempts")] public int Attempts { get; set; }
    /// <summary>Nombre de morts pendant la partie.</summary>
    [XmlAttribute("deaths")] public int Deaths { get; set; }
}

/// <summary>Une partie en cours, avec le script du joueur (élément &lt;savedGame&gt;).</summary>
public class SavedGame
{
    /// <summary>Début de la partie.</summary>
    [XmlAttribute("started")] public DateTime Started { get; set; }
    /// <summary>Numéro du niveau en cours.</summary>
    [XmlAttribute("level")] public int Level { get; set; }
    /// <summary>Nombre de scripts lancés.</summary>
    [XmlAttribute("attempts")] public int Attempts { get; set; }
    /// <summary>Le texte du script du joueur.</summary>
    [XmlElement("script")] public string Script { get; set; }
}

/// <summary>La liste de tous les joueurs (Data/Saves/players.xml, schéma Players.xsd).</summary>
[XmlRoot("players", Namespace = Namespace)]
public class PlayerList
{
    /// <summary>Le namespace du fichier players.xml (celui de Players.xsd).</summary>
    public const string Namespace = "http://www.example.org/players";

    /// <summary>Un élément &lt;player&gt; par joueur.</summary>
    [XmlElement("player")]
    public List<PlayerEntry> Players { get; } = new List<PlayerEntry>();
}

/// <summary>Un joueur dans players.xml : son nom et le chemin de son fichier.</summary>
public class PlayerEntry
{
    /// <summary>Nom du joueur.</summary>
    [XmlAttribute("name")] public string Name { get; set; }
    /// <summary>Chemin du fichier du joueur, depuis le dossier Saves (Players/nom.xml).</summary>
    [XmlAttribute("file")] public string File { get; set; }
}
