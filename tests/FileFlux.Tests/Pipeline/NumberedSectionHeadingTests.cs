using FileFlux.Core;
using FileFlux.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace FileFlux.Tests.Pipeline;

/// <summary>
/// With <see cref="RefineOptions.BuildSections"/>, numbered lines that are section titles become headings. A numbered
/// reference list, footnotes, inline numbered points, a table of contents — lists — must stay lists: turned into
/// headings, every reference becomes a "section" and a section list of an encyclopedia export runs to tens of thousands
/// of characters.
/// </summary>
public class NumberedSectionHeadingTests
{
    [Fact]
    public void A_Cancelled_Token_Stops_The_Heading_Pass()
    {
        Assert.Throws<OperationCanceledException>(
            () => DocumentRefiner.ConvertNumberedSectionsToHeadings("1. First\nBody text.", new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task A_Numbered_Reference_List_Stays_A_List_Under_Its_Heading()
    {
        var text = string.Join('\n',
            "# References",
            "",
            "1. Bryant, Donald A.; Frigaard, Niels-Ulrik (Nov 2006). \"Prokaryotic photosynthesis and phototrophy illuminated\". Trends in Microbiology. 14 (11): 488-496.",
            "2. Reece J, Urry L, Cain M, Wasserman S, Minorsky P, Jackson R (2011). Biology (International ed.). Upper Saddle River, NJ: Pearson Education.",
            "3. Olson JM (May 2006). \"Photosynthesis in the Archean era\". Photosynthesis Research. 88 (2): 109-117.");
        var refiner = new DocumentRefiner(markdownConverter: null, logger: NullLogger<DocumentRefiner>.Instance);

        var refined = await refiner.RefineAsync(Raw(text), new RefineOptions { BuildSections = true }, TestContext.Current.CancellationToken);

        Assert.DoesNotContain("## 1.", refined.Text, StringComparison.Ordinal);
        Assert.Contains("\n1. Bryant", refined.Text, StringComparison.Ordinal);
        Assert.Equal(["References"], refined.Sections.Select(s => s.Title));
    }

    [Theory]
    [InlineData(":")]
    [InlineData(",")]
    [InlineData(";")]
    public void A_Numbered_Line_That_Continues_A_Line_Ending_In_A_Clause_Mark_Is_No_Title(string mark)
    {
        // A paragraph wrapped at a column: the line that happens to start with «(1)» continues the sentence above it - a title
        // starts a block, and a line that ends with a colon, comma or semicolon has not ended its sentence.
        var text = string.Join('\n',
            "# Policy",
            "",
            "The reopening trigger is" + mark,
            "(1) The server is exposed to an untrusted network (third-party clients)",
            "and the case is reported, or (2) a review names a concrete weakness.");

        var converted = DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken);

        Assert.DoesNotContain("### (1)", converted, StringComparison.Ordinal);
        Assert.Contains("\n(1) The server is exposed", converted, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Numbered_Title_After_A_Finished_Sentence_Is_Still_A_Title()
    {
        var text = string.Join('\n',
            "# Policy",
            "",
            "Introduction paragraph that ends here.",
            "(1) Reopening trigger",
            "The trigger is a consumer that exposes the server to an untrusted network.");

        var converted = DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken);

        Assert.Contains("### (1) Reopening trigger", converted, StringComparison.Ordinal);
    }

    [Fact]
    public void Numbered_Items_Inside_The_Readers_List_Markers_Are_Items_Not_Titles()
    {
        // The Markdown reader writes an item with its detail lines under it: no run of consecutive numbered lines, so the
        // run rule alone does not keep the items from looking like numbered sections.
        var text = string.Join('\n',
            "# Steps",
            "",
            "<!-- LIST_START:ORDERED -->",
            "1. Send the browser to the endpoint",
            "  and wait for the redirect back.",
            "",
            "2. Show the consent screen",
            "  with the requested scopes.",
            "<!-- LIST_END:ORDERED -->");

        var result = DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken);

        Assert.DoesNotContain("## 1.", result, StringComparison.Ordinal);
        Assert.DoesNotContain("## 2.", result, StringComparison.Ordinal);
        Assert.Contains("\n1. Send the browser to the endpoint\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Circled_Number_Line_Of_Two_Sentences_Is_A_Clause_Not_A_Title()
    {
        // A paragraph hard-wrapped so that the third point starts a line (the first two sit inline in the line above, so
        // there is no run of numbered lines): the line is short and does not end in a full stop, but it holds two
        // sentences - a title is one phrase.
        var text = "옵션이 여럿일 때 ① 근본적 해결 ② 정석적인 방법\n③ 기술부채를 남기지 않는 방법을 우선한다. 추천의 근거는 정석 부합\n비교이고, 변경이 적은 쪽이 아니다.";

        var result = DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken);

        Assert.DoesNotContain("#", result, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Introduction", true)]
    [InlineData("개요", true)]
    [InlineData("Fig. 3 Results", true)]
    [InlineData("Closed vs. open model refusal comparison", true)]
    [InlineData("Sizes, e.g. small and large models", true)]
    [InlineData("Dr. Smith and the committee", true)]
    [InlineData("Section 3. Scope of use", true)]
    [InlineData("Article 5. Definitions", true)]
    [InlineData("1.2 Version 2. Setup", true)]
    [InlineData("Dept. of Energy guidelines", true)]
    [InlineData("Univ. of Seoul admission guide", true)]
    [InlineData("Training (e.g. supervised) methods", true)]
    [InlineData("Closed (vs. open) models", true)]
    [InlineData("Q&A. Part 2", true)]
    [InlineData("J.R.R. Tolkien biography", true)]
    [InlineData("U.S. policy overview", true)]
    [InlineData("Ph.D. program", true)]
    [InlineData("This is a long sentence of words. Another sentence follows it", false)]
    [InlineData("Version 2.0 release notes", true)]
    [InlineData("It is done. Then it was said", false)]
    [InlineData("한다. 추천의 근거는", false)]
    [InlineData("Is it done? Yes it is", false)]
    public void A_Title_Is_One_Phrase(string title, bool expected)
    {
        Assert.Equal(expected, DocumentRefiner.IsTitleShaped(title));
    }

    [Fact]
    public void A_Numbered_Title_After_A_List_Is_Still_Promoted()
    {
        var text = "<!-- LIST_START:ORDERED -->\n1. One\n  detail.\n<!-- LIST_END:ORDERED -->\n\n2. 범위\n적용 범위는 다음과 같다.\n";

        var result = DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken);

        Assert.Contains("1. One", result, StringComparison.Ordinal);
        Assert.DoesNotContain("## 1.", result, StringComparison.Ordinal);
        Assert.Contains("# 2. 범위", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Numbered_Sections_Separated_By_Body_Text_Become_Headings()
    {
        // The shape the promotion exists for: plain text whose sections are numbered lines.
        var text = "1. 개요\n이 문서는 시스템을 설명한다.\n\n2. 범위\n적용 범위는 다음과 같다.\n\n3-1. 세부 범위\n세부 내용.\n\n3-1-1. 예외\n예외 내용.";

        var result = DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken);

        Assert.Contains("## 1. 개요", result, StringComparison.Ordinal);
        Assert.Contains("## 2. 범위", result, StringComparison.Ordinal);
        Assert.Contains("### 3-1. 세부 범위", result, StringComparison.Ordinal);
        Assert.Contains("#### 3-1-1. 예외", result, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Run_Of_Short_Numbered_Lines_Is_A_List_Not_Sections()
    {
        // A table of contents or a list of steps: short items, each next to the next.
        var text = "Contents\n\n1. Overview\n2. Light-dependent reactions\n3. Evolution\n\nBody.";

        var result = DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken);

        Assert.Equal(text, result);
    }

    [Fact]
    public async Task Table_Of_Contents_Entries_Are_Not_Headings_On_Their_Own_Lines_Or_Marked_By_The_Reader()
    {
        // A reader that puts each contents entry on its own line (a newer PDF extractor) or marks it as a heading by its
        // font: each entry carries a dot leader and a page number, and the section it names has its own heading below.
        var text = string.Join('\n',
            "Contents",
            "2.5.1 Harmony Chat Format . . . . . . . . . . . . . . . 6",
            "### HOST Interface ......................................... 11",
            "## 3 Evaluations …… iv",
            "",
            "#### 2.5.1 Harmony Chat Format",
            "The model is trained on a chat format.",
            "",
            "# HOST Interface",
            "The host talks to the chip over SPI.");
        var refiner = new DocumentRefiner(markdownConverter: null, logger: NullLogger<DocumentRefiner>.Instance);

        var refined = await refiner.RefineAsync(Raw(text), new RefineOptions { BuildSections = true }, TestContext.Current.CancellationToken);

        Assert.Contains("\nHOST Interface ...", refined.Text, StringComparison.Ordinal);
        Assert.Contains("\n3 Evaluations …… iv", refined.Text, StringComparison.Ordinal);
        var titles = Flatten(refined.Sections).Select(s => s.Title).ToList();
        Assert.DoesNotContain(titles, t => t.Contains("..", StringComparison.Ordinal) || t.Contains(". .", StringComparison.Ordinal) || t.Contains('…'));
        Assert.Contains(titles, t => t.EndsWith("Harmony Chat Format", StringComparison.Ordinal));
        Assert.Contains("HOST Interface", titles);
    }

    [Theory]
    [InlineData("2.1 Quantization . . . . . . . . . 4", true)]
    [InlineData("HOST Interface ................ 11", true)]
    [InlineData("Appendix …… ix", true)]
    [InlineData("5.2.1.6 Evaluations by External Safety Experts . . . 22", true)]
    [InlineData("Results...", false)]
    [InlineData("Wait for it... done", false)]
    [InlineData("2.1 Quantization", false)]
    [InlineData("Version 1.1.0", false)]
    public void Table_Of_Contents_Entry_Is_A_Dot_Leader_At_The_End(string line, bool expected)
        => Assert.Equal(expected, DocumentRefiner.IsTableOfContentsEntry(line));

    private static IEnumerable<Section> Flatten(IEnumerable<Section> sections)
        => sections.SelectMany(s => new[] { s }.Concat(Flatten(s.Children)));

    [Fact]
    public void A_Long_Numbered_Sentence_In_The_Body_Is_Not_A_Title()
    {
        var text = "The reaction has two products.\n1. One product of oxygenase activity is phosphoglycolate, which is recycled at a cost.\nThe other is glycerate.";

        Assert.Equal(text, DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void A_Figure_Legend_Label_Starting_Lowercase_Is_Not_A_Title()
    {
        // A diagram's numbered labels, interleaved with the body text they sit beside in the PDF layout.
        var text = "Chloroplast ultrastructure:\n1. outer membrane\nIn plants and algae, photosynthesis takes place in chloroplasts.\n2. intermembrane space\nThe chloroplast is enclosed by a membrane.";

        Assert.Equal(text, DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void A_Short_Numbered_Line_Ending_Like_A_Sentence_Is_Not_A_Title()
    {
        var text = "Intro text.\n1. Mix the samples.\nMore text.";

        Assert.Equal(text, DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void A_One_Item_List_With_A_Heading_After_It_Is_Not_A_Title()
    {
        // A notes list with a single entry, then the next section: nothing below it is its body.
        var text = "# Notes\n\n1. /ˌfoʊtoʊˈsɪnθəsɪs/ FOH-toh-SINTH-ə-sis\n\n# References";

        Assert.Equal(text, DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Numbered_Lines_Inside_A_Code_Fence_Are_Untouched()
    {
        var text = "Setup:\n```\n1. step\n```\nDone";

        Assert.Equal(text, DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Parenthesized_Items_Under_A_Numbered_Section_Stay_A_List_While_The_Section_Becomes_A_Heading()
    {
        var text = "1. 준비물\n(1) 노트북\n(2) 전원 어댑터\n\n본문.";

        var result = DocumentRefiner.ConvertNumberedSectionsToHeadings(text, TestContext.Current.CancellationToken);

        Assert.StartsWith("## 1. 준비물\n(1) 노트북\n(2) 전원 어댑터", result, StringComparison.Ordinal);
    }

    [Fact]
    public void Line_Endings_Are_Preserved()
    {
        Assert.Equal("## 1. Scope\r\nBody.\r\n", DocumentRefiner.ConvertNumberedSectionsToHeadings("1. Scope\r\nBody.\r\n", TestContext.Current.CancellationToken));
    }

    private static RawContent Raw(string text) => new()
    {
        Id = Guid.NewGuid(),
        Text = text,
        File = new SourceFileInfo
        {
            Name = "doc.md",
            Extension = ".md",
            Size = text.Length,
            CreatedAt = DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow,
        },
    };
}
