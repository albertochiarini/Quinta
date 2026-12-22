using System.Drawing;

namespace Quinta.Tests;

public class RundownRowLayoutTests
{
    // A typical row of the rundown list: ItemHeight 68, list about 420 px wide.
    private static readonly Rectangle Row = new(0, 68, 420, 68);

    [Fact]
    public void GoButton_IsAtTheLeftOfTheRow_AndVerticallyCentred()
    {
        var go = RundownRowLayout.GoButtonBounds(Row);
        var card = RundownRowLayout.RowBounds(Row);

        Assert.True(go.Left > card.Left);
        Assert.True(go.Left < card.Left + 20);
        Assert.Equal(card.Top + card.Height / 2, go.Top + go.Height / 2, tolerance: 1);
        Assert.True(card.Contains(go));
    }

    [Fact]
    public void Texts_StartRightOfTheGoButton()
    {
        var go = RundownRowLayout.GoButtonBounds(Row);

        Assert.True(RundownRowLayout.TextLeft(Row) > go.Right);
        Assert.True(RundownRowLayout.TextLeft(Row) + RundownRowLayout.TextWidth(Row)
                    < RundownRowLayout.RowBounds(Row).Right - 100);
    }

    [Fact]
    public void HitsGoButton_OnlyInsideTheButton()
    {
        var go = RundownRowLayout.GoButtonBounds(Row);
        var centre = new Point(go.Left + go.Width / 2, go.Top + go.Height / 2);

        Assert.True(RundownRowLayout.HitsGoButton(Row, centre));
        // On the title, on the duration, and just past the button's edges.
        Assert.False(RundownRowLayout.HitsGoButton(Row, new Point(RundownRowLayout.TextLeft(Row) + 5, centre.Y)));
        Assert.False(RundownRowLayout.HitsGoButton(Row, new Point(Row.Right - 40, centre.Y)));
        Assert.False(RundownRowLayout.HitsGoButton(Row, new Point(go.Right, centre.Y)));
        Assert.False(RundownRowLayout.HitsGoButton(Row, new Point(centre.X, go.Top - 1)));
    }

    [Fact]
    public void HitsGoButton_UsesTheRowItWasGiven()
    {
        // The same point is on GO for one row and not for the row below.
        var go = RundownRowLayout.GoButtonBounds(Row);
        var point = new Point(go.Left + 5, go.Top + 5);
        var nextRow = new Rectangle(Row.X, Row.Bottom, Row.Width, Row.Height);

        Assert.True(RundownRowLayout.HitsGoButton(Row, point));
        Assert.False(RundownRowLayout.HitsGoButton(nextRow, point));
    }

    [Fact]
    public void NarrowRow_KeepsAMinimumTextWidth()
    {
        Assert.Equal(20, RundownRowLayout.TextWidth(new Rectangle(0, 0, 100, 68)));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void EverythingFitsInTheCard_AtAnyDisplayScale(float scale)
    {
        var item = new Rectangle(0, 0, (int)(420 * scale), (int)(68 * scale));
        var card = RundownRowLayout.RowBounds(item, scale);
        var text = RundownRowLayout.TextLines(item, twoLines: true, scale);
        var right = RundownRowLayout.RightColumnLines(item, twoLines: true, scale);

        Assert.True(card.Contains(RundownRowLayout.GoButtonBounds(item, scale)));
        Assert.True(card.Contains(text.First) && card.Contains(text.Second));
        Assert.True(card.Contains(right.First) && card.Contains(right.Second));
        Assert.True(text.First.Right < right.First.Left);
        Assert.False(text.First.IntersectsWith(text.Second));
    }

    [Fact]
    public void SingleLine_IsVerticallyCentred()
    {
        var card = RundownRowLayout.RowBounds(Row);
        var line = RundownRowLayout.TextLines(Row, twoLines: false).First;

        Assert.Equal(card.Top + card.Height / 2, line.Top + line.Height / 2, tolerance: 1);
    }
}
