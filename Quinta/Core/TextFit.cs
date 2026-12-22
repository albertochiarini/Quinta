using System.Drawing;

namespace Quinta.Core;

/// <summary>Font size that makes a single line of text fit the space it has.</summary>
public static class TextFit
{
    /// <param name="maxSize">Preferred font size, used whenever the text fits.</param>
    /// <param name="minSize">The size never goes below this.</param>
    /// <param name="textAtMaxSize">Size of the text measured at <paramref name="maxSize"/>.</param>
    /// <param name="available">Space the text must fit in.</param>
    public static float FontSize(float maxSize, float minSize, Size textAtMaxSize, Size available)
    {
        if (textAtMaxSize.Width <= 0 || textAtMaxSize.Height <= 0)
            return maxSize;

        float scale = Math.Min(
            available.Width / (float)textAtMaxSize.Width,
            available.Height / (float)textAtMaxSize.Height);

        return Math.Clamp(maxSize * scale, minSize, maxSize);
    }
}
