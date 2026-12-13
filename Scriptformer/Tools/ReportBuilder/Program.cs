using System;
using System.IO;
using System.Xml;
using Scriptformer.Reporting;

// Génère les 3 rapports XSLT.
// À lancer depuis le dossier Scriptformer :  dotnet run --project Tools/ReportBuilder

string xslt = "Data/Xslt/";
string saves = "Data/Saves/";
Directory.CreateDirectory("Reports");

// XSLT 2 : la liste de toutes les parties
ReportGenerator.Transform(xslt + "GamesIndex.xsl", saves + "players.xml", saves + "games.xml");
Console.WriteLine("généré : Data/Saves/games.xml");

// XSLT 3 : les meilleurs scores (à partir de la liste fabriquée juste avant)
ReportGenerator.Transform(xslt + "HighScores.xsl", saves + "games.xml", "Reports/HighScores.html");
Console.WriteLine("généré : Reports/HighScores.html");

// XSLT 1 : une page par joueur. La liste des joueurs est lue dans players.xml avec DOM + XPath.
XmlDocument players = new XmlDocument();
players.Load(saves + "players.xml");
XmlNamespaceManager ns = new XmlNamespaceManager(players.NameTable);
ns.AddNamespace("ps", "http://www.example.org/players");

foreach (XmlElement player in players.SelectNodes("/ps:players/ps:player", ns))
{
    string name = player.GetAttribute("name");
    string file = player.GetAttribute("file");          // par exemple Players/Willy.xml
    ReportGenerator.Transform(xslt + "PlayerPage.xsl", saves + file, "Reports/Player_" + name + ".html");
    Console.WriteLine("généré : Reports/Player_" + name + ".html");
}
