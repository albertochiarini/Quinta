using System.Drawing;

namespace Quinta.Tests;

public class TextFitTests
{
    [Fact]
    public void KeepsTheMaximumSize_WhenTheTextFits() =>
        Assert.Equal(68f, TextFit.FontSize(68f, 8f, new Size(300, 100), new Size(400, 200)));

    [Fact]
    public void Shrinks_WhenTheSpaceIsTooNarrow() =>
        Assert.Equal(34f, TextFit.FontSize(68f, 8f, new Size(300, 100), new Size(150, 200)));

    [Fact]
    public void Shrinks_WhenTheSpaceIsTooLow() =>
        Assert.Equal(17f, TextFit.FontSize(68f, 8f, new Size(300, 100), new Size(400, 25)));

    [Fact]
    public void NeverGoesBelowTheMinimum() =>
        Assert.Equal(8f, TextFit.FontSize(68f, 8f, new Size(300, 100), new Size(0, 0)));
}
