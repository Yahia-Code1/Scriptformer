using System;
using System.Collections.Generic;
using System.IO;
using Scriptformer.Gameplay;
using Scriptformer.Loaders;
using Scriptformer.Models;
using Scriptformer.Saving;
using Scriptformer.Scripting;

namespace Scriptformer;

/// <summary>
/// Le chef d'orchestre du jeu : il relie le niveau, le moteur de script et la partie.
/// L'interface (Game1) n'a besoin que de lui :
///   - bouton Run   -> Run(texte du fichier de script)
///   - bouton Stop  -> Stop()
///   - bouton Reset -> Reset()
///   - à chaque frame -> Update(), puis afficher World et Message
/// </summary>
public class GameController
{
    private readonly ScriptParser _parser;
    private readonly ScriptRunner _runner;
    private bool _resultHandled;      // pour ne traiter le résultat d'une tentative qu'une seule fois
    private bool _generatorWasDestroyed;  // pour annoncer une seule fois la destruction du générateur
    private readonly string _savesDir;    // dossier Data/Saves (null : pas de sauvegarde)

    /// <summary>La partie en cours : niveau, score et fin obtenue.</summary>
    public GameSession Session { get; private set; }
    /// <summary>Le niveau « vivant », que l'interface dessine.</summary>
    public GameWorld World { get; }

    /// <summary>Le texte à afficher au joueur (erreur, mort, réussite...).</summary>
    public string Message { get; private set; }

    /// <summary>Les erreurs du dernier script refusé (vide si le script était correct).</summary>
    public List<ScriptError> Errors { get; private set; } = new List<ScriptError>();

    /// <summary>Statistiques de la partie, utiles pour la sauvegarde du joueur.</summary>
    public int Attempts { get; private set; }
    /// <summary>Nombre de morts pendant la partie.</summary>
    public int Deaths { get; private set; }

    /// <summary>Où en est l'exécution du script (prêt, en cours, arrêté, résultat).</summary>
    public ScriptRunState State => _runner.State;

    /// <summary>La commande en cours d'exécution (affichée dans le panneau), ou null.</summary>
    public ScriptCommand CurrentCommand => _runner.CurrentCommand;

    /// <summary>Le profil du joueur, sauvegardé à la fin de chaque partie (null si on ne sauvegarde pas).</summary>
    public PlayerProfile Profile { get; }

    /// <summary>
    /// Crée la partie, charge le niveau (LevelLoader) et prépare le moteur de script. dataDir est le dossier Data du jeu.
    /// Si savesDir et playerName sont donnés, le profil du joueur est chargé (ou créé) et les parties seront sauvegardées.
    /// </summary>
    public GameController(string dataDir, string savesDir = null, string playerName = null)
    {
        string schemas = Path.Combine(dataDir, "Schemas");

        // 1. La partie : elle sait quel niveau jouer
        Session = new GameSession();

        // 2. Le niveau, lu avec le LevelLoader (XmlReader + XSD)
        LevelLoader loader = new LevelLoader(Path.Combine(schemas, "Level.xsd"), Path.Combine(schemas, "tileset.xsd"));
        var (level, tileset) = loader.Load(Path.Combine(dataDir, "Levels", Session.CurrentLevelFileName));
        World = new GameWorld(level, tileset);

        // 3. Le moteur de script
        _parser = new ScriptParser(Path.Combine(schemas, "Script.xsd"));
        _runner = new ScriptRunner(World);

        Message = "Bienvenue ! Écris ton script dans Data/Scripts/example.xml puis clique sur Run.";

        // 4. Le profil du joueur (XmlSerializer). Un fichier abîmé ne doit pas empêcher de jouer.
        if (savesDir != null && playerName != null)
        {
            try
            {
                Profile = SaveManager.LoadOrCreate(savesDir, playerName);
                _savesDir = savesDir;
            }
            catch (Exception e)
            {
                Message += "\nProfil illisible, la partie ne sera pas sauvegardée : " + e.Message;
            }
        }
    }

    /// <summary>Bouton Run : vérifie le script puis le lance depuis le début du niveau.</summary>
    public void Run(string scriptText)
    {
        if (Session.IsFinished)
        {
            Message = "La partie est terminée. Clique sur Reset pour commencer une nouvelle partie.";
            return;
        }

        ScriptParseResult result = _parser.Parse(scriptText);
        if (!result.IsValid)
        {
            // le script ne démarre pas : on montre les erreurs
            _runner.Reset();
            Errors = new List<ScriptError>(result.Errors);
            Message = "Script refusé (" + result.Errors.Count + " erreur(s)) : corrige le fichier puis clique sur Run.\n"
                      + result.Errors[0];
            return;
        }

        Errors = new List<ScriptError>();
        Attempts++;
        _resultHandled = false;
        _generatorWasDestroyed = false;
        _runner.Start(result.Commands);
        Message = "C'est parti ! Tentative n°" + Attempts + " : le personnage exécute tes "
                  + result.Commands.Count + " commandes.";
    }

