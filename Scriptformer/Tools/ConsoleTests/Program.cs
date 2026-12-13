using System;
using System.IO;
using Scriptformer;
using Scriptformer.Gameplay;
using Scriptformer.Loaders;
using Scriptformer.Models;
using Scriptformer.Saving;
using Scriptformer.Scripting;
using System.Xml;
using System.Xml.Schema;

// ===================================================================================
//  Programme console de test (sans graphiques).
//  Il fait jouer le cœur du jeu et le moteur de script sur le vrai niveau,
//  et affiche OK ou ERREUR pour chaque test.
//
//  À lancer depuis le dossier Scriptformer :  dotnet run --project Tools/ConsoleTests
// ===================================================================================

int ok = 0;
int failed = 0;

// Affiche le résultat d'un test
void Check(string name, bool success, string detail)
{
    if (success)
    {
        ok++;
        Console.WriteLine("  [OK]     " + name);
    }
    else
    {
        failed++;
        Console.WriteLine("  [ERREUR] " + name + "  ->  " + detail);
    }
}

string dataDir = FindDataDirectory();
if (dataDir == null)
{
    Console.WriteLine("Dossier Data introuvable : lancez le programme depuis le dossier Scriptformer.");
    return 1;
}
string schemas = Path.Combine(dataDir, "Schemas");
LevelLoader loader = new LevelLoader(Path.Combine(schemas, "Level.xsd"), Path.Combine(schemas, "tileset.xsd"));
ScriptParser parser = new ScriptParser(Path.Combine(schemas, "Script.xsd"));


// ---------------------------------------------------------------- 1. Le niveau
Console.WriteLine("1. Chargement du niveau (XmlReader + XSD)");
var (level, tileset) = loader.Load(Path.Combine(dataDir, "Levels", "Level_01.xml"));
GameWorld world = new GameWorld(level, tileset);
Check("le niveau fait 20 x 15 cases", world.Grid.Width == 20 && world.Grid.Height == 15, world.Grid.Width + " x " + world.Grid.Height);
Check("il contient 1 créature et 1 piège", world.Creatures.Count == 1 && world.Hazards.Count == 1, "");
Check("le personnage démarre en x = 1, posé au sol", world.Player.X == 1 && world.Player.IsOnGround, "x = " + world.Player.X);


// ---------------------------------------------------------------- 2. Le personnage
Console.WriteLine("2. Le personnage");
for (int i = 0; i < 15; i++)          // 15 frames de marche = 1 case (4 cases par seconde)
{
    world.MovePlayer(Player.WalkSpeed);
    world.Update();
}
Check("15 frames de marche = 1 case", MathF.Abs(world.Player.X - 2) < 0.01f, "x = " + world.Player.X);

world.Reset();
world.MovePlayer(-5);
Check("le mur de gauche bloque le personnage", world.Player.X == 1, "x = " + world.Player.X);

world.Reset();
bool jumped = world.PlayerJump();
world.Update();
Check("il peut sauter dès la première frame", jumped && !world.Player.IsOnGround, "");
Check("il ne peut pas sauter une 2e fois en l'air", world.PlayerJump() == false, "");

world.Reset();
world.PlayerCrouch();
Check("baissé, il ne fait plus qu'une case de haut", world.Player.Height == 1, "hauteur = " + world.Player.Height);


// ---------------------------------------------------------------- 3. La créature
Console.WriteLine("3. La créature");
world.Reset();
Creature creature = world.Creatures[0];
float startX = creature.X;
for (int i = 0; i < 60; i++) world.Update();      // 1 seconde
Check("elle avance de 1 case en 1 seconde", MathF.Abs(creature.X - (startX + 1)) < 0.01f, "x = " + creature.X);
for (int i = 0; i < 180; i++) world.Update();     // encore 3 secondes : un aller-retour complet
Check("elle revient à sa place après un aller-retour (4 s)", MathF.Abs(creature.X - startX) < 0.01f, "x = " + creature.X);


// ---------------------------------------------------------------- 4. Générateur et piège
Console.WriteLine("4. Le générateur et le piège électronique");
world.Reset();
Check("le piège est actif au départ", world.Hazards[0].IsActive, "");
Check("interact de loin ne fait rien", world.PlayerInteract() == false && !world.Generator.IsDestroyed, "");


// ---------------------------------------------------------------- 5. Le moteur de script
Console.WriteLine("5. Le moteur de script (XSD + DOM/XPath)");
ScriptParseResult good = parser.Parse(File.ReadAllText(Path.Combine(dataDir, "Scripts", "example.xml")));
Check("l'exemple de la spécification est valide (5 commandes)", good.IsValid && good.Commands.Count == 5, "");
Check("la 1re commande est <right distance=\"3\"/>", good.Commands[0].ToString() == "<right distance=\"3\"/>", good.Commands[0].ToString());

