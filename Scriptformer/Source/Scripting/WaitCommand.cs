using System;
using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>&lt;wait frames="n"/&gt; : ne rien faire pendant n frames (60 frames = 1 seconde).</summary>
public class WaitCommand : ScriptCommand
{
    private int _framesLeft;

    /// <summary>Nombre de frames à attendre (60 frames = 1 seconde).</summary>
    public int Frames { get; }

    /// <summary>Crée la commande. Refuse un nombre de frames nul ou négatif.</summary>
    public WaitCommand(int frames, int lineNumber) : base(lineNumber)
    {
        if (frames <= 0)
            throw new ArgumentOutOfRangeException(nameof(frames), "Le nombre de frames doit être un entier positif.");
        Frames = frames;
        Reset();
    }

    /// <summary>Remet à zéro le compte à rebours, pour une nouvelle tentative.</summary>
    public override void Reset() => _framesLeft = Frames;

    /// <summary>Décompte une frame sans rien faire. Finie quand le compte arrive à zéro.</summary>
    public override CommandStatus Step(GameWorld world)
    {
        // on n'appelle aucune action : la gravité et les créatures continuent dans world.Update()
        _framesLeft--;
        return _framesLeft == 0 ? CommandStatus.Finished : CommandStatus.Running;
    }

    /// <summary>Redonne la balise XML de la commande.</summary>
    public override string ToString() => $"<wait frames=\"{Frames}\"/>";
}