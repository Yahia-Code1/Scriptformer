using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Scriptformer.UI;

/// <summary>Un bouton cliquable dessiné avec un rectangle et un texte (Run, Stop, Reset).</summary>
public class Button
{
    /// <summary>La zone du bouton, en pixels.</summary>
    public Rectangle Area { get; }
    /// <summary>Le texte écrit sur le bouton.</summary>
    public string Label { get; }
    /// <summary>La couleur du bouton.</summary>
    public Color Color { get; }
    /// <summary>Faux si le bouton ne sert à rien pour l'instant : il est alors grisé.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Crée un bouton à une position donnée.</summary>
    public Button(Rectangle area, string label, Color color)
    {
        Area = area;
        Label = label;
        Color = color;
    }

    /// <summary>Vrai si on vient de cliquer sur le bouton (le bouton de la souris vient d'être enfoncé dessus).</summary>
    public bool IsClicked(MouseState mouse, MouseState previousMouse)
    {
        bool justPressed = mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released;
        return justPressed && Area.Contains(mouse.Position);
    }

    /// <summary>Dessine le bouton : plus clair quand la souris est dessus, gris quand il est désactivé.</summary>
    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, MouseState mouse)
    {
        Color color = Color;
        if (!IsEnabled)
            color = new Color(70, 70, 85);
        else if (Area.Contains(mouse.Position))
            color = Color.Lerp(Color, Color.White, 0.25f);

        // ombre, puis le bouton, puis une ligne claire en haut pour un petit effet de relief
        spriteBatch.Draw(pixel, new Rectangle(Area.X + 3, Area.Y + 3, Area.Width, Area.Height), Color.Black * 0.4f);
        spriteBatch.Draw(pixel, Area, color);
        spriteBatch.Draw(pixel, new Rectangle(Area.X, Area.Y, Area.Width, 3), Color.White * 0.25f);

        // texte centré
        Vector2 size = font.MeasureString(Label);
        Vector2 position = new Vector2(Area.X + (Area.Width - size.X) / 2, Area.Y + (Area.Height - size.Y) / 2);
        spriteBatch.DrawString(font, Label, position, IsEnabled ? Color.White : Color.Gray);
    }
}
