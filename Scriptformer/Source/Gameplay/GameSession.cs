using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace Scriptformer.Gameplay;

/// <summary>
/// La fin obtenue quand la partie est terminée (None tant qu'elle ne l'est pas).
/// XmlEnum : le nom écrit dans les profils sauvegardés (none, good, bad), comme dans Player.xsd.
/// </summary>
public enum GameEnding
{
    [XmlEnum("none")] None,
    [XmlEnum("good")] Good,   // tous les générateurs ont été détruits
    [XmlEnum("bad")] Bad      // au moins un générateur est resté intact
}

/// <summary>
/// Une partie : l'enchaînement des niveaux, le score et la fin obtenue
/// Ne lit et n'écrit aucun fichier.
/// La progression est linéaire : les niveaux terminés sont toujours ceux AVANT le niveau en cours.
/// Il suffit donc de retenir le niveau en cours et, pour chaque niveau terminé,
/// si son générateur a été détruit. Le score se recalcule à partir de ça.
/// </summary>
public sealed class GameSession
{
    /// <summary>Nombre de niveaux de la partie (1 dans notre version).</summary>
    public const int LevelCount = 1;
    /// <summary>Points gagnés en terminant un niveau.</summary>
    public const int PointsPerLevel = 100;
    /// <summary>Points supplémentaires si le générateur du niveau a été détruit.</summary>
    public const int PointsPerGenerator = 50;
    public const int MaxScore = LevelCount * (PointsPerLevel + PointsPerGenerator);   // 150 avec un niveau

    // _generatorDestroyed[0] = niveau 1, [1] = niveau 2...
    private readonly bool[] _generatorDestroyed = new bool[LevelCount];

    /// <summary>Numéro du niveau à jouer, à partir de 1 (LevelCount + 1 quand la partie est finie).</summary>
    public int CurrentLevelNumber { get; private set; } = 1;

    /// <summary>Vrai quand tous les niveaux sont terminés.</summary>
    public bool IsFinished => CurrentLevelNumber > LevelCount;
    /// <summary>Nombre de niveaux terminés.</summary>
    public int CompletedLevelCount => CurrentLevelNumber - 1;

    /// <summary>Nom du fichier du niveau en cours, comme dans Data/Levels (Level_01.xml...).</summary>
    public string CurrentLevelFileName =>
        IsFinished ? null : $"Level_{CurrentLevelNumber:00}.xml";

    /// <summary>Nombre de générateurs détruits dans les niveaux terminés.</summary>
    public int DestroyedGeneratorCount
    {
        get
        {
            int count = 0;
            foreach (bool destroyed in _generatorDestroyed)
                if (destroyed) count++;
            return count;
        }
    }

    /// <summary>100 points par niveau terminé, 50 de plus par générateur détruit.</summary>
    public int Score => CompletedLevelCount * PointsPerLevel + DestroyedGeneratorCount * PointsPerGenerator;

    /// <summary>La fin obtenue : bonne si tous les générateurs sont détruits, mauvaise sinon (None tant que la partie continue).</summary>
    public GameEnding Ending =>
        !IsFinished ? GameEnding.None
        : DestroyedGeneratorCount == LevelCount ? GameEnding.Good
        : GameEnding.Bad;

    /// <summary>Numéros des niveaux terminés (1, 2...).</summary>
    public IReadOnlyList<int> CompletedLevels
    {
        get
        {
            var levels = new List<int>();
            for (int n = 1; n <= CompletedLevelCount; n++) levels.Add(n);
            return levels;
        }
    }

    /// <summary>Numéros des niveaux terminés dont le générateur a été détruit.</summary>
    public IReadOnlyList<int> LevelsWithDestroyedGenerator
    {
        get
        {
            var levels = new List<int>();
            for (int n = 1; n <= LevelCount; n++)
                if (_generatorDestroyed[n - 1]) levels.Add(n);
            return levels;
        }
    }

    /// <summary>Vrai si le générateur du niveau levelNumber (à partir de 1) a été détruit.</summary>
    public bool IsGeneratorDestroyed(int levelNumber)
    {
        CheckLevelNumber(levelNumber);
        return _generatorDestroyed[levelNumber - 1];
    }

    /// <summary>
    /// À appeler quand la sortie du niveau en cours est atteinte.
    /// Retient l'état du générateur, passe au niveau suivant et renvoie les points gagnés.
    /// </summary>
    public int CompleteCurrentLevel(bool generatorDestroyed)
    {
        if (IsFinished)
            throw new InvalidOperationException("La partie est déjà terminée.");

        _generatorDestroyed[CurrentLevelNumber - 1] = generatorDestroyed;
        CurrentLevelNumber++;
        return PointsPerLevel + (generatorDestroyed ? PointsPerGenerator : 0);
    }

    /// <summary>
    /// Recrée une partie à partir d'une sauvegarde. La partie reprendra au DÉBUT du niveau en cours
    /// Refuse une sauvegarde incohérente.
    /// </summary>
    public static GameSession Restore(int currentLevelNumber, IEnumerable<int> levelsWithDestroyedGenerator)
    {
        if (currentLevelNumber < 1 || currentLevelNumber > LevelCount + 1)
            throw new InvalidDataException($"Sauvegarde : niveau en cours {currentLevelNumber} invalide (1 à {LevelCount + 1}).");

        var session = new GameSession { CurrentLevelNumber = currentLevelNumber };
        foreach (int level in levelsWithDestroyedGenerator)
        {
            // un générateur ne peut être compté que dans un niveau terminé
            if (level < 1 || level >= currentLevelNumber)
                throw new InvalidDataException($"Sauvegarde : générateur du niveau {level} détruit, mais ce niveau n'est pas terminé.");
            session._generatorDestroyed[level - 1] = true;
        }
        return session;
    }

    private static void CheckLevelNumber(int levelNumber)
    {
        if (levelNumber < 1 || levelNumber > LevelCount)
            throw new ArgumentOutOfRangeException(nameof(levelNumber), $"Le numéro de niveau doit aller de 1 à {LevelCount}.");
    }
}
