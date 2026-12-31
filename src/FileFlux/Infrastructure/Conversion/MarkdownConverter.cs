using FileFlux.Core;
using FluxCurator.Core.Infrastructure.Refining;
using Microsoft.Extensions.DependencyInjection;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;

namespace FileFlux.Infrastructure.Conversion;

/// <summary>
/// RawContent를 구조화된 Markdown으로 변환하는 서비스
/// 휴리스틱 기반 변환이 기본이며, IDocumentAnalysisService가 DI로 제공된 경우 LLM 추론 가능
/// </summary>
public class MarkdownConverter : IMarkdownConverter
{
    private static readonly string[] s_lineSeparators = ["\r\n", "\n"];
    private readonly IDocumentAnalysisService? _textCompletionService;

    /// <summary>
    /// 기본 생성자 - 휴리스틱만 사용
    /// </summary>
    public MarkdownConverter()
    {
        _textCompletionService = null;
    }

    /// <summary>
    /// DI 생성자 - 선택적 LLM 지원
    /// </summary>
    public MarkdownConverter(IServiceProvider serviceProvider)
    {
        _textCompletionService = serviceProvider.GetService<IDocumentAnalysisService>();
    }

    /// <summary>
    /// IDocumentAnalysisService를 직접 주입받는 생성자
    /// </summary>
    public MarkdownConverter(IDocumentAnalysisService? textCompletionService)
    {
        _textCompletionService = textCompletionService;
    }

    public async Task<MarkdownConversionResult> ConvertAsync(
        RawContent rawContent,
        MarkdownConversionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new MarkdownConversionOptions();
        var result = new MarkdownConversionResult
        {
            OriginalLength = rawContent.Text?.Length ?? 0
        };

        if (string.IsNullOrWhiteSpace(rawContent.Text))
        {
            result.IsSuccess = true;
            result.Method = ConversionMethod.Heuristic;
            result.Warnings.Add("Empty content provided");
            return result;
        }

        try
        {
            // 1. 휴리스틱 기반 변환 (기본)
            var markdown = ConvertWithHeuristics(rawContent, options, result.Statistics, cancellationToken);
            result.Method = ConversionMethod.Heuristic;

            // 2. LLM 추론 옵션이 활성화되고 서비스가 있는 경우
            if (options.UseLLMInference && _textCompletionService != null)
            {
                var llmResult = await EnhanceWithLLM(markdown, rawContent, options, cancellationToken);
                if (llmResult != null)
                {
                    markdown = llmResult;
                    result.Method = ConversionMethod.Mixed;
                }
                else
                {
                    result.Warnings.Add("LLM enhancement failed, using heuristic result");
                }
            }
            else if (options.UseLLMInference && _textCompletionService == null)
            {
                result.Warnings.Add("LLM inference requested but IDocumentAnalysisService not available");
            }

            // 3. 후처리
            if (options.NormalizeWhitespace)
            {
                markdown = NormalizeWhitespace(markdown);
            }

            result.Markdown = markdown;
            result.IsSuccess = true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            result.IsSuccess = false;
            result.Warnings.Add($"Conversion failed: {ex.Message}");
            result.Markdown = rawContent.Text ?? string.Empty;
        }

        return result;
    }

