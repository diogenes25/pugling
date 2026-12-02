using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pugling.Client;

namespace Pugling.Agent.Creator;

/// <summary>The model's answer for a day summary: the sentences only, everything else is decided in C#.</summary>
/// <param name="Text">Two or three German sentences about the day.</param>
public sealed record DaySummaryDraft(string Text);

/// <summary>What a summary run did.</summary>
/// <param name="Day">The day summarised.</param>
/// <param name="Rows">The day's stored rows per subject; empty means there was nothing to summarise.</param>
/// <param name="Text">The accepted text (trimmed), <c>null</c> when none was accepted.</param>
/// <param name="Violations">The rule breaches of the last draft; non-empty means nothing was written.</param>
/// <param name="Written">The text was stored on the server.</param>
public sealed record DaySummaryOutcome(
    DateOnly Day,
    IReadOnlyList<DailyEvaluationResponse> Rows,
    string? Text,
    IReadOnlyList<string> Violations,
    bool Written);

/// <summary>
/// Writes a few sentences about one evaluated day of a child (B-739). The model gets the day's stored figures and writes prose
/// only; C# decides what may stand: not blank, at most <see cref="MaxSentences"/> sentences and <see cref="MaxLength"/>
/// characters, and no number that is not one of the day's figures - the text sits beside the numbers and must not
/// contradict them. One repair round, then nothing is written. The planner never reads the text; a run that fails changes
/// nothing the child owes.
/// </summary>
public sealed partial class DaySummaryWriter(IChatClient chat, SupervisorApi supervisor, IOptions<AgentOptions> options,
    ILogger<DaySummaryWriter> logger)
{
    /// <summary>Sentences a summary may have - "two sentences" with room for one more, never a report.</summary>
    public const int MaxSentences = 3;

    /// <summary>Characters a summary may have; the server takes up to 1000, the reader wants far fewer.</summary>
    public const int MaxLength = 400;

    // The server's default page; the loop in StaleDaysAsync does not rely on it, it advances by what each page returned.
    private const int EvaluationPageSize = 100;

    /// <summary>Summarises <paramref name="day"/> of the child and, unless <paramref name="dryRun"/>, stores the text.</summary>
    public async Task<DaySummaryOutcome> RunAsync(int childId, DateOnly day, bool dryRun, CancellationToken ct)
    {
        IReadOnlyList<DailyEvaluationResponse> rows;
        try
        {
            rows = [.. (await supervisor.ListEvaluationsOfDayAsync(childId, day, ct)).Where(r => !r.Live && r.Day == day)];
        }
        catch (PuglingApiException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.NotFound)
        {
            throw new AgentUsageException(
                $"Kind {childId} ist für dieses Konto nicht sichtbar – es existiert nicht, oder das Konto betreut es nicht.");
        }
        // No figures, no text: a gap day or one outside the window has nothing the sentences could stand beside.
        if (rows.Count == 0) return new DaySummaryOutcome(day, rows, null, [], false);

        var facts = Facts(day, rows);
        var allowed = AllowedNumbers(day, rows);
        IReadOnlyList<string> violations = [];
        string? text = null;
        for (var attempt = 0; attempt <= options.Value.RepairAttempts; attempt++)
        {
            var draft = await DraftAsync(facts, violations, ct);
            text = draft.Text?.Trim();
            violations = Validate(text, allowed);
            if (violations.Count == 0) break;
        }
        if (violations.Count > 0) return new DaySummaryOutcome(day, rows, null, violations, false);

        if (!dryRun) await supervisor.SetDailySummaryAsync(childId, day, new SetDailySummaryDto(text!), ct);
        return new DaySummaryOutcome(day, rows, text, [], !dryRun);
    }

    /// <summary>
    /// The closed days of the evaluated window whose summary a catch-up made stale (B-1432): the nightly run writes them again,
    /// so "the next run replaces it" holds for a catch-up of any day, not only of yesterday.
    /// </summary>
    public async Task<IReadOnlyList<DateOnly>> StaleDaysAsync(int childId, CancellationToken ct)
    {
        // The server cuts the list at a page (100 rows unless asked otherwise); four subjects over the window pass that, and a
        // stale day behind the cut would never be written again. So the whole window is read page by page.
        var rows = new List<DailyEvaluationResponse>();
        while (true)
        {
            var page = await supervisor.ListEvaluationsPageAsync(childId, skip: rows.Count, take: EvaluationPageSize, ct: ct);
            rows.AddRange(page.Items);
            if (page.Items.Count == 0 || page.TotalCount is not { } total || rows.Count >= total) break;
        }
        return [.. rows.Where(r => !r.Live && r.SummaryStale).Select(r => r.Day).Distinct().Order()];
    }

    /// <summary>The rules a summary must pass; empty means accepted.</summary>
    public static IReadOnlyList<string> Validate(string? text, IReadOnlySet<int> allowed)
    {
        if (string.IsNullOrWhiteSpace(text)) return ["Der Text ist leer."];
        var violations = new List<string>();
        if (text.Length > MaxLength)
            violations.Add($"Der Text hat {text.Length} Zeichen, höchstens {MaxLength} sind erlaubt.");
        var sentences = SentenceEnd().Matches(text).Count;
        if (sentences > MaxSentences)
            violations.Add($"Der Text hat {sentences} Sätze, höchstens {MaxSentences} sind erlaubt.");
        // A number the day does not hold is a made-up figure next to the real ones.
        // A digit run too long for an int is no figure of the day either - a breach, never a crash (B-1431).
        foreach (var digits in Number().Matches(text).Select(m => m.Value).Distinct())
            if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || !allowed.Contains(number))
                violations.Add($"Die Zahl {digits} steht nicht in der Auswertung – nenne nur Zahlen aus der Auswertung.");
        return violations;
    }

    /// <summary>
    /// The figures a sentence may name: every count of the day's rows, the practice time in whole minutes (rounded either
    /// way), the number of subjects and the date the facts open with - day, month and year (B-1431).
    /// </summary>
    public static IReadOnlySet<int> AllowedNumbers(DateOnly day, IReadOnlyList<DailyEvaluationResponse> rows)
    {
        var numbers = new HashSet<int> { day.Day, day.Month, day.Year, rows.Count };
        foreach (var r in rows)
        {
            numbers.UnionWith([r.NewWords, r.ConsolidatedWords, r.FellBackWords, r.CorrectAnswers, r.WrongAnswers,
                r.CorrectAnswers + r.WrongAnswers, r.DutiesMet, r.DutiesMissed, r.DutiesMet + r.DutiesMissed,
                r.PracticedSeconds / 60, (r.PracticedSeconds + 59) / 60]);
            numbers.UnionWith(r.ErrorKinds.Values);
            if (r.TasksPlanned is int planned) numbers.Add(planned);
            if (r.TasksStruck is int struck) numbers.Add(struck);
        }
        return numbers;
    }

    /// <summary>The day's figures as the model reads them - one line per subject, German labels, nothing about other days.</summary>
    public static string Facts(DateOnly day, IReadOnlyList<DailyEvaluationResponse> rows)
    {
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"Tagesauswertung vom {day:dd.MM.yyyy}:");
        foreach (var r in rows)
        {
            var subject = string.IsNullOrWhiteSpace(r.SubjectName) ? "ohne Fach" : r.SubjectName;
            var kinds = r.ErrorKinds.Count > 0
                ? ", Fehlerarten: " + string.Join(", ", r.ErrorKinds.OrderBy(k => k.Key, StringComparer.Ordinal)
                    .Select(k => string.Create(CultureInfo.InvariantCulture, $"{k.Key} {k.Value}")))
                : "";
            text.AppendLine(CultureInfo.InvariantCulture,
                $"- {subject}: {r.CorrectAnswers} richtig, {r.WrongAnswers} falsch, {r.NewWords} neue Wörter, {r.ConsolidatedWords} gefestigt, {r.FellBackWords} zurückgefallen, {r.PracticedSeconds / 60} Minuten geübt, Tagespflichten {r.DutiesMet} erfüllt und {r.DutiesMissed} offen{kinds}.");
        }
        return text.ToString();
    }

    private async Task<DaySummaryDraft> DraftAsync(string facts, IReadOnlyList<string> violations, CancellationToken ct)
    {
        List<ChatMessage> messages =
        [
            new(ChatRole.System,
                "Du schreibst für einen Vater eine kurze Zusammenfassung des Lerntags seines Kindes. Schreibe zwei, höchstens "
                + $"{MaxSentences} deutsche Sätze, sachlich und freundlich. Nenne nur Zahlen, die in der Auswertung stehen, und "
                + "erfinde nichts dazu. Keine Ratschläge zur Planung, keine Bewertung des Kindes als Person. "
                + "Antworte als JSON mit dem Feld 'text'."),
            new(ChatRole.User, facts),
        ];
        if (violations.Count > 0)
            messages.Add(new ChatMessage(ChatRole.User,
                "Dein Text verletzt diese Regeln – schreibe ihn neu:\n- " + string.Join("\n- ", violations)));

        var chatOptions = new ChatOptions { Temperature = (float)options.Value.Temperature };
        // Same order as the exercise drafts: the strict schema first, JSON mode with the schema in the prompt as the fallback.
        try
        {
            var response = await chat.GetResponseAsync<DaySummaryDraft>(messages, chatOptions,
                useJsonSchemaResponseFormat: true, cancellationToken: ct);
            if (response.TryGetResult(out var result) && result is not null) return result;
            logger.LogWarning("Das Modell lieferte kein schema-konformes JSON – Rückfall auf den JSON-Modus.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not HttpRequestException)
        {
            logger.LogWarning(ex, "Strukturierte Ausgabe per JSON-Schema fehlgeschlagen – Rückfall auf den JSON-Modus.");
        }

        var fallback = await chat.GetResponseAsync<DaySummaryDraft>(messages, chatOptions,
            useJsonSchemaResponseFormat: false, cancellationToken: ct);
        return fallback.TryGetResult(out var value) && value is not null
            ? value
            : throw new AgentException(
                $"Das Modell '{options.Value.Model}' hat keine verwertbare Zusammenfassung geliefert (JSON mit 'text').");
    }

    // A sentence ends at ., ! or ? followed by whitespace or the end of the text - "z. B." would count twice, which errs strict.
    [GeneratedRegex(@"[.!?](\s|$)")]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"\d+")]
    private static partial Regex Number();
}