ScriptParseResult bad = parser.Parse(Script("<fly/>"));
Check("une commande inconnue est refusée", !bad.IsValid, "");
bad = parser.Parse(Script("<right distance=\"0\"/>"));
Check("distance=\"0\" est refusée", !bad.IsValid, "");
bad = parser.Parse("<script><jump/></script>");
Check("un script sans namespace est refusé", !bad.IsValid, "");

ScriptRunner runner = new ScriptRunner(world);
runner.Start(parser.Parse(Script("<right distance=\"10\"/>")).Commands);
RunToTheEnd(runner);
Check("foncer à droite : mort sur les pics", runner.State == ScriptRunState.PlayerDied && world.DeathCause == DeathCause.Spikes, runner.State + " " + world.DeathCause);

string demo = "<right distance=\"1\"/><jump/><wait frames=\"15\"/><right distance=\"4\"/>"
            + "<jump/><right distance=\"3\"/><wait frames=\"60\"/>";
runner.Start(parser.Parse(Script(demo)).Commands);
RunToTheEnd(runner);
Check("script de démo : plateforme, pics sautés, s'arrête avant la créature",
      runner.State == ScriptRunState.ScriptEndedWithoutExit && MathF.Abs(world.Player.X - 9) < 0.01f, runner.State + " x = " + world.Player.X);
int firstFrame = world.Frame;
runner.Start(parser.Parse(Script(demo)).Commands);
RunToTheEnd(runner);
Check("le même script donne exactement le même résultat", world.Frame == firstFrame, firstFrame + " / " + world.Frame);


// ---------------------------------------------------------------- 6. La partie
Console.WriteLine("6. La partie (score et fin)");
GameSession session = new GameSession();
session.CompleteCurrentLevel(true);
Check("sortie + générateur détruit = 150 points, bonne fin", session.Score == 150 && session.Ending == GameEnding.Good, "score = " + session.Score);
session = new GameSession();
session.CompleteCurrentLevel(false);
Check("sortie sans le générateur = 100 points, mauvaise fin", session.Score == 100 && session.Ending == GameEnding.Bad, "score = " + session.Score);


// ---------------------------------------------------------------- 7. Le vrai niveau peut être terminé
Console.WriteLine("7. Le niveau 1 peut être terminé (Data/Scripts/solution.xml)");
GameController realGame = new GameController(dataDir);
realGame.Run(File.ReadAllText(Path.Combine(dataDir, "Scripts", "solution.xml")));
for (int i = 0; i < 3000 && realGame.State == ScriptRunState.Running; i++) realGame.Update();
Check("la solution atteint la sortie avec le générateur détruit (150 points)",
      realGame.State == ScriptRunState.LevelCompleted && realGame.Session.Score == 150, realGame.Message);


// ---------------------------------------------------------------- 8. Le contrôleur (une partie complète)
Console.WriteLine("8. Le contrôleur : une partie complète");
// copie du dossier Data avec un niveau facile : générateur en x = 3, sortie en x = 5
string easyData = Path.Combine(Path.GetTempPath(), "scriptformer_tests");
if (Directory.Exists(easyData)) Directory.Delete(easyData, true);     // repartir d'une copie propre
CopyDirectory(dataDir, easyData);
string levelFile = Path.Combine(easyData, "Levels", "Level_01.xml");
string text = File.ReadAllText(levelFile);
text = text.Replace("x=\"16\" y=\"12\"", "x=\"3\" y=\"12\"");      // le générateur
text = text.Replace("x=\"18\" y=\"12\"", "x=\"5\" y=\"12\"");      // la sortie
File.WriteAllText(levelFile, text);

GameController controller = new GameController(easyData);
controller.Run(Script("<jump/><fly/>"));
Check("script faux : le contrôleur affiche l'erreur", controller.Errors.Count > 0 && controller.State == ScriptRunState.Ready, controller.Message);
controller.Run(Script("<right distance=\"1\"/><interact/><right distance=\"3\"/>"));
for (int i = 0; i < 600; i++) controller.Update();
Check("générateur détruit puis sortie : partie gagnée, 150 points", controller.Session.IsFinished && controller.Session.Score == 150, controller.Message);
Console.WriteLine("           message affiché : " + controller.Message);


// ---------------------------------------------------------------- 9. La sérialisation (XmlSerializer)
Console.WriteLine("9. La sérialisation des profils (XmlSerializer)");
string testSaves = Path.Combine(easyData, "Saves");      // copie de Data/Saves : on peut écrire dedans

// lire un profil écrit à la main (désérialisation)
PlayerProfile willy = SaveManager.LoadOrCreate(Path.Combine(dataDir, "Saves"), "Willy");
Check("lire Willy.xml : 3 parties, record 150, partie en cours", willy.Games.Count == 3 && willy.Statistics.BestScore == 150 && willy.SavedGame != null,
      willy.Games.Count + " parties");
Check("les énumérations sont relues (ending=\"bad\", result=\"abandoned\")",
      willy.Games[0].Ending == GameEnding.Bad && willy.Games[1].Result == GameResult.Abandoned, "");

