namespace NgrokRunner.Ui;

/// <summary>Something that fills the window. It is drawn again after every event and a few times a second.</summary>
public interface IView
{
    /// <summary>Draws the view and reacts to the input.</summary>
    /// <param name="canvas">Where to draw, and what the user did.</param>
    void Draw(Canvas canvas);
}
