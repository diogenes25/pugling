using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Pugling.Api.Auth;

namespace Pugling.Api.Tests;

/// <summary>
/// Turns four conventions from CLAUDE.md into a gate (docs/codequalitaet-gates-plan.md, B4). They have
/// been followed without exception so far – but enforced by nothing: a generated controller with
/// <c>return BadRequest("…")</c> compiles, runs, returns a <c>ProblemDetails</c> without a <c>code</c>,
/// and no test notices.
/// <para>
/// Every test carries a <b>self-protection against a false green</b>: if the reflection or the source
/// scan does not engage (renamed namespace, moved folder, wrong attribute), it finds nothing and would
/// pass with an empty check. That's why every test additionally verifies that it actually saw enough.
/// </para>
/// </summary>
public class ConventionGuardTests
{
    // The surface and the route resolution come from `ApiSurface`, so that this guard, the ownership matrix
    // (C1) and the coverage guard (C4) see the same definition of "action" and the same route.
    private static IEnumerable<Type> Controllers() => ApiSurface.Controllers();

    private static IEnumerable<MethodInfo> Actions(Type controller) => ApiSurface.Actions(controller);

    // ─────────────────────────────────────────────────────── (a) errors only through ProblemWithCode

    [Fact]
    public void Actions_Melden_Fehler_Nur_Ueber_ProblemWithCode()
    {
        // A source scan instead of reflection: the convention concerns the method *body*, which reflection does not see.
        var controllerDir = Path.Combine(RepoRoot(), "backend", "Pugling.Api", "Controllers");
        var files = Directory.GetFiles(controllerDir, "*.cs", SearchOption.AllDirectories);

        // `BadRequest(` and a *raw* `Problem(`. The negative lookbehind separates `ProblemWithCode(` and
        // `ValidationProblem(`: there "Problem" is not followed by "(", or a word character precedes it.
        var forbidden = new Regex(@"\bBadRequest\s*\(|(?<!\w)Problem\s*\(", RegexOptions.Compiled);
        var blessed = new Regex(@"\bProblemWithCode\s*\(", RegexOptions.Compiled);

        var offenders = new List<string>();
        var blessedHits = 0;
        foreach (var file in files)
        {
            var lineNo = 0;
            foreach (var raw in File.ReadLines(file))
            {
                lineNo++;
                var line = raw.TrimStart();
                if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith('*'))
                    continue; // comments quote the rule, they do not violate it.
                if (blessed.IsMatch(line))
                    blessedHits++;
                if (forbidden.IsMatch(line))
                    offenders.Add($"{Path.GetFileName(file)}:{lineNo}: {line}");
            }
        }

