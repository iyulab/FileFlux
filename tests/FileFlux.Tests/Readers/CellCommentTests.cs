using FileFlux.Core;
using FileFlux.Core.Infrastructure.Readers;
using Xunit;

namespace FileFlux.Tests.Readers;

/// <summary>
/// A comment on a worksheet cell is in the text after the cell's value, and in <see cref="TableData.Comments"/> apart
/// from it. The fixtures hold the same sheet, with a comment on a header, on a value, on an empty cell and in a hidden row.
/// </summary>
public class CellCommentTests
{
    [Theory]
    [InlineData("cell-comments.xlsx")]
    [InlineData("cell-comments.xls")]
    public async Task ACellComment_FollowsItsValueInTheText_AndStandsApartInTheTable(string fixture)
    {
        var raw = await new ExcelDocumentReader().ExtractAsync(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Contains("| Name | Qty [Comment: pieces] |", raw.Text, StringComparison.Ordinal);
        Assert.Contains(@"| pump [Comment: replaced \| in 2021 by the station] | 3 |", raw.Text, StringComparison.Ordinal);
        Assert.Contains("| valve | [Comment: no stock] |", raw.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("secretnote", raw.Text, StringComparison.Ordinal);

        var table = Assert.Single(raw.Tables);
        Assert.Equal(["pump", "3"], table.Cells[1]);
        Assert.Equal(
            [new CellComment(0, 1, "pieces"), new CellComment(1, 0, "replaced | in 2021\nby the station"), new CellComment(2, 1, "no stock")],
            table.Comments);
    }

    [Fact]
    public async Task ACommentInAHiddenRow_IsReadWithTheRow()
    {
        var raw = await new ExcelDocumentReader().ExtractAsync(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "cell-comments.xlsx"),
            new ExtractOptions { IncludeHiddenContent = true }, TestContext.Current.CancellationToken);

        Assert.Contains("| hidden [Comment: secretnote] | 1 |", raw.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ACommentOnAMergedCell_IsWrittenOnce()
    {
        var table = new TableData
        {
            Cells = [["Plan", ""], ["Group", "Item"], ["North", "pump"], ["", "valve"]],
            MergedCells =
            [
                new MergedCell { StartRow = 0, EndRow = 0, StartCol = 0, EndCol = 1, Content = "Plan" },
                new MergedCell { StartRow = 2, EndRow = 3, StartCol = 0, EndCol = 0, Content = "North" },
            ],
            Comments = [new CellComment(0, 0, "2027"), new CellComment(2, 0, "two sites")],
        };

        Assert.Equal(
            "| Plan / Group [Comment: 2027] | Plan / Item |\n| --- | --- |\n| North [Comment: two sites] | pump |\n| North | valve |",
            TableMarkdown.Render(table, repeatMergedCells: true));
    }
}
