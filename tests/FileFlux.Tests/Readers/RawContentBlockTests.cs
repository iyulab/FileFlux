using FileFlux.Core;
using FileFlux.Core.Infrastructure.Readers;
using Xunit;

namespace FileFlux.Tests.Readers;

/// <summary>
/// <see cref="RawContent.Blocks"/>: the document's text as the document has it — no Markdown escapes, a list marker beside
/// the text and not in it — with its kind, level, page and an order shared with the tables, for each parser's JSON shape.
/// </summary>
public class RawContentBlockTests
{
    private static IReadOnlyList<TextBlock> Blocks(string json, bool slides = false) =>
        ParserTableJson.ReadStructure(json, layoutInferred: false, sectionsArePages: slides).Blocks;

    [Fact]
    public void Undoc_ParagraphsHeadingsListsAndNotes()
    {
        const string json = """
            {"sections":[{"index":0,"content":[
              {"type":"Paragraph","runs":[{"text":"1. a*b "},{"text":"[별표]","style":{"bold":true}}],"heading":"H2"},
              {"type":"Paragraph","runs":[{"text":"first","line_break":true},{"text":"second"},{"text":"gone","revision":"deleted"}],"heading":"None"},
              {"type":"Table","rows":[{"cells":[{"content":[{"runs":[{"text":"cell"}]}]}]}]},
              {"type":"Paragraph","runs":[{"text":"item"}],"list_info":{"list_type":"numbered","level":1,"number":3,"marker_text":"3."}},
              {"type":"Image","resource_id":"rId1"},
              {"type":"PageBreak"},
              {"type":"Note","label":"2","content":[{"runs":[{"text":"note one"}]},{"runs":[{"text":"note two"}]}]}
            ],"header":[{"runs":[{"text":"Running header"}]}]}]}
            """;

        var (tables, blocks) = ParserTableJson.ReadStructure(json, layoutInferred: false);

        Assert.Equal(["1. a*b [별표]", "first\nsecond", "item", "note one\nnote two"], blocks.Select(b => b.Content));
        Assert.Equal([BlockType.Heading, BlockType.Paragraph, BlockType.ListItem, BlockType.Note], blocks.Select(b => b.Type));
        Assert.Equal(2, blocks[0].HeadingLevel);
        Assert.Equal((1, true, "3."), (blocks[2].ListLevel, blocks[2].IsOrderedList, blocks[2].Props["marker"]));
        Assert.Equal("2", blocks[3].Props["label"]);
        Assert.All(blocks, b => Assert.Equal(0, b.PageNumber));

        // The table sits between the second and the third block.
        Assert.Equal([0, 1, 3, 4], blocks.Select(b => b.Order));
        Assert.Equal(2, Assert.Single(tables).Table.Props["block_order"]);
    }

    [Fact]
    public void Undoc_ASlideIsAPage()
    {
        const string json = """
            {"sections":[{"content":[{"type":"Paragraph","runs":[{"text":"one"}]}]},{"content":[{"type":"Paragraph","runs":[{"text":"two"}]}]}]}
            """;

        Assert.Equal([1, 2], Blocks(json, slides: true).Select(b => b.PageNumber));
    }

    [Fact]
    public void Unpdf_PagesListsLinksAndCode()
    {
        const string json = """
            {"pages":[{"number":4,"elements":[
              {"type":"paragraph","content":[{"type":"text","text":"Title"}],"style":{"heading_level":1,"list_info":null}},
              {"type":"paragraph","content":[{"type":"text","text":"see "},{"type":"link","text":"docs","url":"https://example.com"},{"type":"line_break"},{"type":"text","text":"next"}],"style":{"heading_level":null,"list_info":null}},
              {"type":"paragraph","content":[{"type":"text","text":"point"}],"style":{"heading_level":null,"list_info":{"style":{"type":"unordered","marker":"•"},"level":0,"marker_text":"○"}}},
              {"type":"code","content":"  if (x)\n    y();\n"}
            ]}]}
            """;

        var blocks = Blocks(json);

        Assert.Equal(["Title", "see docs\nnext", "point", "  if (x)\n    y();"], blocks.Select(b => b.Content));
        Assert.Equal([BlockType.Heading, BlockType.Paragraph, BlockType.ListItem, BlockType.CodeBlock], blocks.Select(b => b.Type));
        Assert.Equal((0, false, "○"), (blocks[2].ListLevel, blocks[2].IsOrderedList, blocks[2].Props["marker"]));
        Assert.All(blocks, b => Assert.Equal(4, b.PageNumber));
    }

    [Fact]
    public void Unhwp_WrappedParagraphsAndTables()
    {
        const string json = """
            {"sections":[{"index":0,"content":[
              {"Paragraph":{"style":{"heading_level":1,"list_style":null,"indent_level":0},"content":[{"Text":{"text":"제1장"}}]}},
              {"Table":{"rows":[{"cells":[{"content":[{"Paragraph":{"style":{},"content":[{"Text":{"text":"칸"}}]}}],"rowspan":1,"colspan":1}]}]}},
              {"Paragraph":{"style":{"heading_level":0,"list_style":"Ordered","indent_level":1},"content":[{"Text":{"text":"가"}},"LineBreak",{"Text":{"text":"나"}},{"Image":{"id":"BIN1","alt_text":null}}]}},
              {"Paragraph":{"style":{"heading_level":0,"list_style":{"CustomBullet":"■"},"indent_level":0},"content":[{"Text":{"text":"다"}}]}},
              {"Paragraph":{"style":{"heading_level":0,"list_style":null},"content":[{"Image":{"id":"BIN2","alt_text":"그림"}}]}}
            ]}]}
            """;

        var (tables, blocks) = ParserTableJson.ReadStructure(json, layoutInferred: false);

        Assert.Equal(["제1장", "가\n나", "다"], blocks.Select(b => b.Content));
        Assert.Equal([BlockType.Heading, BlockType.ListItem, BlockType.ListItem], blocks.Select(b => b.Type));
        Assert.Equal((1, true), (blocks[1].ListLevel, blocks[1].IsOrderedList));
        Assert.Equal((false, "■"), (blocks[2].IsOrderedList, blocks[2].Props["marker"]));
        Assert.Equal([0, 2, 3], blocks.Select(b => b.Order));
        Assert.Equal(1, Assert.Single(tables).Table.Props["block_order"]);
    }

    [Theory]
    [InlineData("sample-doc.docx", false)]
    [InlineData("sample-slides.pptx", true)]
    [InlineData("two-column-narrow-gutter.pdf", true)]
    public async Task TheReaders_FillBlocks_OnBothPaths(string fixture, bool hasPages)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture);
        IDocumentReader reader = Path.GetExtension(fixture) switch
        {
            ".docx" => new WordDocumentReader(),
            ".pptx" => new PowerPointDocumentReader(),
            _ => new PdfDocumentReader()
        };

        var fromFile = await reader.ExtractAsync(path, cancellationToken: TestContext.Current.CancellationToken);
        await using var stream = File.OpenRead(path);
        var fromStream = await reader.ExtractAsync(stream, fixture, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotEmpty(fromFile.Blocks);
        Assert.Equal(fromFile.Blocks.Select(b => b.Content), fromStream.Blocks.Select(b => b.Content));
        Assert.All(fromFile.Blocks, b => Assert.Equal(hasPages, b.PageNumber > 0));
        Assert.Contains(string.Concat(fromFile.Blocks[0].Content.Take(8)), fromFile.Text, StringComparison.Ordinal);
    }
}
