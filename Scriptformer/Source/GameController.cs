using System.Collections.Generic;
using System.IO;
using Scriptformer.Gameplay;
using Scriptformer.Loaders;
using Scriptformer.Models;
using Scriptformer.Scripting;

namespace Scriptformer;

/// <summary>
/// Le chef d'orchestre du jeu : il relie le niveau, le moteur de script et la partie.
/// L'interface (Game1) n'a besoin que de lui :
///   - bouton Run   -> Run(texte de l'éditeur)
///   - bouton Stop  -> Stop()
///   - bouton Reset -> Reset()
///   - à chaque frame -> Update(), puis afficher World et Message
/// </summary>
public class GameController
{
    private readonly ScriptParser _parser;
    private readonly ScriptRunner _runner;
    private bool _resultHandled;      // pour ne traiter le résultat d'une tentative qu'une seule fois

    /// <summary>La partie en cours : niveau, score et fin obtenue.</summary>
    public GameSession Session { get; }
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

    /// <summary>La commande en cours d'exécution (pour surligner sa ligne dans l'éditeur), ou null.</summary>
    public ScriptCommand CurrentCommand => _runner.CurrentCommand;

    /// <summary>Crée la partie, charge le niveau (LevelLoader) et prépare le moteur de script. dataDir est le dossier Data du jeu.</summary>
    public GameController(string dataDir)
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

        Message = "Écris ton script puis clique sur Run.";
    }

    /// <summary>Bouton Run : vérifie le script puis le lance depuis le début du niveau.</summary>
    public void Run(string scriptText)
    {
        if (Session.IsFinished)
        {
            Message = "La partie est terminée.";
            return;
        }

        ScriptParseResult result = _parser.Parse(scriptText);
        if (!result.IsValid)
        {
            // le script ne démarre pas : on montre les erreurs
            _runner.Reset();
            Errors = new List<ScriptError>(result.Errors);
            Message = "Script incorrect : " + result.Errors[0];
            return;
        }

        Errors = new List<ScriptError>();
        Attempts++;
        _resultHandled = false;
        _runner.Start(result.Commands);
        Message = "Exécution du script...";
    }

    /// <summary>Bouton Stop : fige le niveau.</summary>
    public void Stop()
    {
        if (_runner.State == ScriptRunState.Running)
        {
            _runner.Stop();
            Message = "Arrêté. Clique sur Reset pour recommencer.";
        }
    }

    /// <summary>Bouton Reset : remet le niveau à son état de départ (le script reste dans l'éditeur).</summary>
    public void Reset()
    {
        if (Session.IsFinished) return;   // on laisse l'écran de fin affiché
        _runner.Reset();
        Message = "Niveau remis à zéro.";
    }

    /// <summary>À appeler une fois par frame.</summary>
    public void Update()
    {
        _runner.Update();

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
                Message = "Bravo, sortie atteinte ! +" + points + " points.";
                if (Session.IsFinished)
                {
                    if (Session.Ending == GameEnding.Good)
                        Message += " Bonne fin : tu as détruit le générateur !";
                    else
                        Message += " Fin obtenue : le générateur est resté intact.";
                }
                break;

            case ScriptRunState.PlayerDied:
                Deaths++;
                Message = "Mort : " + DeathText(World.DeathCause) + ". Corrige ton script puis clique sur Reset.";
                break;

            case ScriptRunState.ScriptEndedWithoutExit:
                Message = "Script terminé : la sortie n'est pas atteinte. Complète ton script.";
                break;
        }
    }

    private static string DeathText(DeathCause cause)
    {
        switch (cause)
        {
            case DeathCause.Spikes: return "tombé sur des pics";
            case DeathCause.Creature: return "touché par la créature";
            case DeathCause.ElectricTrap: return "électrocuté par le piège";
            case DeathCause.Fall: return "tombé hors du niveau";
            default: return "cause inconnue";
        }
    }
}
