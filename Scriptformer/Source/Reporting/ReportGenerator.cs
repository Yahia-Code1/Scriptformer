using System.Xml;
using System.Xml.Xsl;

namespace Scriptformer.Reporting;

/// <summary>
/// Applique une feuille XSLT à un fichier XML et écrit le résultat dans un fichier.
/// </summary>
public static class ReportGenerator
{
    /// <summary>Applique la feuille XSLT xslFile au fichier xmlFile et écrit le résultat dans outputFile.</summary>
    public static void Transform(string xslFile, string xmlFile, string outputFile)
    {
        // 1. Charger la feuille XSLT.
        //    true = autoriser la fonction document() (GamesIndex.xsl s'en sert pour ouvrir les fichiers joueurs)
        XslCompiledTransform xslt = new XslCompiledTransform();
        xslt.Load(xslFile, new XsltSettings(true, false), new XmlUrlResolver());

        // 2. Ouvrir le XML d'entrée et le fichier de sortie, puis transformer.
        //    Le XmlUrlResolver permet à document() d'ouvrir les autres fichiers.
        using (XmlReader input = XmlReader.Create(xmlFile))
        using (XmlWriter output = XmlWriter.Create(outputFile, xslt.OutputSettings))
        {
            xslt.Transform(input, null, output, new XmlUrlResolver());
        }
    }
}
