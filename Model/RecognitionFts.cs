namespace TgChannelLib.Model;

/// <summary>
/// Хелпер для полнотекстового поиска по <c>Recognitions.Text</c> через виртуальную таблицу
/// <c>"RecognitionsFts"</c> (FTS5, external content = <c>Recognitions</c>, rowid = <c>RecognitionId</c>),
/// которую создаёт миграция <c>AddRecognitionFts</c>.
/// <para>
/// Почему trigram: пользователь ищет по подстроке (как раньше <c>LIKE '%...%'</c>), а не по целым
/// словам, поэтому стандартные токенайзеры (unicode61/porter) не подходят. Trigram режет текст на
/// перекрывающиеся тройки символов, так что <c>MATCH '"коф"'</c> находит «кофе» в любом месте строки,
/// включая середину слова. Отсюда же порог <see cref="MinPromptLength"/> = 3: строка короче трёх
/// символов не содержит ни одной тройки, и trigram-индекс по ней ничего не находит (для таких
/// запросов вызывающий код должен либо не искать вовсе, либо падать на LIKE).
/// </para>
/// </summary>
public static class RecognitionFts
{
    /// <summary>
    /// Минимальная длина запроса (после <see cref="string.Trim()"/>) для поиска через trigram.
    /// Совпадает с текущим порогом поиска в TgChannelSearch (<c>SearchService.MinPromptLength</c>).
    /// </summary>
    public const int MinPromptLength = 3;

    /// <summary>
    /// Строит значение для <c>WHERE "RecognitionsFts" MATCH @q</c> из пользовательского запроса.
    /// <para>
    /// Запрос нормализуется (<c>Trim()</c> + <c>ToLowerInvariant()</c>) и оборачивается в FTS5-фразу
    /// в двойных кавычках; внутренние кавычки удваиваются (<c>"</c> → <c>""</c>). Внутри кавычек
    /// FTS5 не разбирает операторы и спецсимволы (<c>*</c>, <c>-</c>, <c>^</c>, <c>AND</c>, <c>OR</c>,
    /// <c>:</c>, <c>%</c>, <c>_</c> и т.п.) — всё это ищется как обычный текст, так что MATCH-выражение
    /// безопасно для произвольного ввода (параметризуется как <c>@q</c>, не склеивается в SQL).
    /// </para>
    /// <para>Контракт: пустой/пробельный запрос или строка короче <see cref="MinPromptLength"/>
    /// символов после <c>Trim()</c> → возвращается <c>null</c> (искать через FTS нечего).</para>
    /// </summary>
    /// <param name="prompt">Сырой текст запроса пользователя.</param>
    /// <returns>FTS5 MATCH-выражение вида <c>"..."</c> либо <c>null</c>, если запрос слишком короткий.</returns>
    public static string BuildMatchQuery(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return null;

        var normalized = prompt.Trim().ToLowerInvariant();
        if (normalized.Length < MinPromptLength)
            return null;

        return "\"" + normalized.Replace("\"", "\"\"") + "\"";
    }
}