// créer, enregistrer puis relire un profil
PlayerProfile tester = SaveManager.LoadOrCreate(testSaves, "Testeur");
Check("un nouveau joueur a un profil vide", tester.Games.Count == 0 && tester.Statistics.GamesPlayed == 0, "");
tester.AddGame(new GameRecord { Date = new DateTime(2026, 12, 13, 10, 0, 0), Score = 150, Result = GameResult.Completed,
                                Ending = GameEnding.Good, GeneratorDestroyed = true, Attempts = 3, Deaths = 2 });
SaveManager.Save(testSaves, tester);
PlayerProfile reloaded = SaveManager.LoadOrCreate(testSaves, "Testeur");
Check("enregistrer puis relire : mêmes données", reloaded.Games.Count == 1 && reloaded.Games[0].Ending == GameEnding.Good
      && reloaded.Statistics.BestScore == 150 && reloaded.Statistics.TotalDeaths == 2 && reloaded.CompletedLevels.Contains(1), "");
Check("le fichier écrit respecte Player.xsd", ValidateFile(SaveManager.ProfilePath(testSaves, "Testeur"), "Player.xsd") == 0, "");
Check("le joueur est ajouté dans players.xml (qui respecte Players.xsd)",
      File.ReadAllText(Path.Combine(testSaves, "players.xml")).Contains("Players/Testeur.xml")
      && ValidateFile(Path.Combine(testSaves, "players.xml"), "Players.xsd") == 0, "");
Check("un nom avec un espace est refusé", !SaveManager.IsValidName("Mon Nom") && SaveManager.IsValidName("Yahia_2"), "");
File.WriteAllText(SaveManager.ProfilePath(testSaves, "Casse"), "<player><oups");   // un profil abîmé
GameController broken = new GameController(easyData, testSaves, "Casse");
Check("un profil abîmé n'empêche pas de jouer (pas de sauvegarde, message)",
      broken.Profile == null && broken.Message.Contains("Profil illisible"), broken.Message);

// le contrôleur enregistre la partie finie, puis une partie abandonnée
GameController saving = new GameController(easyData, testSaves, "Testeur2");
saving.Run(Script("<right distance=\"1\"/><interact/><right distance=\"3\"/>"));
for (int i = 0; i < 600; i++) saving.Update();
PlayerProfile saved = SaveManager.LoadOrCreate(testSaves, "Testeur2");
Check("partie gagnée : enregistrée dans Testeur2.xml (150 points, bonne fin)",
      saved.Games.Count == 1 && saved.Games[0].Score == 150 && saved.Games[0].Ending == GameEnding.Good, saving.Message);
saving.Reset();                                          // nouvelle partie
saving.Run(Script("<wait frames=\"5\"/>"));
saving.SaveAbandonedGame();                              // le joueur quitte le jeu
saved = SaveManager.LoadOrCreate(testSaves, "Testeur2");
Check("quitter en cours de partie : partie abandonnée enregistrée",
      saved.Games.Count == 2 && saved.Games[1].Result == GameResult.Abandoned && saved.Statistics.GamesPlayed == 2, "");


// ---------------------------------------------------------------- Bilan
Console.WriteLine();
Console.WriteLine("Bilan : " + ok + " test(s) réussi(s), " + failed + " en erreur.");
return failed == 0 ? 0 : 1;


// =================================================================== petits outils

// Valide un fichier avec un schéma de Data/Schemas ; renvoie le nombre d'erreurs
int ValidateFile(string xmlPath, string schemaFile)
{
    int errors = 0;
    XmlReaderSettings settings = new XmlReaderSettings { ValidationType = ValidationType.Schema };
    settings.Schemas.Add(null, Path.Combine(schemas, schemaFile));
    settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
    settings.ValidationEventHandler += (_, e) => { errors++; Console.WriteLine("           " + e.Message); };
    using XmlReader reader = XmlReader.Create(xmlPath, settings);
    while (reader.Read()) { }
    return errors;
}

// Entoure des commandes avec la balise <script> et son namespace
string Script(string commands)
{
    return "<script xmlns=\"" + ScriptParser.ScriptNamespace + "\">" + commands + "</script>";
}

// Fait tourner le script jusqu'au résultat (au maximum 3000 frames)
void RunToTheEnd(ScriptRunner r)
{
    for (int i = 0; i < 3000 && r.State == ScriptRunState.Running; i++)
        r.Update();
}

// Cherche le dossier Data en remontant depuis le dossier courant
string FindDataDirectory()
{
    DirectoryInfo dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir != null)
    {
        string candidate = Path.Combine(dir.FullName, "Data");
        if (Directory.Exists(Path.Combine(candidate, "Levels")))
            return candidate;
        dir = dir.Parent;
    }
    return null;
}

// Copie un dossier et ses sous-dossiers
void CopyDirectory(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (string file in Directory.GetFiles(source))
        File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
    foreach (string folder in Directory.GetDirectories(source))
        CopyDirectory(folder, Path.Combine(target, Path.GetFileName(folder)));
}