    /// <summary>Bouton Stop : fige le niveau.</summary>
    public void Stop()
    {
        if (_runner.State == ScriptRunState.Running)
        {
            _runner.Stop();
            Message = "Script arrêté : le niveau est figé. Clique sur Run pour relancer ou sur Reset pour tout remettre en place.";
        }
    }

    /// <summary>
    /// Bouton Reset : remet le niveau à son état de départ (le script reste dans le fichier).
    /// Si la partie est terminée, on commence une nouvelle partie (score remis à 0).
    /// </summary>
    public void Reset()
    {
        _runner.Reset();
        if (Session.IsFinished)
        {
            Session = new GameSession();
            Attempts = 0;
            Deaths = 0;
            Message = "Nouvelle partie ! Le score repart de 0. Clique sur Run pour lancer ton script.";
            return;
        }
        Message = "Niveau remis à zéro. Modifie ton script si besoin puis clique sur Run.";
    }

    /// <summary>À appeler une fois par frame.</summary>
    public void Update()
    {
        _runner.Update();

        // le générateur vient d'être détruit pendant l'exécution : on le signale
        if (World.Generator.IsDestroyed && !_generatorWasDestroyed)
        {
            _generatorWasDestroyed = true;
            Message = "Générateur détruit ! Les pièges électriques sont coupés : la voie est libre.";
        }

        // un résultat vient d'arriver : on le traite une seule fois
        if (_runner.HasResult && !_resultHandled)
        {
            _resultHandled = true;
            HandleResult();
        }
    }

    private void HandleResult()
    {
        switch (_runner.State)
        {
            case ScriptRunState.LevelCompleted:
                bool generatorDestroyed = World.Generator.IsDestroyed;
                int points = Session.CompleteCurrentLevel(generatorDestroyed);
                if (!Session.IsFinished)
                    Message = "Niveau terminé ! +" + points + " points.";
                else if (Session.Ending == GameEnding.Good)
                    Message = "BONNE FIN ! Tu es sorti du château et le générateur est détruit : +" + points
                              + " points. Clique sur Reset pour rejouer.";
                else
                    Message = "MAUVAISE FIN... Tu es sorti, mais le générateur fonctionne toujours : +" + points
                              + " points. Détruis-le avec <interact/> pour la bonne fin. Clique sur Reset pour rejouer.";
                if (Session.IsFinished && Profile != null)
                    Message += "\n" + SaveGame(GameResult.Completed);
                break;

            case ScriptRunState.PlayerDied:
                Deaths++;
                Message = "WASTED ! " + DeathText(World.DeathCause) + " Corrige ton script puis clique sur Run pour réessayer.";
                break;

            case ScriptRunState.ScriptEndedWithoutExit:
                Message = "Le script est fini, mais la sortie n'est pas atteinte. Ajoute des commandes puis clique sur Run.";
                break;
        }
    }

    /// <summary>
    /// À appeler quand le joueur quitte le jeu : une partie commencée mais pas finie
    /// est enregistrée comme abandonnée.
    /// </summary>
    public void SaveAbandonedGame()
    {
        if (Profile != null && !Session.IsFinished && Attempts > 0)
            SaveGame(GameResult.Abandoned);
    }

    // Ajoute la partie au profil, puis écrit le profil (XmlSerializer). Renvoie un message pour le joueur.
    private string SaveGame(GameResult result)
    {
        if (Profile == null) return "";

        // la date sans les millisecondes : 2026-12-13T05:01:15
        DateTime now = DateTime.Now;
        var game = new GameRecord
        {
            Date = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second),
            Score = Session.Score,
            Result = result,
            Ending = Session.Ending,
            GeneratorDestroyed = Session.DestroyedGeneratorCount > 0,
            Attempts = Attempts,
            Deaths = Deaths
        };
        Profile.AddGame(game);

        try
        {
            SaveManager.Save(_savesDir, Profile);
            return "Partie enregistrée dans le profil de " + Profile.Name + ".";
        }
        catch (Exception e)
        {
            // une sauvegarde ratée ne doit pas faire planter le jeu
            return "Sauvegarde impossible : " + e.Message;
        }
    }

    /// <summary>Explique au joueur ce qui l'a tué.</summary>
    public static string DeathText(DeathCause cause)
    {
        switch (cause)
        {
            case DeathCause.Spikes: return "Tu es tombé sur les pics.";
            case DeathCause.Creature: return "La créature t'a attrapé.";
            case DeathCause.ElectricTrap: return "Le piège électrique t'a grillé (astuce : détruis le générateur).";
            case DeathCause.Fall: return "Tu es tombé hors du niveau.";
            default: return "Cause inconnue.";
        }
    }
}
