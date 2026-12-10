using System;
using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>&lt;wait frames="n"/&gt; : ne rien faire pendant n frames (60 frames = 1 seconde).</summary>
public class WaitCommand : ScriptCommand
{
    private int _framesLeft;

    public int Frames { get; }

    public WaitCommand(int frames, int lineNumber) : base(lineNumber)
    {
        if (frames <= 0)
            throw new ArgumentOutOfRangeException(nameof(frames), "Le nombre de frames doit être un entier positif.");
        Frames = frames;
        Reset();
    }

    public override void Reset() => _framesLeft = Frames;

    public override CommandStatus Step(GameWorld world)
    {
        // on n'appelle aucune action : la gravité et les créatures continuent dans world.Update()
        _framesLeft--;
        return _framesLeft == 0 ? CommandStatus.Finished : CommandStatus.Running;
    }

    public override string ToString() => $"<wait frames=\"{Frames}\"/>";
}