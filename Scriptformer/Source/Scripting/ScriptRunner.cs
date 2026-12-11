using System;
using System.Collections.Generic;
using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>Où en est l'exécution du script (ce que l'interface affiche).</summary>
public enum ScriptRunState
{
    Ready,                  // rien ne tourne : niveau dans son état initial, en attente de Run
    Running,                // le script s'exécute
    Stopped,                // arrêté par le joueur (bouton Stop) : le niveau est figé
    LevelCompleted,         // la sortie est atteinte
    PlayerDied,             // le personnage est mort (la cause est dans World.DeathCause)
    ScriptEndedWithoutExit  // plus de commandes, personnage posé au sol, sortie non atteinte
}

/// <summary>
/// Exécute les commandes une par une, frame par frame, sur le GameWorld.
/// C'est lui qui fait avancer le monde : à appeler une fois par frame (Update de MonoGame).
///
/// Boutons de l'interface :  Run -> Start(commandes)   Stop -> Stop()   Reset -> Reset()
/// </summary>
public class ScriptRunner
{
    private List<ScriptCommand> _commands = new();
    private int _index;                       // position de la commande en cours dans la liste

    /// <summary>Le niveau sur lequel agissent les commandes.</summary>
    public GameWorld World { get; }
    /// <summary>Où en est l'exécution du script.</summary>
    public ScriptRunState State { get; private set; } = ScriptRunState.Ready;
    /// <summary>Les commandes en cours d'exécution.</summary>
    public IReadOnlyList<ScriptCommand> Commands => _commands;

    /// <summary>La commande en cours (pour la surligner dans l'éditeur), ou null.</summary>
    public ScriptCommand CurrentCommand =>
        State == ScriptRunState.Running && _index < _commands.Count ? _commands[_index] : null;

    /// <summary>Vrai quand la tentative a un résultat (réussite, mort, ou script fini sans sortie).</summary>
    public bool HasResult => State is ScriptRunState.LevelCompleted
                                   or ScriptRunState.PlayerDied
                                   or ScriptRunState.ScriptEndedWithoutExit;

    /// <summary>Crée l'exécuteur pour ce niveau.</summary>
    public ScriptRunner(GameWorld world)
    {
        World = world ?? throw new ArgumentNullException(nameof(world));
    }

    /// <summary>Bouton Run : repart TOUJOURS du début du niveau, puis lance les commandes.</summary>
    public void Start(IReadOnlyList<ScriptCommand> commands)
    {
        _commands = new List<ScriptCommand>(commands);
        Reset();
        State = ScriptRunState.Running;
    }

    /// <summary>Bouton Stop : fige le niveau dans son état actuel.</summary>
    public void Stop()
    {
        if (State == ScriptRunState.Running)
            State = ScriptRunState.Stopped;
    }

    /// <summary>Bouton Reset (et après une mort) : niveau et commandes reviennent à l'état initial.</summary>
    public void Reset()
    {
        World.Reset();
        foreach (ScriptCommand command in _commands)
            command.Reset();
        _index = 0;
        State = ScriptRunState.Ready;
    }

    /// <summary>Une frame : les commandes agissent, puis le monde avance, puis on regarde si c'est fini.</summary>
    public void Update()
    {
        if (State != ScriptRunState.Running) return;   // le monde ne bouge que pendant l'exécution

        RunCommands();
        World.Update();
        CheckEnd();
    }

    private void RunCommands()
    {
        while (_index < _commands.Count)
        {
            CommandStatus status = _commands[_index].Step(World);
            if (status == CommandStatus.Running) return;      // elle continue à la frame suivante
            _index++;
            if (status == CommandStatus.Finished) return;     // elle a utilisé la frame
            // FinishedInstantly : on enchaîne la commande suivante dans la même frame
        }
    }

    private void CheckEnd()
    {
        if (World.State == LevelState.Completed) { State = ScriptRunState.LevelCompleted; return; }
        if (World.State == LevelState.Dead)      { State = ScriptRunState.PlayerDied; return; }

        // Plus de commandes : on attend que le personnage soit posé,
        // car un saut lancé à la fin du script peut encore l'amener sur la sortie.
        if (_index >= _commands.Count && World.Player.IsOnGround)
            State = ScriptRunState.ScriptEndedWithoutExit;
    }
}