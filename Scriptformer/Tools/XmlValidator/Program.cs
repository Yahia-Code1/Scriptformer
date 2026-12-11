using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Schema;

namespace Scriptformer.Tools;

/// <summary>
/// Programme de validation des documents XML de Scriptformer.
///
/// 1. Il charge tous les schémas de Data/Schemas et vérifie qu'ils sont corrects.
/// 2. Pour chaque fichier .xml à contrôler, il lit le namespace de la racine,
///    choisit le schéma dont le targetNamespace correspond, et valide le document.
///
/// Utilisation (depuis le dossier Scriptformer) :
///   dotnet run --project Tools/XmlValidator                        -> tout le dossier Data
///   dotnet run --project Tools/XmlValidator -- Data/Levels x.xml    -> seulement ces dossiers / fichiers
///
/// Code de sortie : 0 si tout est valide, 1 sinon (utilisable dans un script).
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        string dataDir = FindDataDirectory();
        if (dataDir == null)
        {
            Console.WriteLine("ERREUR : dossier Data introuvable. Lancez le programme depuis le dossier Scriptformer.");
            return 1;
        }
        string schemaDir = Path.Combine(dataDir, "Schemas");
        Console.WriteLine($"Schémas : {schemaDir}");
        Console.WriteLine();

        // ---------- 1. Les schémas ----------
        Console.WriteLine("== Schémas XSD ==");
        Dictionary<string, string> schemaByNamespace = LoadSchemas(schemaDir, out int badSchemas);
        Console.WriteLine();

        // ---------- 2. Les documents ----------
        Console.WriteLine("== Documents XML ==");
        List<string> files = CollectXmlFiles(args.Length > 0 ? args : new[] { dataDir });
        int valid = 0, invalid = 0;
        foreach (string file in files)
        {
            List<string> errors = ValidateDocument(file, schemaByNamespace, out string schemaName);
            if (errors.Count == 0)
            {
                valid++;
                Console.WriteLine($"  OK      {Relative(file)}  (schéma {schemaName})");
            }
            else
            {
                invalid++;
                Console.WriteLine($"  ERREUR  {Relative(file)}");
                foreach (string error in errors)
                    Console.WriteLine($"            - {error}");
            }
        }

        // ---------- 3. Le bilan ----------
        Console.WriteLine();
        Console.WriteLine($"Bilan : {valid} document(s) valide(s), {invalid} invalide(s), {badSchemas} schéma(s) incorrect(s).");
        return invalid == 0 && badSchemas == 0 ? 0 : 1;
    }

    /// <summary>
    /// Compile chaque .xsd séparément (pour signaler un schéma faux) et
    /// renvoie le dictionnaire : targetNamespace -> chemin du schéma.
    /// </summary>
    private static Dictionary<string, string> LoadSchemas(string schemaDir, out int badSchemas)
    {
        var result = new Dictionary<string, string>();
        badSchemas = 0;

        foreach (string xsdPath in Directory.EnumerateFiles(schemaDir, "*.xsd").OrderBy(p => p))
        {
            var errors = new List<string>();
            string targetNamespace = null;
            try
            {
                targetNamespace = ReadRootAttribute(xsdPath, "targetNamespace") ?? "";
                var set = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };   // pour les include éventuels
                set.ValidationEventHandler += (_, e) => errors.Add(Describe(e));
                set.Add(targetNamespace, xsdPath);
                set.Compile();
            }
            catch (Exception e) when (e is XmlException or XmlSchemaException)
            {
                errors.Add(e.Message);
            }

            if (errors.Count > 0)
            {
                badSchemas++;
                Console.WriteLine($"  ERREUR  {Path.GetFileName(xsdPath)}");
                foreach (string error in errors) Console.WriteLine($"            - {error}");
            }
            else if (result.ContainsKey(targetNamespace))
            {
                badSchemas++;
                Console.WriteLine($"  ERREUR  {Path.GetFileName(xsdPath)} : le namespace '{targetNamespace}' est déjà utilisé par {Path.GetFileName(result[targetNamespace])}");
            }
            else
            {
                result[targetNamespace] = xsdPath;
                Console.WriteLine($"  OK      {Path.GetFileName(xsdPath)}  ->  {targetNamespace}");
            }
        }
        return result;
    }

    /// <summary>Valide un document contre le schéma de son namespace. Renvoie la liste des erreurs.</summary>
    private static List<string> ValidateDocument(string xmlPath, Dictionary<string, string> schemaByNamespace, out string schemaName)
    {
        var errors = new List<string>();
        schemaName = null;

        // 1. Quel est le namespace de la racine ? (lecture sans validation)
        string rootNamespace;
        try
        {
            using XmlReader probe = XmlReader.Create(xmlPath, SafeSettings());
            probe.MoveToContent();
            rootNamespace = probe.NamespaceURI;
        }
        catch (XmlException e)
        {
            errors.Add($"XML mal formé, ligne {e.LineNumber}, colonne {e.LinePosition} : {e.Message}");
            return errors;
        }

        if (!schemaByNamespace.TryGetValue(rootNamespace, out string xsdPath))
        {
            errors.Add(rootNamespace == ""
                ? "la racine n'a pas de namespace : impossible de savoir quel schéma utiliser."
                : $"aucun schéma de Data/Schemas n'a pour targetNamespace '{rootNamespace}'.");
            return errors;
        }
        schemaName = Path.GetFileName(xsdPath);

        // 2. Validation complète contre ce schéma
        XmlReaderSettings settings = SafeSettings();
        settings.ValidationType = ValidationType.Schema;
        settings.Schemas.Add(rootNamespace, xsdPath);
        // les avertissements signalent les éléments qu'aucun schéma ne décrit : on les compte comme erreurs
        settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
        settings.ValidationEventHandler += (_, e) => errors.Add(Describe(e));

        try
        {
            using XmlReader reader = XmlReader.Create(xmlPath, settings);
            while (reader.Read()) { }   // lire tout le document déclenche la validation
        }
        catch (XmlException e)
        {
            errors.Add($"XML mal formé, ligne {e.LineNumber}, colonne {e.LinePosition} : {e.Message}");
        }
        return errors;
    }

    // ================= Petits outils =================

    /// <summary>Réglages sûrs : pas de DTD, pas de téléchargement de fichiers externes.</summary>
    private static XmlReaderSettings SafeSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null
    };

    private static string ReadRootAttribute(string path, string attributeName)
    {
        using XmlReader reader = XmlReader.Create(path, SafeSettings());
        reader.MoveToContent();
        return reader.GetAttribute(attributeName);
    }

    private static string Describe(ValidationEventArgs e)
    {
        string kind = e.Severity == XmlSeverityType.Warning ? "avertissement" : "erreur";
        return e.Exception != null && e.Exception.LineNumber > 0
            ? $"ligne {e.Exception.LineNumber}, colonne {e.Exception.LinePosition} ({kind}) : {e.Message}"
            : $"({kind}) {e.Message}";
    }

    /// <summary>Les arguments peuvent être des fichiers ou des dossiers (parcourus récursivement).</summary>
    private static List<string> CollectXmlFiles(IEnumerable<string> paths)
    {
        var files = new List<string>();
        foreach (string path in paths)
        {
            if (Directory.Exists(path))
                files.AddRange(Directory.EnumerateFiles(path, "*.xml", SearchOption.AllDirectories).OrderBy(p => p));
            else if (File.Exists(path))
                files.Add(Path.GetFullPath(path));
            else
                Console.WriteLine($"  (ignoré : '{path}' n'existe pas)");
        }
        return files;
    }

    /// <summary>Cherche un dossier Data contenant Schemas, en remontant depuis le dossier courant puis depuis l'exécutable.</summary>
    private static string FindDataDirectory()
    {
        foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            DirectoryInfo dir = new(start);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "Data");
                if (Directory.Exists(Path.Combine(candidate, "Schemas")))
                    return candidate;
                dir = dir.Parent;
            }
        }
        return null;
    }

    private static string Relative(string path) => Path.GetRelativePath(Directory.GetCurrentDirectory(), path);
}
