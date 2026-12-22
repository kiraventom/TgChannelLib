using TgChannelLib.Model;
using Xunit;

namespace TgChannelLib.Tests;

public class RecognitionFtsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n ")]
    public void BuildMatchQuery_Returns_Null_For_Empty_Prompt(string prompt)
    {
        Assert.Null(RecognitionFts.BuildMatchQuery(prompt));
    }

    [Theory]
    [InlineData("a")]
    [InlineData(" a ")]
    [InlineData("ко")]
    [InlineData(" ко ")]
    [InlineData("\tко\n")]
    public void BuildMatchQuery_Returns_Null_For_Prompt_Shorter_Than_MinPromptLength(string prompt)
    {
        Assert.Null(RecognitionFts.BuildMatchQuery(prompt));
    }

    [Fact]
    public void MinPromptLength_Is_Three()
    {
        Assert.Equal(3, RecognitionFts.MinPromptLength);
    }

    [Theory]
    [InlineData("кофе", "\"кофе\"")]
    [InlineData("  Кофе ", "\"кофе\"")]
    [InlineData("КОФЕ", "\"кофе\"")]
    [InlineData("\tКофе\n", "\"кофе\"")]
    public void BuildMatchQuery_Trims_And_Lowercases_Prompt_And_Wraps_In_Quotes(string prompt, string expected)
    {
        Assert.Equal(expected, RecognitionFts.BuildMatchQuery(prompt));
    }

    [Theory]
    [InlineData("кофе \"Арабика\"", "\"кофе \"\"арабика\"\"\"")]
    [InlineData("\"кофе\"", "\"\"\"кофе\"\"\"")]
    [InlineData("кофе\"", "\"кофе\"\"\"")]
    [InlineData("кофе \"\" чай", "\"кофе \"\"\"\" чай\"")]
    public void BuildMatchQuery_Doubles_Inner_Double_Quotes(string prompt, string expected)
    {
        Assert.Equal(expected, RecognitionFts.BuildMatchQuery(prompt));
    }

    // Спецсимволы и операторы FTS5 внутри кавычек — обычный текст, выражение не ломается.
    [Theory]
    [InlineData("кофе *", "\"кофе *\"")]
    [InlineData("кофе - чай", "\"кофе - чай\"")]
    [InlineData("100% кофе", "\"100% кофе\"")]
    [InlineData("кофе_чай", "\"кофе_чай\"")]
    [InlineData("(кофе)", "\"(кофе)\"")]
    [InlineData("кофе) OR (чай", "\"кофе) or (чай\"")]
    [InlineData("кофе AND чай", "\"кофе and чай\"")]
    [InlineData("кофе OR чай", "\"кофе or чай\"")]
    [InlineData("кофе NOT чай", "\"кофе not чай\"")]
    [InlineData("кофе: чай", "\"кофе: чай\"")]
    [InlineData("кофе ^ чай", "\"кофе ^ чай\"")]
    [InlineData("кофе NEAR/2 чай", "\"кофе near/2 чай\"")]
    public void BuildMatchQuery_Keeps_Fts5_Special_Characters_Inside_Quotes(string prompt, string expected)
    {
        var query = RecognitionFts.BuildMatchQuery(prompt);

        Assert.Equal(expected, query);
        Assert.StartsWith("\"", query);
        Assert.EndsWith("\"", query);
        // Внутри кавычек не остаётся неудвоенных кавычек — выражение остаётся валидной FTS5-фразой.
        Assert.DoesNotContain("\"", query[1..^1].Replace("\"\"", ""));
    }
}
