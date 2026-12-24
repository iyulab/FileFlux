using System.Text.RegularExpressions;
using FileFlux.Core.Infrastructure.Readers;

namespace FileFlux.Tests.Readers;

/// <summary>
/// Real HWP 5 documents are read whole and in order. The golden pins what the reader returns today; the phrases here come
/// from the PDF the publisher offers of the same form, so they say whether that text is right. A table inside a cell (the
/// addressee of the first form) follows the table that holds it.
/// </summary>
public class HwpFormTextTests
{
    [Theory]
    [InlineData("form-food-inspection-request.hwp",
        "식품위생법 시행규칙 [별지 제1호의6서식]|소비자 위생검사등 요청서|처리기간|14일|요청인 대표|성명|전화번호 (팩스 번호)|주소 (소재지)|전자우편 주소|" +
        "주요피해내용|위생검사사유|결과통보방법|□직접방문|□전자우편|제16조제1항|구비서류|수수료|접수증|귀하의 요청서는 위와 같이 접수되었습니다|" +
        "식품의약품안전처장|귀하|(뒤쪽)|순번|생년월일")]
    [InlineData("form-information-disclosure-request.hwp",
        "공공기관의 정보공개에 관한 법률 시행규칙 [별지 제1호의2서식]|정보공개청구서|접수번호|청구인|성명(법인ㆍ단체명 및 대표자 성명)|생년월일(성별)|" +
        "사업자(법인ㆍ단체)등록번호|청구 내용|공개 방법|열람ㆍ시청|복제ㆍ인화물|수령 방법|직접 방문|정보통신망|수수료|감면 대상 아님|감면 사유|" +
        "보의 공개를 청구합니다|(접수 기관의 장)")]
    public async Task AForm_HoldsThePhrasesOfItsPublishedPdf_InOrder(string file, string phrases)
    {
        var raw = await new HwpDocumentReader().ExtractAsync(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", file), null, TestContext.Current.CancellationToken);

        var text = Bare(raw.Text);
        var position = 0;
        foreach (var phrase in phrases.Split('|'))
        {
            var found = text.IndexOf(Bare(phrase), position, StringComparison.Ordinal);
            Assert.True(found >= 0, $"'{phrase}' is not in {file} after position {position}");
            position = found;
        }
    }

    // Without what differs between the two formats: whitespace, and the Markdown around cells and bold text.
    private static string Bare(string text) => Regex.Replace(text.Replace("<br>", ""), @"[\s|*\\]", "");
}