        // Self-protection: the scan must really have read the folder - there are plenty of controllers and
        // three-digit numbers of `ProblemWithCode` calls.
        Assert.True(files.Length >= 30, $"Too few controller files found ({files.Length}) - wrong path?");
        Assert.True(blessedHits >= 100, $"Too few ProblemWithCode calls found ({blessedHits}) - the scan does not bite.");
        Assert.True(offenders.Count == 0,
            "Errors have to go through this.ProblemWithCode(ApiErrors.…) (RFC 7807 + a machine-readable code):\n"
            + string.Join("\n", offenders));
    }

    // ─────────────────────────────────────────────────────── (e) no generic Conflict in a controller

    [Fact]
    public void Controller_Nennt_Keinen_Generischen_Conflict_Code()
    {
        // ApiErrors.Conflict is the framework/middleware safety net (ApiErrors.ForStatus) for a 409 that
        // reaches no more specific handling - a controller that reaches for it directly always had a more
        // specific business condition available (B-101: AuthController had DuplicateEmail two files away,
        // ExerciseCategoriesController's sibling chapter check already had its own code). An empty exception
        // list is the point: the moment a fourth generic use appears, it gets its own code before this test
        // is touched, not an entry added to a list that would otherwise only grow.
        var controllerDir = Path.Combine(RepoRoot(), "backend", "Pugling.Api", "Controllers");
        var files = Directory.GetFiles(controllerDir, "*.cs", SearchOption.AllDirectories);
        var forbidden = new Regex(@"\bApiErrors\.Conflict\b", RegexOptions.Compiled);

        var offenders = new List<string>();
        foreach (var file in files)
        {
            var lineNo = 0;
            foreach (var raw in File.ReadLines(file))
            {
                lineNo++;
                var line = raw.TrimStart();
                if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith('*'))
                    continue;
                if (forbidden.IsMatch(line))
                    offenders.Add($"{Path.GetFileName(file)}:{lineNo}: {line}");
            }
        }

        Assert.True(files.Length >= 30, $"Too few controller files found ({files.Length}) - wrong path?");
        Assert.True(offenders.Count == 0,
            "A controller reports a domain conflict through its own ApiErrors code, not the generic one "
            + "(see ApiErrors.Conflict itself - it stays the fallback of ApiErrors.ForStatus):\n"
            + string.Join("\n", offenders));
    }

    // ─────────────────────────────────────────────────────── (f) one placeholder name per collection segment

    /// <summary>
    /// Pinned red list (B-101/B-121): every entry is a literal path segment that today carries more than one
    /// placeholder name in different routes. Each tuple is either a real debt (two names for the SAME entity,
    /// never unified) or a different entity reached through the same literal segment (correct, not debt) -
    /// the reason column carries that distinction, the pinning mechanism itself does not need to. A new entry
    /// here is new scope, not decoration: it means either a genuinely new inconsistency was introduced, or an
    /// existing one was found and not yet fixed - either way it is meant to draw attention when it grows.
    /// </summary>
    private static readonly (string Segment, string Name, string Reason)[] PlaceholderRedList =
    [
        ("exercises", "exerciseId", "debt: ExerciseGrantsController/ExerciseMediaController vs. `id` in ExerciseCatalogController/ExercisePreviewController - same Exercise entity"),
        ("media", "assetId", "debt: MediaVariantsController vs. `id` in MediaAssetsController - same MediaAsset entity"),
        ("media", "linkId", "correct: a MediaLink is a different entity, reached through the same literal 'media' segment"),
        ("vocabulary", "vocabularyId", "debt: VocabularyMediaController vs. `id` in VocabularyStoreController - same Vocabulary store entry"),
        ("vocabulary", "exerciseId", "correct: the vocabulary EXERCISE type route (textbook-series/…/units/…/vocabulary/{exerciseId}) is a different entity"),
        ("tags", "id", "debt: VocabularyTagsController's nested tags/{id} vs. `tagId` in TagsController - same Tag entity"),
        ("units", "seriesUnitId", "debt: ExerciseRoutes.Base vs. `unitId` in SeriesUnitsController - same SeriesUnit entity"),
    ];

    private static readonly Regex PlaceholderSegment = new(@"^\{(?<name>[A-Za-z0-9_]+)(?::[^}]*)?\}$", RegexOptions.Compiled);

    [Fact]
    public void Sammlungs_Segment_Traegt_Hoechstens_Einen_Platzhalternamen()
    {
        // Walk every route template pairwise: a literal segment immediately followed by a placeholder segment
        // is the pair this guard cares about ("exercises/{exerciseId}" -> ("exercises", "exerciseId")).
        var observed = new List<(string Segment, string Name)>();
        foreach (var controller in ApiSurface.Controllers())
            foreach (var action in ApiSurface.ActionsIncludingInherited(controller))
            {
                var segments = ApiSurface.RouteOf(controller, action).Split('/');
                for (var i = 0; i < segments.Length - 1; i++)
                {
                    if (PlaceholderSegment.IsMatch(segments[i])) continue;
                    var next = PlaceholderSegment.Match(segments[i + 1]);
                    if (next.Success)
                        observed.Add((segments[i], next.Groups["name"].Value));
                }
            }

        var redListBysegment = PlaceholderRedList.ToLookup(r => r.Segment, r => r.Name);
        var offenders = new List<string>();
        foreach (var group in observed.GroupBy(o => o.Segment))
        {
            var remaining = group.Select(o => o.Name).Distinct()
                .Where(n => !redListBysegment[group.Key].Contains(n))
                .ToList();
            if (remaining.Count > 1)
                offenders.Add($"{group.Key}: {string.Join(", ", remaining)} (not on the red list)");
        }

        Assert.True(observed.Count >= 150, $"Too few segment/placeholder pairs found ({observed.Count}) - the reflection does not bite.");
        Assert.True(offenders.Count == 0,
            "A collection segment carries more than one placeholder name without being on the red list "
            + "(a new finding, or a new route with a second name):\n" + string.Join("\n", offenders));
    }

    // ─────────────────────────────────────────────────────── (g) unpaginated array GETs are pinned

    private static bool ReturnsCollection(MethodInfo action)
    {
        var t = action.ReturnType;
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Task<>))
            t = t.GetGenericArguments()[0];
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ActionResult<>))
            t = t.GetGenericArguments()[0];
        return t != typeof(string) && t.IsGenericType
            && typeof(System.Collections.IEnumerable).IsAssignableFrom(t);
    }

    /// <summary>
    /// Exact pin (B-121), measured 2026-08-06 - deliberately not an upper bound: a shrinking count is just as
    /// much a deliberate line as a growing one (README, "Der Nenner ist die Falle"). It shrinks when an
    /// endpoint gains pagination (B-121 form (a), not decided/built here - that changes response shape for
    /// existing unbounded callers and is a product decision, not an "Aufräumen"); it grows when a new
    /// unpaginated array `GET` is added.
    /// </summary>
    // 35 since B-12: ExerciseRatingsController.List holds at most one row per creator, the same bound
    // as the grants list beside it.
    // 29 since B-122: the six top-level collections (subjects, tags, vocabulary tags, children, study plans,
    // student plans) gained an optional `take` without a default.
    // 31 since B-628: the fixed feedback reasons (eight, closed in the contract) and the child's unseen notices (only
    // entries a supervisor marked done and the child has not acknowledged). The supervisor's feedback list takes `take`.
    // 34 since B-742 and B-750 (merged): the grade levels of one child, child and supervisor side - one row per vocabulary
    // subject of the child's active plans, so bounded by the subjects it learns; and the child's upcoming class tests
    // (only planned ones from today on - a handful per child).
    // 35 since B-377: the child's unread praise - at most five by design (decision 5, `PraiseService.OverlayLimit`); the
    // sender's list takes `take`.
    // 36 since B-731 (merged): the pauses of one child - entered by hand, a few a year.
    // 37 since B-734: the days without a daily plan - at most one per day of the period, and only since the planner is on.
    // 38 since B-654: a child's school homework - fetched live from WebUntis for a period of at most a school year, which
    // the school bounds by itself; nothing is stored that a page could cut.
    // 39 since B-1159: the towers of a tower-game run - exactly TowerGameService.TowerSlots rows, fixed by the field.
    // 40 since B-221: the child's award ladder - one row per ProgressMetric value, fixed by the enum.
    // 41 since B-3202: the scanned pages of one class test - at most ClassTestScanService.MaxPagesPerTest by design.
    // 46 since B-3101 (+1) and B-1761/B-1762 (+4, teacher assignments, school assignments, marked positions): the target status of one child - one row per vocabulary subject with a confirmed homework assignment, so
    // bounded by the subjects it learns.
    // 47 since B-6200: the exercise-creator orders of one child - open homeworks with a confirmed unit and no position, not yet
    // due: a handful per child, and an order that cannot be paged away (a cut would hide one).
    private const int UnpaginatedArrayGetCount = 47;

    [Fact]
    public void Unpaginierte_Array_GETs_Sind_Gepinnt()
    {
        var offenders = new List<string>();
        foreach (var controller in ApiSurface.Controllers())
            foreach (var action in ApiSurface.ActionsIncludingInherited(controller))
            {
                if (ApiSurface.MethodOf(action) != "GET") continue;
                if (!ReturnsCollection(action)) continue;
                if (action.GetParameters().Any(p => p.Name!.Equals("take", StringComparison.OrdinalIgnoreCase))) continue;
                offenders.Add($"{controller.Name}.{action.Name} [{RouteOf(controller, action)}]");
            }

        Assert.True(offenders.Count == UnpaginatedArrayGetCount,
            $"{offenders.Count} unpaginated array GETs found, {UnpaginatedArrayGetCount} pinned. "
            + "A new number is a deliberate line (README, \"Der Nenner ist die Falle\"), not a silent "
            + "adjustment:\n" + string.Join("\n", offenders.OrderBy(x => x)));
    }

    // ─────────────────────────────────────────────────────── (c) the contract lives in Pugling.Contracts

    [Fact]
    public void Vertragstypen_Sind_Global_Namens_Eindeutig()
    {
        // The OpenAPI generator keys schemas by the *simple* type name: two identically named records in
        // different namespaces merge silently into one schema. The bug is invisible in the contract and only
        // surfaces in the generated client.
        var types = typeof(PointKind).Assembly.GetTypes()
            .Where(t => t.IsPublic && !t.IsNested)
            .ToList();

        var duplicates = types.GroupBy(t => t.Name)
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key}: {string.Join(", ", g.Select(t => t.Namespace))}")
            .ToList();

        Assert.True(types.Count >= 200, $"Too few contract types found ({types.Count}) - wrong assembly?");
        Assert.True(duplicates.Count == 0,
            "Contract types with the same name merge into one OpenAPI schema:\n" + string.Join("\n", duplicates));
    }

    [Fact]
    public void Actions_Geben_Nur_Vertragstypen_Zurueck()
    {
        // "Project DTOs as records - never return EF entities" (CLAUDE.md), captured mechanically: whatever an
        // action returns as a payload must come from Pugling.Contracts. A returned entity would drag
        // navigations and internal fields into the response.
        var contracts = typeof(PointKind).Assembly;
        var apiAssembly = typeof(Program).Assembly;
        var offenders = new List<string>();
        var checkedActions = 0;

        foreach (var controller in Controllers())
            foreach (var action in Actions(controller))
            {
                var payload = PayloadType(action.ReturnType);
                if (payload is null)
                    continue; // IActionResult without a type parameter - nothing to check
                checkedActions++;
                foreach (var leaf in LeafTypes(payload))
                    if (leaf.Assembly == apiAssembly)
                        offenders.Add($"{controller.Name}.{action.Name} → {leaf.Name} (lives in Pugling.Api, not in the contract)");
            }

        Assert.True(checkedActions >= 100, $"Too few typed actions found ({checkedActions}) - the reflection does not bite.");
        Assert.True(contracts.GetTypes().Length > 0);
        Assert.True(offenders.Count == 0,
            "Response types belong in the contract project (never EF entities):\n" + string.Join("\n", offenders));
    }

    // ─────────────────────────────────────────────────────── (d) pass the CancellationToken on

    [Fact]
    public void Async_Actions_Nehmen_Einen_CancellationToken()
    {
        // "Pass the CancellationToken on" (CLAUDE.md) starts at the action: without the parameter there is
        // nothing to pass on, and an aborted request keeps running server-side.
        //
        // It was a growth barrier with a baseline until 2026-07-30, because the convention was *not* followed
        // in the existing code (189 of 337 async actions without a token, measured on 2026-07-29) - a hard rule
        // would only have been switchable back then. The backlog is worked off, so it now holds hard like the
        // other three of this class.
        //
        // What this guard does *not* check: that the token actually arrives. It sees the **signature** of the
        // action, not the chain behind it. A helper without a token parameter hides every call in its body from
        // CA2016, and in lambdas the analyzer stays silent anyway - while working off the backlog that was
        // exactly the failure class (an abort leak in `MediaAssetsController.Upload` sat behind an action that
        // had the token long since, and was therefore never visible here).
        var offenders = new List<string>();
        var checkedActions = 0;

        foreach (var controller in Controllers())
            foreach (var action in Actions(controller))
            {
                // Async actions only: a synchronous one has no cancellable work.
                if (!typeof(Task).IsAssignableFrom(action.ReturnType))
                    continue;
                checkedActions++;
                if (!action.GetParameters().Any(p => p.ParameterType == typeof(CancellationToken)))
                    offenders.Add($"{controller.Name}.{action.Name}");
            }

        Assert.True(checkedActions >= 150, $"Too few async actions found ({checkedActions}) - the reflection does not bite.");
        Assert.True(offenders.Count == 0,
            $"{offenders.Count} async action(s) without a CancellationToken. The token belongs as the last "
            + "parameter on the action (`CancellationToken ct = default` - the default value is needed "
            + "because C# allows no required parameter after the optional `[FromQuery]` values) "
            + "and from there into every EF/service call:\n" + string.Join("\n", offenders));
    }

    // ─────────────────────────────────────────────────────── (b) ownership through the shared filters

    [Fact]
    public void Actions_Unter_ChildId_Oder_PlanId_Tragen_Den_Ownership_Filter()
    {
        // "For endpoints under {planId} use the PlanOwnershipFilter, under {childId} the ChildOwnershipFilter
        // (do not repeat it inline)" - CLAUDE.md. A new route without the filter is an IDOR hole.
        var offenders = new List<string>();
        var checkedActions = 0;

        foreach (var controller in Controllers())
        {
            var classFilters = ServiceFilterTypes(controller.GetCustomAttributes<ServiceFilterAttribute>(inherit: true));
            foreach (var action in Actions(controller))
            {
                var route = RouteOf(controller, action);
                var needsChild = route.Contains("{childId", StringComparison.Ordinal);
                var needsPlan = route.Contains("{planId", StringComparison.Ordinal);
                if (!needsChild && !needsPlan)
                    continue;
                if (OwnershipExceptions.Contains($"{controller.Name}.{action.Name}"))
                    continue;

                checkedActions++;
                var filters = classFilters
                    .Concat(ServiceFilterTypes(action.GetCustomAttributes<ServiceFilterAttribute>(inherit: false)))
                    .ToList();
                if (needsChild && !filters.Contains(typeof(ChildOwnershipFilter)))
                    offenders.Add($"{controller.Name}.{action.Name} ({route}) without ChildOwnershipFilter");
                if (needsPlan && !filters.Contains(typeof(PlanOwnershipFilter)))
                    offenders.Add($"{controller.Name}.{action.Name} ({route}) without PlanOwnershipFilter");
            }
        }

        Assert.True(checkedActions >= 50, $"Too few child-/plan-bound actions found ({checkedActions}) - the route resolution does not bite.");
        Assert.True(offenders.Count == 0,
            "Kindes-/plan-gebundene Actions brauchen den geteilten Ownership-Filter:\n" + string.Join("\n", offenders));
    }

    /// <summary>
    /// Deliberate exceptions to (b) – **not** a catch-all, but decisions with a reason. If this list
    /// grows, the reason belongs with it, otherwise it hollows out the gate.
    /// </summary>
    private static readonly HashSet<string> OwnershipExceptions = [];

    // ─────────────────────────────────────────────────────── (f) anonymous means throttled

    [Fact]
    public void Anonyme_Actions_Tragen_EnableRateLimiting()
    {
        // B-120: after B-48, all five anonymously reachable actions carry [EnableRateLimiting("login")] -
        // but that is five correctly set attributes, not a rule. This gate is the mechanical version: the
        // next [AllowAnonymous] action that forgets the brake turns this test red instead of staying
        // unnoticed until a public instance meets it. Empty exception list on purpose (see below).
        var offenders = new List<string>();
        var checkedActions = 0;

        foreach (var controller in Controllers())
        {
            var classHasAllowAnonymous = controller.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true) is not null;
            var classHasRateLimiting = controller.GetCustomAttribute<EnableRateLimitingAttribute>(inherit: true) is not null;
            foreach (var action in Actions(controller))
            {
                var isAnonymous = classHasAllowAnonymous || action.GetCustomAttribute<AllowAnonymousAttribute>(inherit: false) is not null;
                if (!isAnonymous)
                    continue;
                if (AnonymousRateLimitExceptions.Contains($"{controller.Name}.{action.Name}"))
                    continue;

                checkedActions++;
                var hasRateLimiting = classHasRateLimiting || action.GetCustomAttribute<EnableRateLimitingAttribute>(inherit: false) is not null;
                if (!hasRateLimiting)
                    offenders.Add($"{controller.Name}.{action.Name} ([AllowAnonymous] without [EnableRateLimiting])");
            }
        }

        Assert.True(checkedActions >= 5, $"Too few anonymous actions found ({checkedActions}) - the reflection does not bite.");
        Assert.True(offenders.Count == 0,
            "Anonym erreichbare Actions brauchen eine Ratenbegrenzung:\n" + string.Join("\n", offenders));
    }

    /// <summary>
    /// Deliberately empty: every anonymous action today is a write (login/registration) and needs the
    /// brake. An anonymous **read** endpoint would be a legitimate exception - add it here with a reason
    /// when one exists, so the list stays a set of decisions instead of a catch-all.
    /// </summary>
    private static readonly HashSet<string> AnonymousRateLimitExceptions = [];

    // ─────────────────────────────────────── (e2) the supervisor's evaluation never travels to a student (B-733)

    /// <summary>
    /// B-733 AK 6: the evaluation types (day rows, profile, problem words) carry error kinds and a child's statistics; no
    /// action a student token can reach may return one anywhere in its payload graph - else a child reads its brother's
    /// numbers through a shared read view. B-734 AK 7 adds the daily plan: in shadow mode it has no effect, so the child must
    /// not see it. Red if such a type is returned by an action without a gate that hides it from the student.
    /// </summary>
    [Fact]
    public void Auswertungstypen_Erreichen_Keinen_Studenten()
    {
        Type[] secret = [typeof(DailyEvaluationResponse), typeof(EvaluationProfileResponse), typeof(ProblemWordResponse),
            typeof(DailyPlanResponse), typeof(DailyTaskResponse), typeof(DailyTaskCandidatesResponse)];
        var offenders = new List<string>();
        var inScope = 0;
        foreach (var controller in Controllers())
        {
            var classGated = HidesFromStudent(controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true));
            foreach (var action in ApiSurface.ActionsIncludingInherited(controller))
            {
                if (PayloadType(action.ReturnType) is not { } payload || !Graph(payload, []).Any(secret.Contains))
                    continue;
                inScope++;
                var open = action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: false).Any();
                if (!open && (classGated || HidesFromStudent(action.GetCustomAttributes<AuthorizeAttribute>(inherit: false))))
                    continue;
                offenders.Add($"{ApiSurface.Key(controller, action)} ({RouteOf(controller, action)})");
            }
        }

        Assert.True(inScope >= 3, $"Too few actions with an evaluation type found ({inScope}) - the reflection does not bite.");
        Assert.True(offenders.Count == 0,
            "An evaluation type must not reach a Student token - gate the action without Student:\n" + string.Join("\n", offenders));
    }

    // Every type reachable from a payload: generic arguments, array elements and public properties, each visited once.
    private static IEnumerable<Type> Graph(Type type, HashSet<Type> seen)
    {
        if (!seen.Add(type)) yield break;
        yield return type;
        var next = type.IsArray && type.GetElementType() is { } element ? [element]
            : type.IsGenericType ? type.GetGenericArguments()
            : type.Assembly == typeof(PointKind).Assembly ? type.GetProperties().Select(p => p.PropertyType).ToArray()
            : [];
        foreach (var t in next)
            foreach (var leaf in Graph(t, seen))
                yield return leaf;
    }

    // ─────────────────────────────────────────────────────── (e) a solution never travels to a student

    [Fact]
    public void Actions_Mit_Loesungsfeld_Sind_Vor_Dem_Studenten_Gegated()
    {
        // The reach of a *read* DTO is a property of its type, not of the endpoint that happens to return it
        // (B-80/E1). The sharpest case of that is a named solution: `ItemReport.Answer` carried the answer of
        // every card - also of cards the child had never been shown - and no ownership check catches it,
        // because the plan really is the child's own (B-82).
        //
        // So the rule follows the secret, not the folder: whatever names a solution anywhere in its payload
        // graph has to be gated to a role set *without* Student. Creator-gated satisfies it just as well as
        // supervisor-gated - an author must see the answer of the exercise they are writing.
        //
        // Why not "DTO under Contracts.Supervisor ⇒ Roles.Supervisor", which was the original plan (B-82/E3):
        // measured, that takes ten exceptions, and six of them enumerate the normal case - a child reads its
        // own study plan and its own big goals, so `PlanResponse`/`ObjectiveResponse` are dual-read *as types*
        // (`StudentPlansController` is even Student-only by design). By E4's own argument an exception list
        // that lists the normal case proves nothing. The tier folder is a proxy; the solution field is the thing.
        var offenders = new List<string>();
        var inScope = new List<string>();
        // Those a student token could actually reach - the set an exception has to be justified against.
        var reachable = new List<string>();

        foreach (var controller in Controllers())
        {
            var classGated = HidesFromStudent(controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true));
            // Inherited actions on purpose (not the shared `Actions()`): the exercise CRUD lives on
            // `ExerciseControllerBase` and returns `ExerciseResponse<TConfig>` - the sharpest solution fields
            // of the API sit there, and `DeclaredOnly` would hide all of them from this gate.
            foreach (var action in ApiSurface.ActionsIncludingInherited(controller))
            {
                var payload = PayloadType(action.ReturnType);
                if (payload is null)
                    continue; // IActionResult without a type parameter - no payload to judge
                if (SolutionFieldIn(payload, [], depth: 0) is not { } field)
                    continue;

                var key = ApiSurface.Key(controller, action);
                inScope.Add(key);
                // `[AllowAnonymous]` wins over any [Authorize] above it, so an action carrying it is open to
                // everyone - worse than open to a child. Judging the roles alone would call that gated.
                var open = action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: false).Any();
                if (!open && (classGated || HidesFromStudent(action.GetCustomAttributes<AuthorizeAttribute>(inherit: false))))
                    continue;
                reachable.Add(key);
                if (!SolutionFieldExceptions.ContainsKey(key))
                    offenders.Add($"{key} ({RouteOf(controller, action)}) hands out {field} to a student token");
            }
        }

        // Self-protection against an empty green, re-measured on 2026-08-03 after `Translation` joined the name
        // list (42 actions in scope) and set just below it - a hand-guessed bound is either a red gate without a
        // defect or one that never bites. Re-measured rather than nudged: the earlier bound of 25 came from a
        // 30-action scope and would have stayed green through a third of the surface falling out of it. The
        // number is this high only because the scope includes inherited actions: declared-only it was 10 and
        // left the whole exercise CRUD outside.
        Assert.True(inScope.Count >= 38,
            $"Too few actions with a solution field found ({inScope.Count}) - the reflection does not bite.");

        // The exception list points at actions by `Controller.Action`. Rename one and the entry aims at
        // nothing: the endpoint would be ungated *and* unnoticed. So every entry has to hit an action that is
        // in scope *and* actually reachable by a student - an entry that has since been gated is dead weight
        // that reads like a permitted leak (pattern: PatchSemanticsTests holds every switch against its table).
        var stale = SolutionFieldExceptions.Keys.Where(k => !reachable.Contains(k)).ToList();
        Assert.True(stale.Count == 0,
            "Exceptions that point at no action returning a solution field ungated (renamed or resolved?):\n"
            + string.Join("\n", stale));

        Assert.True(offenders.Count == 0,
            "A solution field must not reach a Student token - the action needs [Authorize(Roles = …)] without Student:\n"
            + string.Join("\n", offenders));
    }

    /// <summary>
    /// Property names that mean "the solution" – deliberately short, and the shortness is measured, not
    /// guessed. <c>Expected</c> is <b>not</b> among them: it is the reveal *after* the child answered
    /// (<c>ItemOutcome</c>, <c>ReviewOutcome</c>, <c>ItemCheck</c>), which is the point of the feedback rather
    /// than a leak – with it in the list the exception list grows from 4 to 16.
    /// <para>
    /// <c>Translation</c> joined the list with B-81, and the cost was measured for that one name alone rather
    /// than taken from the four-name figure below: it raises the scope from 30 to 42 actions and costs exactly
    /// <b>one</b> further exception, because the only other hit was a real defect
    /// (<c>TagsController.GetVocabulary</c> handed <c>TaggedVocabularyDto.Translation</c> to a child token).
    /// </para>
    /// <para>
    /// <b>The known limit of a name-based rule.</b> <c>Back</c>, <c>Target</c> and <c>Reveal</c> stay out.
    /// Measured on 2026-08-03: together with <c>Translation</c> they raise the scope from 30 to 68 actions and
    /// cost <b>10 further exceptions</b> – and those enumerate the normal case, which is exactly the argument
    /// that discarded the namespace-based draft of this gate: <c>PracticeCard.Reveal</c> and
    /// <c>TestItem.Reveal</c> are what a card is *for*, <c>MissionStatus.Target</c> is a target count and not a
    /// translation, and <c>ItemProgressResponse.Back</c> is the child's progress on words it has already
    /// answered. This is a deliberate hole in the net, not a forgotten one.
    /// </para>
    /// </summary>
    private static readonly string[] SolutionPropertyNames = ["Answer", "Solution", "CorrectAnswer", "Translation"];

    /// <summary>
    /// Deliberate exceptions to (e), each with its reason – the list is the decision, not a bypass. The four
    /// remark entries are the same collision: on a remark, <c>Answer</c> is the reply text of a dev note, not
    /// the solution of a card. A name-based rule cannot tell two meanings of one word apart, so they are
    /// named here.
    /// <para>
    /// The collision alone would also excuse handing a real solution to a child, so the second half matters:
    /// the controller blanks the field for a student token at runtime (<c>MaySeeAnswers</c>). Both reasons are
    /// written out, because an exception justified only by the name would survive the field turning into a
    /// real secret.
    /// </para>
    /// <para>
    /// The fifth entry is a different kind: the field really is a translation, but it is the child's <i>own</i>
    /// learning state over words it has already answered – so it reveals nothing it has not seen.
    /// </para>
    /// </summary>
    private static readonly Dictionary<string, string> SolutionFieldExceptions = new()
    {
        ["RemarksController.Create"] = "RemarkDto.Answer is a dev note's reply, and MaySeeAnswers blanks it for a student.",
        ["RemarksController.GetOne"] = "RemarkDto.Answer is a dev note's reply, and MaySeeAnswers blanks it for a student.",
        ["RemarksController.List"] = "RemarkDto.Answer is a dev note's reply, and MaySeeAnswers blanks it for a student.",
        ["RemarksController.Update"] = "RemarkDto.Answer is a dev note's reply, and MaySeeAnswers blanks it for a student.",
        ["OfflinePackController.Pack"] =
            "B-6101: a device that plays offline must hold the answers (B-5210 decision 1); the pack is the child's own "
            + "(403 for anyone else), valid 72 h, and the sync grades every answer again.",
        ["ChildVocabularyProgressController.ByWord"] =
            "WordMasteryResponse.Translation is the child's own progress; the query reads ItemProgress filtered "
            + "by ChildId, so a row exists only for a word the child has already answered.",
    };

    // ─────────────────────────────────────────────────────── (f) the view as child writes only where it is contained

    /// <summary>
    /// B-1442: a "view as child" token may write only on actions marked <see cref="AdmitsImpersonationAttribute"/>, and
    /// only the practice and test paths are contained: their run is stamped <c>Impersonated</c> and loaded through the
    /// impersonation-aware query, and <c>ImpersonationTests</c> proves they leave no trace. Marking another action would
    /// open a booking path under the child's name without anything noticing, so the set is pinned here. Extending it
    /// means containing the new path first (the tower game and the daily box are still open, B-5204/B-5205), then naming it below.
    /// </summary>
    [Fact]
    public void Nur_Die_Eingehegten_Spielwege_Lassen_Die_Ansicht_Als_Kind_Schreiben()
    {
        var pinned = new[]
        {
            "PositionPracticeController.Start", "PositionPracticeController.Shown", "PositionPracticeController.Heartbeat",
            "PositionPracticeController.Easier", "PositionPracticeController.Step", "PositionPracticeController.Hint", "PositionPracticeController.Review", "PositionPracticeController.End",
            "PositionTestsController.Start", "PositionTestsController.Answer", "PositionTestsController.Submit",
            // B-5203: the bonus runs stamp their run Impersonated and book nothing under a view token.
            "ExtraTrainingController.Start", "ExtraTrainingController.Submit",
            "MixedReviewController.Start", "MixedReviewController.Submit",
        };

        var admitted = new List<string>();
        var reads = new List<string>();
        foreach (var controller in Controllers())
            foreach (var action in Actions(controller).Where(a => a.IsDefined(typeof(AdmitsImpersonationAttribute), false)))
            {
                var name = $"{controller.Name}.{action.Name}";
                admitted.Add(name);
                // A read is allowed anyway; marking one only pretends the list says more than it does.
                if (action.GetCustomAttributes<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().All(m => m.HttpMethods.All(v => v is "GET" or "HEAD")))
                    reads.Add(name);
            }

        Assert.True(reads.Count == 0, "Only a write needs to be admitted for the view as child:\n" + string.Join("\n", reads));
        var extra = admitted.Except(pinned).Order().ToList();
        var missing = pinned.Except(admitted).Order().ToList();
        Assert.True(extra.Count == 0 && missing.Count == 0,
            "The actions a 'view as child' token may write on differ from the contained play paths (B-1442).\n" +
            $"Admitted but not contained: {string.Join(", ", extra)}\n" +
            $"Pinned but not admitted (renamed or removed?): {string.Join(", ", missing)}");
    }

    /// <summary>
    /// B-680, acceptance 10 (a declaration of intent, not a measurement of behaviour): the day planner takes no grade-level
    /// service before B-682 is built and confirmed - the plan is computed from test date, material and mastery only. Red if a
    /// constructor parameter of the planner names a grade level (the rules are a static function and take none).
    /// </summary>
    [Fact]
    public void Der_Tagesplaner_haengt_nicht_von_einer_Notenstufe_ab()
    {
        var offenders = new[] { typeof(DailyPlanner) }
            .SelectMany(t => t.GetConstructors())
            .SelectMany(c => c.GetParameters())
            .Where(p => Regex.IsMatch(p.ParameterType.Name, "Grade|Notenstufe|Level", RegexOptions.IgnoreCase))
            .Select(p => $"{p.Member.DeclaringType!.Name}({p.ParameterType.Name} {p.Name})")
            .ToList();

        Assert.True(offenders.Count == 0, "The planner must not depend on a grade level yet (B-680, B-682): " + string.Join(", ", offenders));
    }

    /// <summary>
    /// Does an attribute set restrict access to roles that exclude <see cref="Roles.Student"/>? A bare
    /// <c>[Authorize]</c> does not: it only asks for *any* logged-in user, and a child is one.
    /// </summary>
    private static bool HidesFromStudent(IEnumerable<AuthorizeAttribute> attributes) =>
        attributes.Any(a => a.Roles is { Length: > 0 } roles
            && !roles.Split(',').Select(r => r.Trim()).Contains(Roles.Student, StringComparer.Ordinal));

    /// <summary>
    /// Walks the contract types of a payload (properties, collections, nesting) and returns the first
    /// solution-named field as <c>Type.Property</c>, or <c>null</c>. Depth-bounded and cycle-safe, so a
    /// self-referencing DTO cannot hang the guard.
    /// </summary>
    private static string? SolutionFieldIn(Type type, HashSet<Type> seen, int depth)
    {
        if (depth > 6)
            return null;
        foreach (var leaf in LeafTypes(type))
        {
            // Only our own contract types - walking into string/DateTime internals finds nothing and costs time.
            if (leaf.Namespace?.StartsWith("Pugling.Contracts", StringComparison.Ordinal) != true)
                continue;
            if (!seen.Add(leaf))
                continue;
            foreach (var property in leaf.GetProperties())
            {
                if (SolutionPropertyNames.Contains(property.Name, StringComparer.Ordinal))
                    return $"{leaf.Name}.{property.Name}";
                if (SolutionFieldIn(property.PropertyType, seen, depth + 1) is { } nested)
                    return nested;
            }
        }
        return null;
    }

    // ─────────────────────────────────────────────────────── Helpers

    /// <summary>The service filter types of an attribute set.</summary>
    private static IEnumerable<Type> ServiceFilterTypes(IEnumerable<ServiceFilterAttribute> attributes) =>
        attributes.Select(a => a.ServiceType);

    private static string RouteOf(Type controller, MethodInfo action) => ApiSurface.RouteOf(controller, action);

    /// <summary>The payload behind <c>Task&lt;ActionResult&lt;T&gt;&gt;</c> and friends; <c>null</c> if untyped.</summary>
    private static Type? PayloadType(Type returnType)
    {
        var t = returnType;
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Task<>))
            t = t.GetGenericArguments()[0];
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ActionResult<>))
            return t.GetGenericArguments()[0];
        return null;
    }

    /// <summary>Unwraps collection/nullable wrappers down to the actually transmitted types.</summary>
    private static IEnumerable<Type> LeafTypes(Type type)
    {
        if (type.IsGenericType)
        {
            foreach (var arg in type.GetGenericArguments())
                foreach (var leaf in LeafTypes(arg))
                    yield return leaf;
            yield break;
        }
        if (type.IsArray && type.GetElementType() is { } element)
        {
            foreach (var leaf in LeafTypes(element))
                yield return leaf;
            yield break;
        }
        yield return type;
    }

    // ─────────────────────────────────────────── (x) free-text search folds case (B-135)

    /// <summary>
    /// Every free-text search goes through <see cref="Pugling.Api.Services.Shared.SearchPattern"/>, never
    /// through <c>string.Contains</c>.
    /// <para>
    /// <b>Why this needs a gate at all.</b> The rule is invisible: <c>x.Title.Contains(search)</c> is the
    /// obvious thing to write, it compiles, it returns rows - and on SQLite it silently searches
    /// byte-exact, because EF maps it to <c>instr()</c>, which ignores the column collation. Nothing in
    /// the type system, the analyzers or a passing test says so. B-128 fixed two call sites, B-135 the
    /// remaining seven; without this test the eighth arrives unnoticed.
    /// </para>
    /// <para>
    /// <b>What it does not catch, so nobody mistakes it for complete.</b> It is a text scan, not a
    /// compiler, and it is bounded twice. By <em>identifier</em>: it keys on the names this repo gives a
    /// search term - anything containing <c>search</c> or <c>term</c> (so <c>searchTerm</c> too), plus
    /// <c>word</c> and <c>translation</c>. A parameter called <c>needle</c> slips past, and so does a term
    /// reached through a property. And by <em>directory</em>: only <c>Controllers/</c> and
    /// <c>Services/</c> are scanned - a query written in <c>Data/</c> is not covered (there is none today;
    /// measured while writing this). That is the accepted price of a crude parser (the lesson from B-40) -
    /// it covers the shape that gets written here, and its exception list carries a reason per entry so it
    /// never grows by reflex.
    /// </para>
    /// </summary>
    [Fact]
    public void Freitextsuchen_Falten_Die_Schreibweise()
    {
        var apiDir = Path.Combine(RepoRoot(), "backend", "Pugling.Api");
        var files = Directory.GetFiles(Path.Combine(apiDir, "Controllers"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(apiDir, "Services"), "*.cs", SearchOption.AllDirectories))
            .ToArray();

        // `\w*` around the stems on purpose: `searchTerm` is the likeliest name of all, and an anchored
        // \b after `search` would let exactly it through - the one variant this rule cannot afford to miss.
        var forbidden = new Regex(@"\.Contains\s*\(\s*\w*(?i:search|term|word|translation)\w*",
            RegexOptions.Compiled);

        // The one legitimate `Contains` on a search term: it compares IN MEMORY (no SQL translation), and
        // it already folds case itself - `SearchPattern` would be wrong there, not missing. Matched on the
        // full signature rather than the bare method name, so the exemption covers that one line and not
        // every future line of the file that happens to mention `Matches`.
        var allowed = new[]
        {
            "ChildLearnProgressService.cs:private static bool Matches(",
        };

        var offenders = new List<string>();
        var blessedHits = 0;
        foreach (var file in files)
        {
            var lineNo = 0;
            foreach (var raw in File.ReadLines(file))
            {
                lineNo++;
                var line = raw.TrimStart();
                if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith('*'))
                    continue; // comments quote the rule, they do not violate it.
                // Must come first: the blessed call is itself spelled `SearchPattern.Contains(search)`.
                if (line.Contains("SearchPattern.Contains(", StringComparison.Ordinal))
                {
                    blessedHits++;
                    continue;
                }
                if (!forbidden.IsMatch(line))
                    continue;
                if (allowed.Any(a => file.EndsWith(a.Split(':')[0], StringComparison.Ordinal)
                                     && line.Contains(a.Split(':')[1], StringComparison.Ordinal)))
                    continue;
                offenders.Add($"{Path.GetFileName(file)}:{lineNo}: {line}");
            }
        }

        // Self-protection: without it a wrong path would make this test green by finding nothing at all.
        Assert.True(files.Length >= 40, $"Too few source files found ({files.Length}) - wrong path?");
        Assert.True(blessedHits >= 8, $"Too few SearchPattern.Contains calls found ({blessedHits}) - the scan does not bite.");
        Assert.True(offenders.Count == 0,
            "A free-text search has to go through SearchPattern + EF.Functions.Like: EF maps string.Contains "
            + "to SQLite's byte-exact instr(), which ignores the column collation (B-128/B-135).\n"
            + string.Join("\n", offenders));
    }

    // ─────────────────────────────────────────── (z) one learning day (B-730)

    /// <summary>
    /// "Today" and "the day of a stored instant" are formed only in <c>LearningDay</c> (B-730). A day taken from the UTC
    /// date - or from the server's own zone - ends at 1 or 2 a.m. for the family, and two day numbers that disagree around
    /// midnight are exactly the defect this story removed from 36 places.
    /// <para>
    /// <b>Scope.</b> The whole API project (B-843). The seed (demo data on a fresh database) and the generated migrations
    /// are outside it on purpose. The shop's refill calendar does its own arithmetic on a wall clock that
    /// <c>LearningDay</c>'s zone produced - its <c>FromDateTime</c> and <c>.Date</c> are the blessed exceptions.
    /// </para>
    /// <para>
    /// <b>Only partly covered:</b> <c>.DayOfWeek</c>. A pattern cannot see the type, and the calls today read a
    /// <c>DateOnly</c>, a wall clock or an entity column; only <c>.DayOfWeek</c> straight on a UTC clock is rejected.
    /// </para>
    /// <para>
    /// <b>False alarms by design:</b> a date format on a <c>DateOnly</c> that already came from <c>LearningDay</c> and sits
    /// in a variable, and a property named <c>Date</c>. Both are rare; name the line below rather than loosening the pattern.
    /// </para>
    /// </summary>
    [Fact]
    public void Tage_Entstehen_Nur_Im_Lerntag()
    {
        var apiDir = Path.Combine(RepoRoot(), "backend", "Pugling.Api");
        var sep = Path.DirectorySeparatorChar;
        // Filtered on the path inside the project, so a checkout under a folder named "bin" does not empty the scan.
        var files = Directory.GetFiles(apiDir, "*.cs", SearchOption.AllDirectories)
            .Where(f => (sep + Path.GetRelativePath(apiDir, f)) is var rel
                        && !rel.Contains($"{sep}bin{sep}", StringComparison.Ordinal)
                        && !rel.Contains($"{sep}obj{sep}", StringComparison.Ordinal)
                        && !rel.Contains($"{sep}Migrations{sep}", StringComparison.Ordinal)
                        && !rel.EndsWith($"{sep}Data{sep}Seed.cs", StringComparison.Ordinal)
                        && !rel.EndsWith($"{sep}LearningDay.cs", StringComparison.Ordinal))
            .ToArray();

        var forbidden = DayFromClock;
        // (file, fragment of the line): a tuple, because fragments may hold a colon themselves ("HH:mm").
        var allowed = new (string File, string Fragment)[]
        {
            ("ShopRefillSchedule.cs", "private static int DayNumber(DateTime wallClock)"),
            ("ShopRefillSchedule.cs", "var today = Utc(now.Date);"),
            // The time-slot multiplier reads the hour of a wall clock its callers take from LearningDay.LocalNow.
            ("ScoringService.cs", "MultiplierAt(TimeOnly.FromDateTime(nowLocal)"),
            // The remark export labels its stamps as UTC on purpose: it is a log, not a learning day.
            ("RemarkExportService.cs", "ToString(\"yyyy-MM-dd HH:mm 'UTC'\""),
        };

        var offenders = new List<string>();
        foreach (var file in files)
        {
            var lineNo = 0;
            foreach (var raw in File.ReadLines(file))
            {
                lineNo++;
                var line = raw.TrimStart();
                if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith('*'))
                    continue; // comments quote the rule, they do not break it.
                if (!forbidden.IsMatch(line))
                    continue;
                if (allowed.Any(a => file.EndsWith(sep + a.File, StringComparison.Ordinal)
                                     && line.Contains(a.Fragment, StringComparison.Ordinal)))
                    continue;
                offenders.Add($"{Path.GetFileName(file)}:{lineNo}: {line}");
            }
        }

        // Self-protection: a wrong path would make this green by finding nothing, and a scope shrunk back to two folders
        // would miss the exercise engines.
        Assert.True(files.Length >= 40, $"Too few source files found ({files.Length}) - wrong path?");
        Assert.Contains(files, f => f.Contains($"{sep}Exercises{sep}", StringComparison.Ordinal));
        Assert.True(offenders.Count == 0,
            "A calendar day is formed outside LearningDay - use learningDay.Today / DayOf(instant) / StartUtc(day), so every "
            + "day number follows the family's zone and ends at local midnight (B-730).\n"
            + string.Join("\n", offenders));
    }

    // Every spelling of "a calendar day from a clock": the forms found before B-730, the server-zone readers, and the forms
    // B-843 added - any `.Date`, a DateOnly rebuilt from Year/Month/Day, a day number, `ToDateTime(default)`, and a date
    // format on an instant (in an interpolation hole or ToString) unless the hole itself reads LearningDay.
    private static readonly Regex DayFromClock = new(
        @"DateOnly\.FromDateTime\s*\(|TimeOnly\.FromDateTime\s*\(|GetLocalNow\s*\(|DateTime\.(Today|Now)\b"
        + @"|\.Date\b|\.ToDateTime\s*\(\s*(TimeOnly|default)"
        + @"|new\s+DateOnly\s*\(\s*[\w.]+\.Year\s*,\s*[\w.]+\.Month\s*,\s*[\w.]+\.Day\s*\)|DateOnly\.FromDayNumber\s*\("
        + @"|\{(?![^{}]*(DayOf\(|Today))[^{}]*:[^{}]*\b(dd|yyyy)\b[^{}]*\}|\.ToString\(\s*""[^""]*\b(dd|yyyy)\b"
        + @"|(UtcNow|UtcDateTime|GetUtcNow\(\))\.DayOfWeek\b",
        RegexOptions.Compiled);

    /// <summary>
    /// The guard's own pattern bites every form it promises (B-843 AK 1); the last three lines are the legal neighbours
    /// it must let through. Red when an alternative goes missing from <see cref="DayFromClock"/>.
    /// </summary>
    [Theory]
    [InlineData("var d = DateOnly.FromDateTime(now);", true)]
    [InlineData("var t = time.GetUtcNow().UtcDateTime.Date;", true)]
    [InlineData("var t = stamp.Date;", true)]
    [InlineData("var d = new DateOnly(now.Year, now.Month, now.Day);", true)]
    [InlineData("var d = DateOnly.FromDayNumber(n);", true)]
    [InlineData("var t = day.ToDateTime(default);", true)]
    [InlineData("Title = $\"Wiederholung ({name}, {now:dd.MM.yyyy})\",", true)]
    [InlineData("var s = now.ToString(\"yyyy-MM-dd\");", true)]
    [InlineData("var x = DateTime.Now;", true)]
    [InlineData("var x = DateTime.Today;", true)]
    [InlineData("var h = TimeOnly.FromDateTime(now);", true)]
    [InlineData("var l = time.GetLocalNow();", true)]
    [InlineData("var t = day.ToDateTime(TimeOnly.MinValue);", true)]
    [InlineData("var w = time.GetUtcNow().UtcDateTime.DayOfWeek;", true)]
    [InlineData("var w = day.DayOfWeek;", false)]
    [InlineData("Title = $\"Wiederholung ({name}, {learningDay.DayOf(now):dd.MM.yyyy})\",", false)]
    [InlineData("var first = new DateOnly(day.Year, day.Month, 1);", false)]
    [InlineData("var d = learningDay.Today;", false)]
    public void Lerntag_Tor_Faengt_Jede_Form(string line, bool hit) =>
        Assert.Equal(hit, DayFromClock.IsMatch(line));

    // ─────────────────────────────────────────── (y) contract XML docs reach the document (B-142 retro)

    /// <summary>
    /// Every <c>&lt;para&gt;</c> in <c>Pugling.Contracts</c> sits inside its <c>&lt;summary&gt;</c>, and no
    /// declaration carries two <c>&lt;summary&gt;</c> blocks.
    /// <para>
    /// <b>Why this needs a gate.</b> Both mistakes are invisible: the code compiles, the suite stays green,
    /// and the text silently never reaches <c>docs/openapi/v1.json</c> - which in this project <em>is</em>
    /// the product. Measured rather than assumed: two such blocks lived in the repo through commit
    /// <c>1448922</c> with <c>GenerateDocumentationFile</c> and <c>TreatWarningsAsErrors</c> both on, and
    /// the build was clean. The compiler will not do this for us.
    /// </para>
    /// <para>
    /// <b>Why a gate rather than care.</b> The rule is not a judgement call, it is just hard to see - and
    /// it came back within the hour: the same mistake was made again while fixing the two originals.
    /// </para>
    /// <para>
    /// <b>Limits.</b> A line scan over contiguous <c>///</c> blocks, not an XML parser. A
    /// <c>&lt;para&gt;</c> counts as placed when it sits in any element that reaches the document -
    /// <c>&lt;summary&gt;</c>, <c>&lt;param&gt;</c> or <c>&lt;remarks&gt;</c>. That list was measured, not
    /// guessed, and the first version of this test got it wrong: it knew only <c>&lt;summary&gt;</c> and
    /// reported a perfectly good <c>&lt;para&gt;</c> inside a <c>&lt;param&gt;</c>. A container beyond
    /// those three has to be taught here, or this test lies in the expensive direction - it goes red on
    /// correct code.
    /// </para>
    /// </summary>
    [Fact]
    public void Vertrags_Dokumentation_Erreicht_Das_Dokument()
    {
        var files = Directory.GetFiles(Path.Combine(RepoRoot(), "backend", "Pugling.Contracts"), "*.cs",
            SearchOption.AllDirectories);

        var offenders = new List<string>();
        var summaries = 0;

        foreach (var file in files)
        {
            var lines = File.ReadAllLines(file);
            var blockStart = 0;
            var open = 0;          // depth of container elements that reach the document
            var count = 0;         // <summary> blocks seen in the current /// run
            for (var i = 0; i <= lines.Length; i++)
            {
                var doc = i < lines.Length && lines[i].TrimStart().StartsWith("///", StringComparison.Ordinal);
                if (!doc)
                {
                    open = 0; count = 0; // the run ended - the next declaration starts fresh
                    continue;
                }
                if (count == 0 && open == 0) blockStart = i + 1;

                foreach (Match m in Regex.Matches(lines[i], @"</?(summary|param|remarks|para)\b[^>]*>"))
                {
                    var tag = m.Groups[1].Value;
                    var closing = m.Value.StartsWith("</", StringComparison.Ordinal);
                    if (tag == "para")
                    {
                        if (!closing && open == 0)
                            offenders.Add($"{Path.GetFileName(file)}:{i + 1}: <para> outside <summary>/<param>/<remarks> - the text never reaches the document.");
                        continue;
                    }
                    if (closing) { open = Math.Max(0, open - 1); continue; }
                    open++;
                    if (tag != "summary") continue;
                    summaries++;
                    if (++count > 1)
                        offenders.Add($"{Path.GetFileName(file)}:{i + 1}: second <summary> in the same doc block (from line {blockStart}) - the compiler keeps only the first.");
                }
            }
        }

        // Self-protection: a wrong path would otherwise make this test green by finding nothing at all.
        Assert.True(files.Length >= 20, $"Too few contract files found ({files.Length}) - wrong path?");
        Assert.True(summaries >= 300, $"Too few <summary> blocks found ({summaries}) - the scan does not bite.");
        Assert.True(offenders.Count == 0,
            "XML doc that does not reach docs/openapi/v1.json - the compiler does not report this:\n"
            + string.Join("\n", offenders));
    }

    /// <summary>
    /// B-259: the OpenAPI source generator drops a text node that is only whitespace, so two inline elements with
    /// nothing but spaces (or a line break) between them arrive glued - <c>&lt;b&gt;PATCH semantics:&lt;/b&gt;
    /// &lt;c&gt;null&lt;/c&gt;</c> became <c>**PATCH semantics:**`null`</c>, and a <c>&lt;/list&gt;</c> ran into the
    /// next sentence. The normalizer cannot repair it: the space is gone before it runs. So the form is refused in
    /// the source, for every file whose doc reaches <c>docs/openapi/v1.json</c> (contracts and controllers).
    /// <para>
    /// <b>Limits.</b> A line scan over contiguous <c>///</c> runs; the right-hand element is one of the inline tags.
    /// <c>&lt;/para&gt;</c> or <c>&lt;/item&gt;</c> before the next block element is fine - the break survives. Not
    /// covered: <c>&lt;/see&gt;</c>/<c>&lt;/a&gt;</c> on the left and <c>&lt;a&gt;</c> on the right (none in the sources today).
    /// </para>
    /// </summary>
    [Fact]
    public void Doku_Stellt_Zwei_Elemente_Nie_Nur_Durch_Leerraum_Getrennt()
    {
        var root = Path.Combine(RepoRoot(), "backend");
        var files = Directory.GetFiles(Path.Combine(root, "Pugling.Contracts"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "Pugling.Api", "Controllers"), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToArray();

        var offenders = files
            .SelectMany(f => GluedElements(File.ReadAllLines(f)).Select(line => $"{Path.GetRelativePath(root, f)}:{line}"))
            .ToList();

        Assert.True(files.Length >= 40, $"Too few files found ({files.Length}) - wrong path?");
        Assert.True(offenders.Count == 0,
            "Two doc elements separated only by whitespace - the OpenAPI generator drops the space and glues them "
            + "(\"**PATCH semantics:**`null`\"). Put a word between them or drop one of the two tags:\n"
            + string.Join("\n", offenders));
    }

    // Self-test of the scan: each case names the form that turns it red.
    [Theory]
    [InlineData("/// <b>PATCH semantics:</b> <c>null</c> means", 1)]   // red if closing inline tags are not seen
    [InlineData("/// a (<paramref name=\"X\"/> <c>null</c>) b", 1)]    // red if self-closing references are not seen
    [InlineData("/// </list>\n/// <b>Children</b> are counted", 1)]   // red if the scan stops at the line break
    [InlineData("/// <b>a</b>, <c>b</c>", 0)]                           // red if any text in between counts as glue
    [InlineData("/// </para>\n/// <para>", 0)]                          // red if block elements count as inline
    [InlineData("/// </item>\n/// <b>x</b>", 0)]                        // red if a closing block element counts on the left
    public void Leerraum_Zwischen_Elementen_Wird_Erkannt(string source, int expected)
        => Assert.Equal(expected, GluedElements(source.Split('\n')).Count());

    // B-366: the message names file AND line. Red if the line drops the offset inside the run (the match sits on the
    // run's third line) or is off by one: then the reported line points at the wrong comment.
    [Fact]
    public void Leerraum_Zwischen_Elementen_Nennt_Die_Zeile()
        => Assert.Equal([4], GluedElements(["namespace X;", "/// <summary>", "/// a list", "/// </list>", "/// <b>C</b> b", "/// </summary>"]));

    /// <summary>
    /// B-361: inside a <c>&lt;item&gt;</c> of a <c>&lt;list&gt;</c> the OpenAPI source generator drops inline elements and keeps
    /// only their text - <c>&lt;c&gt;409 exercise_in_use&lt;/c&gt;</c> arrived as plain "409 exercise_in_use", a bold phrase as
    /// plain words. The normalizer cannot restore markup that never reached it, so the form is refused in the source, for the
    /// same files as the glue gate above.
    /// <para>
    /// <b>Limits.</b> A line scan over contiguous <c>///</c> runs. It also reports a controller's class summary, which does not
    /// reach the document today - cheaper to keep one rule for every file than to guess which block the generator reads.
    /// </para>
    /// </summary>
    [Fact]
    public void Listenpunkte_Tragen_Keine_Inline_Elemente()
    {
        var root = Path.Combine(RepoRoot(), "backend");
        var files = Directory.GetFiles(Path.Combine(root, "Pugling.Contracts"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "Pugling.Api", "Controllers"), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToArray();

        var offenders = files
            .SelectMany(f => InlineInListItems(File.ReadAllLines(f)).Select(line => $"{Path.GetRelativePath(root, f)}:{line}"))
            .ToList();

        Assert.True(files.Length >= 40, $"Too few files found ({files.Length}) - wrong path?");
        Assert.True(offenders.Count == 0,
            "An inline element inside a list <item> - the OpenAPI generator keeps only its text (\"409 exercise_in_use\" "
            + "without code formatting). Write the sentence as prose or drop the tag:\n"
            + string.Join("\n", offenders));
    }

    // Self-test of the scan: each case names the change that turns it red.
    [Theory]
    [InlineData("/// <item>fails with <c>409</c></item>", 1)]                    // red if <c> is not an inline tag
    [InlineData("/// <item>a <see cref=\"X\"/> b</item>", 1)]                     // red if self-closing references are not seen
    [InlineData("/// <item>first line\n/// with <b>bold</b></item>", 1)]          // red if the item ends at the line break
    [InlineData("/// </list>\n/// <b>Children</b> are counted", 0)]               // red if the scan starts inside an item
    [InlineData("/// <item>a <c>x</c></item>\n/// <b>after</b>", 1)]              // red if a report skips the rest of its line
    [InlineData("/// <item>plain text</item> <c>after</c>", 0)]                  // red if a closed item still counts
    [InlineData("/// <item>never closed\nclass A {}\n/// <c>b</c>", 0)]       // red if an open item leaks into the next run
    public void Inline_Element_Im_Listenpunkt_Wird_Erkannt(string source, int expected)
        => Assert.Equal(expected, InlineInListItems(source.Split('\n')).Count());

    // The message names the line: red if the line is the run's start or off by one.
    [Fact]
    public void Inline_Element_Im_Listenpunkt_Nennt_Die_Zeile()
        => Assert.Equal([5], InlineInListItems(["namespace X;", "/// <summary>", "/// <list type=\"bullet\">", "/// <item>a",
            "/// b <c>c</c></item>", "/// </list>", "/// </summary>"]));

    /// <summary>Line numbers (1-based) where an inline element sits inside an open <c>&lt;item&gt;</c>.</summary>
    private static IEnumerable<int> InlineInListItems(string[] lines)
    {
        var inItem = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimStart();
            var reported = false;
            if (!line.StartsWith("///", StringComparison.Ordinal))
            {
                inItem = false; // a run ended - an unclosed item must not reach the next declaration
                continue;
            }
            foreach (Match m in Regex.Matches(line, @"<(/?)(item|b|c|i|em|strong|see|paramref|typeparamref|a)\b[^>]*>"))
            {
                if (m.Groups[2].Value == "item")
                {
                    inItem = m.Groups[1].Value.Length == 0;
                    continue;
                }
                if (!inItem || m.Groups[1].Value.Length > 0 || reported) continue;
                reported = true; // one report per line, but keep reading: a later </item> on it must still close the item
                yield return i + 1;
            }
        }
    }

    /// <summary>Line numbers (1-based) where an inline element follows another with only whitespace between.</summary>
    private static IEnumerable<int> GluedElements(string[] lines)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            if (!lines[i].TrimStart().StartsWith("///", StringComparison.Ordinal)) continue;
            var start = i;
            var run = new List<string>();
            while (i < lines.Length && lines[i].TrimStart().StartsWith("///", StringComparison.Ordinal))
                run.Add(lines[i++].TrimStart()[3..]);
            var text = string.Join("\n", run);
            foreach (Match m in Regex.Matches(text,
                         @"(</(?:b|c|i|em|strong|list)>|<(?:see|paramref|typeparamref)\b[^>]*/>)\s+<(?:b|c|i|em|strong|see|paramref|typeparamref)\b"))
                yield return start + 1 + text[..m.Index].Count(ch => ch == '\n');
        }
    }

    // ─────────────────────────────────────────────────────── (B-681) three tiers, no teacher link

    /// <summary>
    /// B-681, AC 2 (statement of intent): the roles are the three tiers plus their adult combination and the break-glass
    /// claim - no fourth tier such as <c>Teacher</c> - and the model has no teacher-to-child link. The father rewards, the
    /// server-side planner plans; a teacher role or link would open plans (and with <c>SupervisorLink</c> also the shop and
    /// wallet) to an identity decision 1 rules out. Red if a role constant or an entity named <c>TeacherLink</c> appears;
    /// the fix is a decision with the father, not a line in this list.
    /// </summary>
    [Fact]
    public void Rollen_Sind_Die_Drei_Ebenen_Ohne_Lehrer_Zuordnung()
    {
        // Every public static string, constant or not: a static readonly role would be a fourth tier just the same.
        var roles = typeof(Roles).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(string))
            .Select(f => f.Name).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(["Admin", "AnyAdult", "Creator", "Student", "Supervisor"], roles);
        Assert.Equal(Roles.Creator + "," + Roles.Supervisor, Roles.AnyAdult);
        // The token gets its tier claims from the profile roles (TokenService), so a new tier would most likely start here.
        Assert.Equal(["Creator", "Supervisor", "Student"], Enum.GetNames<ProfileRole>());

        // Model and contract: a teacher link as an entity or as a DTO.
        var types = typeof(Program).Assembly.GetTypes().Concat(typeof(ProfileRole).Assembly.GetTypes()).ToArray();
        // Self-protection: the scan must see the model and the contract, or an empty assembly would pass.
        Assert.Contains(types, t => t.Name == "SupervisorLink");
        Assert.Contains(types, t => t.Name == "SupervisorLinkResponse");
        Assert.DoesNotContain(types, t => t.Name.Contains("TeacherLink", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// B-1581: every in-process host a test class takes as its fixture derives from <see cref="PuglingWebAppFactoryBase"/>.
    /// A bare <c>WebApplicationFactory&lt;Program&gt;</c> falls back to <c>appsettings.json</c> and migrates and writes a
    /// <c>pugling.db</c> that outlives the run - no test turns red, a database breaks (B-1563 shipped one).
    /// </summary>
    [Fact]
    public void Test_Hosts_Nehmen_Die_Wegwerf_Datenbank()
    {
        var fixtureInterfaces = new[] { typeof(IClassFixture<>), typeof(ICollectionFixture<>) };
        var hosts = typeof(ConventionGuardTests).Assembly.GetTypes()
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && fixtureInterfaces.Contains(i.GetGenericTypeDefinition()))
                .Select(i => (Owner: t, Fixture: i.GetGenericArguments()[0])))
            .Where(x => typeof(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>).IsAssignableFrom(x.Fixture))
            .ToList();
        // Self-protection: the scan must see the ordinary host, or an empty scan would pass.
        Assert.Contains(hosts, x => x.Fixture == typeof(PuglingWebAppFactory));

        var bare = hosts.Where(x => !typeof(PuglingWebAppFactoryBase).IsAssignableFrom(x.Fixture))
            .Select(x => $"{x.Owner.Name} takes {x.Fixture.Name} as its fixture - use PuglingWebAppFactory (or a class "
                + "derived from PuglingWebAppFactoryBase), else the run writes to the pugling.db of appsettings.json.")
            .ToList();
        Assert.True(bare.Count == 0, string.Join(Environment.NewLine, bare));
    }

    /// <summary>Repo root: upward from <see cref="AppContext.BaseDirectory"/> until <c>backend</c>+<c>docs</c> or <c>.git</c>.</summary>
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if ((Directory.Exists(Path.Combine(dir.FullName, "backend")) && Directory.Exists(Path.Combine(dir.FullName, "docs")))
                || Directory.Exists(Path.Combine(dir.FullName, ".git")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Repository root (backend + docs, or .git) not found.");
    }
}
