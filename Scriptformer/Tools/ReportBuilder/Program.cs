using System;
using System.IO;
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

// XSLT 1 : une page par joueur
ReportGenerator.Transform(xslt + "PlayerPage.xsl", saves + "Players/Willy.xml", "Reports/Player_Willy.html");
Console.WriteLine("généré : Reports/Player_Willy.html");
ReportGenerator.Transform(xslt + "PlayerPage.xsl", saves + "Players/Yahia.xml", "Reports/Player_Yahia.html");
Console.WriteLine("généré : Reports/Player_Yahia.html");
