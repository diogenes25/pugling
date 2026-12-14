using System.Globalization;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator.Briefing;
using Pugling.Client;

namespace Pugling.Agent.Creator.Drafting;

/// <summary>
/// Arithmetic exercise with a worked solution (B-1552): vertex-form tasks <c>f(x) = a(x − d)² + e</c>. The model chooses
/// the kind and the numbers and writes the solution in words; C# builds the task text and computes the result
/// (<see cref="VertexForm"/>), then insists the last number of the solution is that result. A task C# cannot compute
/// is a rule violation, so a wrong result never reaches the catalog (B-460).
/// </summary>
public sealed class ArithmeticStrategy(IChatClient chat, CreatorApi creator,
    IOptions<AgentOptions> options, ILogger<ArithmeticStrategy> logger)
    : ExerciseStrategy<ArithmeticDraft, ArithmeticConfig>(chat, creator, options, logger)
{
    /// <inheritdoc/>
    public override string TypeKey => "Arithmetic";

    /// <inheritdoc/>
    protected override string TitleOf(ArithmeticDraft draft) => draft.Title;

    /// <inheritdoc/>
    protected override ArithmeticDraft WithTitle(ArithmeticDraft draft, string title) => draft with { Title = title };

    /// <inheritdoc/>
    protected override string TaskInstruction(CreatorBriefing briefing, GenerationRequest request) =>
        $"""
        Entwirf eine Rechenübung zur Scheitelpunktform f(x) = a(x − d)² + e. Du lieferst je Aufgabe nur Zahlen und den Rechenweg –
        den Aufgabentext und das Ergebnis berechnet das Programm. Jede Aufgabe hat:
        'kind' = eine der Fragearten {string.Join(", ", VertexForm.Kinds)} (VertexX: x-Koordinate des Scheitelpunkts, VertexY: y-Koordinate,
        ValueAt: Funktionswert f(x) an einer Stelle, Root: die größere Nullstelle),
        'a', 'd', 'e' = die Zahlen der Funktion (a ungleich 0, höchstens zwei Nachkommastellen, Betrag höchstens 100),
        'x' = nur bei ValueAt die Stelle, sonst weglassen,
        'steps' = der Rechenweg auf Deutsch, eine Zeile je Schritt, getrennt durch Zeilenumbruch; die LETZTE Zeile ist das Ergebnis
        (zum Beispiel "x = 3") und enthält als letzte Zahl genau dieses Ergebnis.
        Root geht nur, wenn −e/a eine positive Quadratzahl ist (zum Beispiel a = 1, e = −4 oder a = −2, e = 8).
        Wechsle die Fragearten und die Zahlen ab; bleibe bei kleinen, ganzen Zahlen.
        """;

    /// <inheritdoc/>
    protected override ArithmeticDraft Normalize(ArithmeticDraft draft, CreatorBriefing briefing, GenerationRequest request) =>
        draft with { Tasks = Take(draft.Tasks, request.ItemCount)! };

    /// <inheritdoc/>
    protected override IReadOnlyList<string> Validate(ArithmeticDraft draft, CreatorBriefing briefing, GenerationRequest request)
    {
        var violations = new Violations();
        var tasks = draft.Tasks ?? [];
        DraftRules.Title(violations, draft.Title, briefing);
        DraftRules.Count(violations, tasks.Count, request);

        var prompts = new List<string>();
        foreach (var (task, index) in tasks.Select((task, index) => (task, index)))
        {
            var label = $"Aufgabe {index + 1}";
            if (VertexForm.Problem(task?.Kind, task?.A ?? 0m, task?.D ?? 0m, task?.E ?? 0m, task?.X) is { } problem)
            {
                violations.Add($"{label}: {problem}");
                continue;
            }
            var answer = VertexForm.Answer(task!.Kind, task.A, task.D, task.E, task.X)!.Value;
            prompts.Add(VertexForm.Prompt(task.Kind, task.A, task.D, task.E, task.X));
            if (string.IsNullOrWhiteSpace(task.Steps))
                violations.Add($"{label}: der Rechenweg fehlt.");
            else if (VertexForm.LastNumber(task.Steps) != answer)
                violations.Add($"{label}: die letzte Zahl des Rechenwegs muss das Ergebnis {answer.ToString(CultureInfo.InvariantCulture)} sein " +
                               $"(gefunden: {VertexForm.LastNumber(task.Steps)?.ToString(CultureInfo.InvariantCulture) ?? "keine Zahl"}).");
        }
        DraftRules.NoDuplicates(violations, prompts, "Aufgabenstellungen");
        return violations.Messages;
    }

    /// <inheritdoc/>
    protected override IReadOnlyList<string> ExpectedAnswers(ArithmeticDraft draft) =>
        [.. draft.Tasks.Select(t => VertexForm.Answer(t.Kind, t.A, t.D, t.E, t.X)!.Value.ToString(CultureInfo.InvariantCulture))];

    /// <inheritdoc/>
    protected override Task<ExercisePayload<ArithmeticConfig>> ToPayloadAsync(ArithmeticDraft draft,
        CreatorBriefing briefing, GenerationRequest request, CancellationToken ct)
    {
        var config = new ArithmeticConfig
        {
            Problems =
            [
                .. draft.Tasks.Select(t => new ArithmeticProblem(VertexForm.Prompt(t.Kind, t.A, t.D, t.E, t.X),
                    VertexForm.Answer(t.Kind, t.A, t.D, t.E, t.X)!.Value, 0m, t.Steps.Trim())),
            ],
        };
        return Task.FromResult(Payload(draft.Title, config, briefing, request));
    }
}