    /// <summary>
    /// 휴리스틱 기반 Markdown 변환
    /// </summary>
    private static string ConvertWithHeuristics(
        RawContent rawContent,
        MarkdownConversionOptions options,
        StructureStatistics stats,
        CancellationToken cancellationToken)
    {
        var text = rawContent.Text ?? string.Empty;
        var sb = new StringBuilder();
        var lines = options.ConvertTables
            ? MarkdownTableLines.JoinDetachedHeaderRows(text.Split(s_lineSeparators, StringSplitOptions.None)).ToArray()
            : text.Split(s_lineSeparators, StringSplitOptions.None);

        // RawContent.Hints에서 구조 정보 추출
        var hasHeadings = rawContent.Hints?.ContainsKey("HasHeadings") == true;
        var hasTables = rawContent.HasTables ||
                        rawContent.Hints?.ContainsKey("HasTables") == true ||
                        rawContent.Hints?.ContainsKey("TableCount") == true;
        var hasLists = rawContent.Hints?.ContainsKey("HasLists") == true;
        var hasImages = rawContent.Hints?.ContainsKey("HasImages") == true;

        // A text that already has Markdown headings (a parser that read them from styles or font sizes) carries its own
        // structure: a short all-caps line in it is a label, an acronym or a diagram's text, not a heading the parser missed.
        // Only text without any heading gets headings inferred from casing.
        var inferHeadingsFromCase = !Regex.IsMatch(text, @"^#{1,6}\s", RegexOptions.Multiline);

        // A fenced block is found by its fence (any fence character and length; a longer fence is closed only by an equal or
        // longer one), not by toggling on every line that starts with three backticks or tildes.
        var fenced = options.DetectCodeBlocks ? MarkdownFences.LineMask(lines) : null;
        bool inTable = false;
        var tableBuffer = new List<string>();

        for (int i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = lines[i];
            var trimmedLine = line.Trim();

            // 코드 블록 감지 — a block is copied as written
            if (fenced is not null && fenced[i])
            {
                sb.AppendLine(line);
                continue;
            }

            // 테이블 처리
            if (options.ConvertTables && IsTableLine(trimmedLine))
            {
                inTable = true;
                tableBuffer.Add(trimmedLine);
                continue;
            }
            else if (inTable && !string.IsNullOrWhiteSpace(trimmedLine))
            {
                // 테이블이 계속되는지 확인
                if (IsTableLine(trimmedLine) || IsTableSeparator(trimmedLine))
                {
                    tableBuffer.Add(trimmedLine);
                    continue;
                }
                else
                {
                    // 테이블 종료, 버퍼 출력
                    OutputTable(sb, tableBuffer, stats);
                    tableBuffer.Clear();
                    inTable = false;
                }
            }
            else if (inTable && string.IsNullOrWhiteSpace(trimmedLine))
            {
                // 빈 줄로 테이블 종료
                OutputTable(sb, tableBuffer, stats);
                tableBuffer.Clear();
                inTable = false;
                sb.AppendLine();
                continue;
            }

            // 헤딩 감지 및 변환
            if (options.PreserveHeadings)
            {
                var headingResult = DetectAndConvertHeading(line, trimmedLine, options, stats, inferHeadingsFromCase);
                if (headingResult != null)
                {
                    sb.AppendLine(headingResult);
                    continue;
                }
            }

            // 리스트 감지
            if (options.PreserveLists)
            {
                var listResult = DetectAndConvertList(line, trimmedLine);
                if (listResult != null)
                {
                    sb.AppendLine(listResult);
                    stats.ListCount++;
                    continue;
                }
            }

            // 이미지 플레이스홀더 처리
            if (options.IncludeImagePlaceholders && IsImagePlaceholder(trimmedLine))
            {
                sb.AppendLine(ConvertImagePlaceholder(trimmedLine));
                stats.ImagePlaceholderCount++;
                continue;
            }

            // 일반 텍스트
            sb.AppendLine(line);
        }

        // 남은 테이블 버퍼 처리
        if (tableBuffer.Count > 0)
        {
            OutputTable(sb, tableBuffer, stats);
        }

        if (fenced is not null)
        {
            stats.CodeBlockCount += MarkdownFences.FindRanges(string.Join('\n', lines), includeUnclosed: false).Count;
        }

        return sb.ToString();
    }

