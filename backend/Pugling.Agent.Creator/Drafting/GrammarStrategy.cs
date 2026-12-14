using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pugling.Agent.Creator.Briefing;
using Pugling.Client;

namespace Pugling.Agent.Creator.Drafting;

/// <summary>
/// Grammar exercise: transformation and rule tasks with exactly one correct answer. The rule hint is
/// deliberately part of the draft - it turns a quiz into an exercise you learn something from.
/// </summary>
public sealed class GrammarStrategy(IChatClient chat, CreatorApi creator,
    IOptions<AgentOptions> options, ILogger<GrammarStrategy> logger)
    : ExerciseStrategy<GrammarDraft, GrammarConfig>(chat, creator, options, logger)
{
    /// <inheritdoc/>
    public override string TypeKey => "Grammar";

    /// <inheritdoc/>
    protected override string TitleOf(GrammarDraft draft) => draft.Title;

    /// <inheritdoc/>
    protected override GrammarDraft WithTitle(GrammarDraft draft, string title) => draft with { Title = title };

    /// <inheritdoc/>
    protected override string TaskInstruction(CreatorBriefing briefing, GenerationRequest request) =>
        $"""
        Entwirf eine Grammatikübung zu {briefing.SourceLang}. 'instruction' ist die deutsche
        Arbeitsanweisung für das ganze Blatt. Jede Aufgabe hat in 'prompt' den Ausgangssatz bzw. die
        Aufgabenstellung, in 'answer' die einzig richtige Lösung (nur das, was das Kind schreiben soll)
        und in 'ruleHint' einen kurzen deutschen Hinweis, der genau diesen Fall erklärt (warum diese Form hier
        richtig ist) – nicht dieselbe Regelzeile für mehrere Aufgaben.
        Die Lösung ist eindeutig – keine Aufgabe, bei der mehrere Formen richtig wären. Die Lösung steht nie schon
        im Aufgabentext; Grundform oder Auswahl (some/any) gehören in runde Klammern: "There isn't ___ milk. (some/any)".
        """;

    /// <inheritdoc/>
    protected override GrammarDraft Normalize(GrammarDraft draft, CreatorBriefing briefing, GenerationRequest request) =>
        draft with { Tasks = Take(draft.Tasks, request.ItemCount)! };

    /// <inheritdoc/>
    protected override IReadOnlyList<string> Validate(GrammarDraft draft, CreatorBriefing briefing,
        GenerationRequest request)
    {
        var violations = new Violations();
        // If 'tasks' is missing from the model JSON this is null - as an empty list it becomes a rule violation.
        var tasks = draft.Tasks ?? [];
        DraftRules.Title(violations, draft.Title, briefing);
        DraftRules.NotBlank(violations, draft.Instruction, "Die Arbeitsanweisung");
        DraftRules.Count(violations, tasks.Count, request);
        DraftRules.NoDuplicates(violations, tasks.Select(t => t?.Prompt), "Aufgabenstellungen");
        // B-1566: the same rule line under several tasks explains none of them - each hint has to name its own case.
        DraftRules.NoDuplicates(violations, tasks.Select(t => t?.RuleHint), "Regelhinweise (jede Aufgabe braucht ihren eigenen Fall)");
        DraftRules.CoversRequiredWords(violations, briefing,
            tasks.Select(t => $"{t?.Prompt} {t?.Answer}"), exact: false, slotFree: true);

        foreach (var (task, index) in tasks.Select((task, index) => (task, index)))
        {
            DraftRules.NotBlank(violations, task?.Prompt, $"Aufgabe {index + 1}: die Aufgabenstellung");
            DraftRules.NotBlank(violations, task?.Answer, $"Aufgabe {index + 1}: die Lösung");
            DraftRules.PromptDiffersFromAnswer(violations, task?.Prompt, task?.Answer, index);
            DraftRules.AnswerNotInPrompt(violations, task?.Prompt, task?.Answer, index);
            DraftRules.AnswerWithoutPlaceholder(violations, task?.Answer, $"Aufgabe {index + 1}");
        }

        return violations.Messages;
    }

    /// <inheritdoc/>
    protected override IReadOnlyList<string> ExpectedAnswers(GrammarDraft draft) =>
        [.. draft.Tasks.Select(t => t.Answer.Trim())];

    /// <inheritdoc/>
    protected override Task<ExercisePayload<GrammarConfig>> ToPayloadAsync(GrammarDraft draft,
        CreatorBriefing briefing, GenerationRequest request, CancellationToken ct)
    {
        var config = new GrammarConfig
        {
            Instruction = draft.Instruction.Trim(),
            Tasks =
            [
                .. draft.Tasks.Select(t => new GrammarTask(t.Prompt.Trim(), t.Answer.Trim(),
                    string.IsNullOrWhiteSpace(t.RuleHint) ? null : t.RuleHint.Trim())),
            ],
        };

        return Task.FromResult(Payload(draft.Title, config, briefing, request));
    }
}
