using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Schema;
using Scriptformer.Models;

namespace Scriptformer.Scripting;

/// <summary>
/// Transforme le texte XML écrit par le joueur en une liste de commandes.
///
/// Deux passes :
///   1. XmlReader + XSD : vérifier le script et noter la ligne de chaque commande ;
///   2. DOM + XPath     : retrouver les commandes et lire leurs attributs.
/// </summary>
public sealed class ScriptParser
{
    public const string ScriptNamespace = "http://www.example.org/script";

    private readonly XmlSchemaSet _schemas = new();

    /// <summary>Charge le schéma Script.xsd utilisé pour vérifier les scripts.</summary>
    public ScriptParser(string schemaPath)
    {
        if (!File.Exists(schemaPath))
            throw new FileNotFoundException("Schéma des scripts introuvable.", schemaPath);
        _schemas.Add(ScriptNamespace, schemaPath);
        _schemas.Compile();
    }

    /// <summary>Vérifie le texte du joueur avec le XSD puis le lit avec DOM et XPath. Renvoie les commandes, ou la liste des erreurs avec leur ligne.</summary>
    public ScriptParseResult Parse(string scriptText)
    {
        // ---------- Passe 1 : validation (et lignes des commandes) ----------
        var errors = new List<ScriptError>();
        List<int> commandLines = Validate(scriptText, errors);
        if (errors.Count > 0)
            return ScriptParseResult.Failure(errors);

        // ---------- Passe 2 : DOM + XPath ----------
        var doc = new XmlDocument { XmlResolver = null };
        doc.LoadXml(scriptText);

        var nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace("sc", ScriptNamespace);

        // toutes les commandes = tous les éléments enfants de la racine, dans l'ordre du document
        XmlNodeList commandNodes = doc.SelectNodes("/sc:script/*", nsmgr);

        var commands = new List<ScriptCommand>();
        for (int i = 0; i < commandNodes.Count; i++)
        {
            var element = (XmlElement)commandNodes[i];
            commands.Add(CreateCommand(element, commandLines[i]));
        }
        return ScriptParseResult.Success(commands);
    }

    /// <summary>
    /// Lit tout le texte avec un XmlReader qui valide contre le XSD.
    /// Remplit la liste d'erreurs, et renvoie la ligne de chaque commande (éléments de profondeur 1).
    /// </summary>
    private List<int> Validate(string scriptText, List<ScriptError> errors)
    {
        var lines = new List<int>();
        var settings = new XmlReaderSettings
        {
            ValidationType = ValidationType.Schema,
            Schemas = _schemas,
            // sans ça, un script SANS namespace ne serait pas vérifié du tout
            ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };
        bool namespaceErrorReported = false;
        settings.ValidationEventHandler += (_, e) =>
        {
            if (e.Severity == XmlSeverityType.Warning)
            {
                // avertissement = « aucun schéma pour cette balise » : le namespace est absent ou faux.
                // Il arrive pour chaque balise : on ne le signale qu'une fois.
                if (namespaceErrorReported) return;
                namespaceErrorReported = true;
                errors.Add(new ScriptError(e.Exception?.LineNumber ?? 0,
                    $"La racine doit être <script xmlns=\"{ScriptNamespace}\">."));
                return;
            }
            errors.Add(new ScriptError(e.Exception?.LineNumber ?? 0, e.Message));
        };

        try
        {
            using var reader = XmlReader.Create(new StringReader(scriptText), settings);
            var lineInfo = (IXmlLineInfo)reader;
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element && reader.Depth == 1)
                    lines.Add(lineInfo.LineNumber);
            }
        }
        catch (XmlException e)
        {
            // XML mal formé (balise non fermée, < oublié...) : la lecture s'arrête là
            errors.Add(new ScriptError(e.LineNumber, e.Message));
        }
        return lines;
    }

    /// <summary>Une balise -> l'objet commande correspondant.</summary>
    private static ScriptCommand CreateCommand(XmlElement element, int line)
    {
        switch (element.LocalName)
        {
            case "left":     return new MoveCommand(Direction.Left, ReadInt(element, "distance"), line);
            case "right":    return new MoveCommand(Direction.Right, ReadInt(element, "distance"), line);
            case "wait":     return new WaitCommand(ReadInt(element, "frames"), line);
            case "jump":     return new JumpCommand(line);
            case "crouch":   return new CrouchCommand(line);
            case "stand":    return new StandCommand(line);
            case "interact": return new InteractCommand(line);
            default:
                // impossible si le XSD est respecté, mais on préfère une erreur claire à un oubli silencieux
                throw new InvalidOperationException($"Ligne {line} : commande inconnue <{element.LocalName}>.");
        }
    }

    private static int ReadInt(XmlElement element, string attributeName) =>
        int.Parse(element.GetAttribute(attributeName), CultureInfo.InvariantCulture);
}