    /// <summary>
    /// LLM을 사용한 구조 추론 및 개선
    /// </summary>
    private async Task<string?> EnhanceWithLLM(
        string heuristicMarkdown,
        RawContent rawContent,
        MarkdownConversionOptions options,
        CancellationToken cancellationToken)
    {
        if (_textCompletionService == null)
            return null;

        try
        {
            var prompt = BuildLLMPrompt(heuristicMarkdown, rawContent);
            var response = await _textCompletionService.GenerateAsync(prompt, cancellationToken);

            if (string.IsNullOrWhiteSpace(response))
                return null;

            // LLM 응답에서 Markdown만 추출 (코드 블록 제거)
            return ExtractMarkdownFromLLMResponse(response);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static string BuildLLMPrompt(string heuristicMarkdown, RawContent rawContent)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Improve the following Markdown structure while preserving all content.");
        sb.AppendLine("Focus on: proper heading hierarchy, table formatting, list organization.");
        sb.AppendLine("Do NOT add new content, only restructure existing content.");
        sb.AppendLine();

        // 힌트 정보 추가
        if (rawContent.Hints?.Count > 0)
        {
            sb.AppendLine("Document hints:");
            foreach (var hint in rawContent.Hints.Take(5))
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"- {hint.Key}: {hint.Value}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("Input Markdown:");
        sb.AppendLine("```markdown");
        sb.AppendLine(heuristicMarkdown.Length > 8000
            ? heuristicMarkdown[..8000] + "\n... (truncated)"
            : heuristicMarkdown);
        sb.AppendLine("```");
        sb.AppendLine();
        sb.AppendLine("Output only the improved Markdown without explanation:");

        return sb.ToString();
    }

    private static string ExtractMarkdownFromLLMResponse(string response)
    {
        // ```markdown ... ``` 블록 추출
        var match = Regex.Match(response, @"```(?:markdown)?\s*\n(.*?)\n```", RegexOptions.Singleline);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }

        // 코드 블록이 없으면 전체 응답 반환
        return response.Trim();
    }

    #region Heuristic Detection Methods

    private static bool IsTableLine(string line)
    {
        // 파이프로 구분된 테이블 라인 감지
        if (string.IsNullOrWhiteSpace(line)) return false;

        var pipeCount = line.Count(c => c == '|');
        return pipeCount >= 2 && !line.TrimStart().StartsWith('>');
    }

    private static bool IsTableSeparator(string line)
    {
        // | --- | --- | 형식의 구분선
        return Regex.IsMatch(line, @"^\|?\s*[-:]+\s*\|");
    }

    private static void OutputTable(StringBuilder sb, List<string> tableLines, StructureStatistics stats)
    {
        if (tableLines.Count == 0) return;

        // 이미 Markdown 테이블 형식인지 확인
        bool hasHeaderSeparator = tableLines.Any(l => IsTableSeparator(l));

        if (hasHeaderSeparator)
        {
            // 이미 Markdown 테이블 형식
            foreach (var line in tableLines)
            {
                sb.AppendLine(line);
            }
        }
        else
        {
            // A pipe block without a delimiter row names no header: which row is the header is unknown, and promoting
            // the first data row would mislabel every column. It gets an empty header row; a single pipe line is left
            // as written (it may be prose with pipes).
            if (tableLines.Count > 1)
            {
                var columns = tableLines.Max(MarkdownTableLines.CellCount);
                sb.AppendLine("|" + string.Concat(Enumerable.Repeat("  |", columns)));
                sb.AppendLine(MarkdownTableLines.Delimiter(columns));
            }

            foreach (var line in tableLines)
            {
                sb.AppendLine(line);
            }
        }

        stats.TableCount++;
        sb.AppendLine();
    }

    private static string? DetectAndConvertHeading(
        string originalLine,
        string trimmedLine,
        MarkdownConversionOptions options,
        StructureStatistics stats,
        bool inferHeadingsFromCase)
    {
        // 이미 Markdown 헤딩인 경우
        var mdHeadingMatch = Regex.Match(trimmedLine, @"^(#{1,6})\s+(.+)$");
        if (mdHeadingMatch.Success)
        {
            var level = mdHeadingMatch.Groups[1].Value.Length;
            var adjustedLevel = AdjustHeadingLevel(level, options);
            stats.HeadingCount++;
            UpdateHeadingDistribution(stats, adjustedLevel);
            return new string('#', adjustedLevel) + " " + mdHeadingMatch.Groups[2].Value;
        }

        // 대문자로만 이루어진 짧은 라인 → 헤딩으로 추론
        if (inferHeadingsFromCase && trimmedLine.Length > 0 && trimmedLine.Length <= 100 &&
            trimmedLine.Equals(trimmedLine.ToUpperInvariant(), StringComparison.Ordinal) &&
            !trimmedLine.All(c => char.IsPunctuation(c) || char.IsWhiteSpace(c)))
        {
            if (Regex.IsMatch(trimmedLine, @"^[A-Z][A-Z0-9\s\-_]+$"))
            {
                var level = AdjustHeadingLevel(2, options); // 대문자만 있으면 H2로 추론
                stats.HeadingCount++;
                UpdateHeadingDistribution(stats, level);
                // The line's own text: rewriting its case changed the document (USB became Usb, a search for the label
                // missed it).
                return new string('#', level) + " " + trimmedLine;
            }
        }

        // 숫자로 시작하는 섹션 (1. Introduction, 2.1 Background 등)
        var numberedSectionMatch = Regex.Match(trimmedLine, @"^(\d+(?:\.\d+)*)\s+([A-Z].+)$");
        if (numberedSectionMatch.Success && DocumentRefiner.IsTitleShaped(numberedSectionMatch.Groups[2].Value))
        {
            var sectionNum = numberedSectionMatch.Groups[1].Value;
            var depth = sectionNum.Count(c => c == '.') + 1;
            var level = AdjustHeadingLevel(Math.Min(depth + 1, 6), options);
            stats.HeadingCount++;
            UpdateHeadingDistribution(stats, level);
            return new string('#', level) + " " + trimmedLine;
        }

        return null;
    }

    private static int AdjustHeadingLevel(int level, MarkdownConversionOptions options)
    {
        return Math.Max(options.MinHeadingLevel, Math.Min(options.MaxHeadingLevel, level));
    }

    private static void UpdateHeadingDistribution(StructureStatistics stats, int level)
    {
        if (!stats.HeadingLevelDistribution.ContainsKey(level))
            stats.HeadingLevelDistribution[level] = 0;
        stats.HeadingLevelDistribution[level]++;
    }

    private static string? DetectAndConvertList(string originalLine, string trimmedLine)
    {
        // 이미 Markdown 리스트인 경우
        if (Regex.IsMatch(trimmedLine, @"^[-*+]\s+.+") ||
            Regex.IsMatch(trimmedLine, @"^\d+[.)]\s+.+"))
        {
            return originalLine;
        }

        // 글머리 기호 패턴 (•, ●, ○, ■, □, ▪, ▸ 등)
        var bulletMatch = Regex.Match(trimmedLine, @"^[•●○■□▪▸►→]\s*(.+)$");
        if (bulletMatch.Success)
        {
            var indent = originalLine.Length - originalLine.TrimStart().Length;
            var prefix = new string(' ', indent);
            return prefix + "- " + bulletMatch.Groups[1].Value;
        }

        // 숫자/문자 + 괄호 패턴 (1), (1), a), (a), ii), [1]). A marker is a short number, one letter or a short roman numeral:
        // "Dr.", "U.S.", "e.g.", "No.", "v1.2", "3.14" and "2024.csv" are text, so a "." never closes a marker here (digits + "." or ")" +
        // space is already Markdown, above). A "]" that opens "(", "[" or ":" closes a link, a reference or a definition, not a marker.
        var numberedMatch = Regex.Match(trimmedLine, @"^\(?(\d{1,3}|[A-Za-z]|[ivxlc]{2,4}|[IVXLC]{2,4})\)\s*(.+)$");
        if (!numberedMatch.Success)
        {
            numberedMatch = Regex.Match(trimmedLine, @"^\[(\d{1,3}|[A-Za-z])\](?![(\[:])\s+(.+)$");
        }
        if (numberedMatch.Success)
        {
            // The marker is the document's own text: a statute's "(C)" is what other sentences refer to, and an outline that
            // goes "1.", "1)", "(1)" says its level with it. Markdown has no such marker, so the item is a bullet that keeps it.
            var indent = originalLine.Length - originalLine.TrimStart().Length;
            return new string(' ', indent) + "- " + trimmedLine;
        }

        return null;
    }

    private static bool IsImagePlaceholder(string line)
    {
        // A placeholder is a line of its own. A sentence that merely names a marker ("write [image:diagram] where a picture
        // belongs") is text, and converting it would replace the whole line with the image and drop its words. The caller
        // passes a trimmed line, so "whole line" is an anchored match; a line already holding an embedded image reference
        // is kept as it is by ConvertImagePlaceholder.
        return line.Contains("embedded:img_") ||
               Regex.IsMatch(line, @"^<!--\s*IMAGE[^>]*-->$") ||
               Regex.IsMatch(line, @"^\[image:[^\]]+\]$", RegexOptions.IgnoreCase) ||
               Regex.IsMatch(line, @"^\[img_\d+\]$", RegexOptions.IgnoreCase);
    }

    private static string ConvertImagePlaceholder(string line)
    {
        // embedded:img_XXX가 이미 포함된 경우 그대로
        if (line.Contains("embedded:img_"))
        {
            return line;
        }

        // <!-- IMAGE_START:IMG_1 --> 형식
        var commentMatch = Regex.Match(line, @"<!--\s*IMAGE[^>]*IMG[_]?(\d+)[^>]*-->", RegexOptions.IgnoreCase);
        if (commentMatch.Success)
        {
            return $"![image](embedded:img_{commentMatch.Groups[1].Value})";
        }

        // [image:description] 형식
        var bracketMatch = Regex.Match(line, @"\[image:([^\]]+)\]", RegexOptions.IgnoreCase);
        if (bracketMatch.Success)
        {
            return $"![{bracketMatch.Groups[1].Value}](embedded:img_000)";
        }

        // [img_N] 형식
        var imgMatch = Regex.Match(line, @"\[img[_]?(\d+)\]", RegexOptions.IgnoreCase);
        if (imgMatch.Success)
        {
            return $"![image](embedded:img_{imgMatch.Groups[1].Value})";
        }

        return line;
    }

    #endregion

    #region Post-processing

    private static string EnsureBlankLinesAroundHeadings(string text)
    {
        text = Regex.Replace(text, @"([^\n])\n(#{1,6}\s)", "$1\n\n$2");
        // (anchored to the start of a line: "C# daily", "Ticket # 5" and a table cell "| # x |" are not headings)
        return Regex.Replace(text, @"(?m)^(#{1,6}\s[^\n]+)\n([^\n#])", "$1\n\n$2");
    }

    private static string NormalizeWhitespace(string markdown)
    {
        // 먼저 \r\n을 \n으로 통일
        var normalized = markdown.Replace("\r\n", "\n");

        // 연속된 빈 줄을 2개로 제한 (blank lines inside a fenced code block are the code's own)
        normalized = MarkdownFences.Shielded(normalized, text => Regex.Replace(text, @"\n{3,}", "\n\n"));

        // 헤딩 앞뒤에 빈 줄 보장 (never inside a fenced code block: a «#» line there is code)
        normalized = MarkdownFences.Shielded(normalized, EnsureBlankLinesAroundHeadings);

        // 코드 블록 앞뒤에 빈 줄 보장
        normalized = EnsureBlankLinesAroundFences(normalized);

        return normalized.Trim();
    }

    /// <summary>
    /// A blank line before each fenced block and after it - outside the block: the block's own lines, its closing fence
    /// included, are left as written (a blank line before the closing fence is a line of the code).
    /// </summary>
    private static string EnsureBlankLinesAroundFences(string text)
    {
        var ranges = MarkdownFences.FindRanges(text);
        if (ranges.Count == 0)
        {
            return text;
        }

        var result = new StringBuilder(text.Length + (ranges.Count * 2));
        var position = 0;
        foreach (var (start, end) in ranges)
        {
            result.Append(text, position, start - position);
            if (start > 0 && !(result.Length >= 2 && result[^1] == '\n' && result[^2] == '\n'))
            {
                result.Append('\n');
            }

            result.Append(text, start, end - start);
            if (end < text.Length && text[end] != '\n')
            {
                result.Append('\n');
            }

            position = end;
        }

        return result.Append(text, position, text.Length - position).ToString();
    }

    #endregion

}
