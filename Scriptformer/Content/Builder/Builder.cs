// Programme du Content Builder de MonoGame : il compile les images et les polices
// du dossier Content/Assets en fichiers .xnb utilisés par le jeu.

using Microsoft.Xna.Framework.Content.Pipeline;
using MonoGame.Framework.Content.Pipeline.Builder;

var builder = new Builder();

// les paramètres viennent de la compilation du jeu (voir Content/BuildContent.targets)
if (args.Length > 0)
    builder.Run(args);

else
{
    // sans paramètre : affiche seulement l'aide
    builder.Run(new ContentBuilderParams { Mode = ContentBuilderMode.None });
}

return builder.FailedToBuild > 0 ? -1 : 0;


public class Builder : ContentBuilder
{
    public override IContentCollection GetContentCollection()
    {
        var content = new ContentCollection();

        // les images (pixel art 16x16) et les deux polices
        content.Include<WildcardRule>("*.png");
        content.Include<WildcardRule>("*.spritefont");
        return content;
    }
}
