namespace Pugling.Client;

/// <summary>
/// Typed access to the Supervisor tier (<c>api/v1/supervisor/…</c>): children, study plans and their
/// positions, learn goals/objectives, family shop, missions, and class tests – plus the read views
/// that supervision decisions rely on. The account behind the client needs the <b>Supervisor</b> role.
/// </summary>
public sealed class SupervisorApi(HttpClient http)
{
    private const string Root = "api/v1/supervisor";

    /// <summary>The underlying HttpClient – an escape hatch for endpoints that don't (yet) have a wrapper.</summary>
    public HttpClient Http { get; } = http;

    // ---------------------------------------------------------------- Children

    /// <summary>All supervised children.</summary>
    public Task<IReadOnlyList<ChildResponse>> ListChildrenAsync(CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ChildResponse>>($"{Root}/children", ct);

    /// <summary>A child including account balance (coins/gems).</summary>
    public Task<ChildResponse> GetChildAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<ChildResponse>($"{Root}/children/{childId}", ct);

    /// <summary>Creates a child; the creating supervisor is linked automatically.</summary>
    public Task<ChildResponse> CreateChildAsync(CreateChildDto dto, CancellationToken ct = default) =>
        Http.PostAsync<ChildResponse>($"{Root}/children", dto, ct);

    /// <summary>Updates a child (profile, PIN, interests – input for tailoring the study plan).</summary>
    public Task<ChildResponse> UpdateChildAsync(int childId, UpdateChildDto dto, CancellationToken ct = default) =>
        Http.PatchAsync<ChildResponse>($"{Root}/children/{childId}", dto, ct);

    /// <summary>The child's pauses (B-731): days without duty - no penalty, the streak stands.</summary>
    public Task<IReadOnlyList<ChildPauseResponse>> ListPausesAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ChildPauseResponse>>($"{Root}/children/{childId}/pauses", ct);

    /// <summary>Enters a pause, also after the fact.</summary>
    public Task<ChildPauseResponse> AddPauseAsync(int childId, CreateChildPauseDto dto, CancellationToken ct = default) =>
        Http.PostAsync<ChildPauseResponse>($"{Root}/children/{childId}/pauses", dto, ct);

    /// <summary>
    /// A one-hour "view as child" token (B-1442): the child's surface with every rule of the child, read-only for the
    /// child's world - its practice and tests leave no trace.
    /// </summary>
    public Task<LoginResponse> ImpersonateChildAsync(int childId, CancellationToken ct = default) =>
        Http.PostAsync<LoginResponse>($"{Root}/children/{childId}/impersonation", new { }, ct);

    /// <summary>Removes a pause; its days owe their duty again.</summary>
    public Task DeletePauseAsync(int childId, int pauseId, CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Delete, $"{Root}/children/{childId}/pauses/{pauseId}", null, ct);

    /// <summary>
    /// The child's evaluated days per subject over the last 28 days, newest first (B-733); today's rows are live. Only the server's
    /// default window (the first 100 rows) - to read the whole range use <see cref="ListEvaluationsPageAsync"/>.
    /// </summary>
    public Task<IReadOnlyList<DailyEvaluationResponse>> ListEvaluationsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<DailyEvaluationResponse>>($"{Root}/children/{childId}/evaluations", ct);

    /// <summary>
    /// One window of the child's evaluated rows of the last 28 days (<paramref name="take"/> is clamped to 0..500 by the server);
    /// the page's total tells whether more rows follow.
    /// </summary>
    public Task<PuglingPage<DailyEvaluationResponse>> ListEvaluationsPageAsync(int childId, int skip = 0, int take = 100,
        CancellationToken ct = default) =>
        Http.GetPageAsync<DailyEvaluationResponse>($"{Root}/children/{childId}/evaluations"
            + PuglingHttp.Query(("skip", skip), ("take", take)), ct);

    /// <summary>The child's evaluated rows of one day per subject (B-733), each carrying the day's summary when one exists (B-739).</summary>
    public Task<IReadOnlyList<DailyEvaluationResponse>> ListEvaluationsOfDayAsync(int childId, DateOnly day, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<DailyEvaluationResponse>>($"{Root}/children/{childId}/evaluations"
            + PuglingHttp.Query(("from", day.ToString("yyyy-MM-dd")), ("to", day.ToString("yyyy-MM-dd"))), ct);

    /// <summary>
    /// Writes the summary of one closed day (B-739); a second write replaces it. <c>409 day_not_evaluated</c> for a day without
    /// stored figures (today, a gap day, outside the 28-day window).
    /// </summary>
    public Task<DailySummaryResponse> SetDailySummaryAsync(int childId, DateOnly day, SetDailySummaryDto dto, CancellationToken ct = default) =>
        Http.PutAsync<DailySummaryResponse>($"{Root}/children/{childId}/evaluations/{day:yyyy-MM-dd}/summary", dto, ct);

    /// <summary>The child's learning profile per subject over 7 and 28 closed days (B-733).</summary>
    public Task<EvaluationProfileResponse> GetEvaluationProfileAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<EvaluationProfileResponse>($"{Root}/children/{childId}/evaluations/profile", ct);

    /// <summary>The words the child got wrong in the last 28 days, with the kinds of error (B-733).</summary>
    public Task<IReadOnlyList<ProblemWordResponse>> ListProblemWordsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ProblemWordResponse>>($"{Root}/children/{childId}/evaluations/problem-words", ct);

    /// <summary>The child's daily plans of the last 14 days, newest first, with tasks and reasons (B-734).</summary>
    public Task<IReadOnlyList<DailyPlanResponse>> ListDailyPlansAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<DailyPlanResponse>>($"{Root}/children/{childId}/daily-plans", ct);

    /// <summary>The duty days of the last 14 days on which the planner was on but made no plan (B-734).</summary>
    public Task<IReadOnlyList<DateOnly>> ListMissingDailyPlansAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<DateOnly>>($"{Root}/children/{childId}/daily-plans/missing", ct);

    /// <summary>The draft of the child's next duty day, never stored; <c>null</c> when the planner is off or no duty day is near (B-6200).</summary>
    public Task<DailyPlanResponse?> GetNextDailyPlanAsync(int childId, CancellationToken ct = default) =>
        Http.GetOptionalAsync<DailyPlanResponse>($"{Root}/children/{childId}/daily-plans/next", ct);

    /// <summary>The homeworks whose confirmed unit has no position to play: the order of the exercise creator (B-6200).</summary>
    public Task<IReadOnlyList<HomeworkExerciseRequestResponse>> ListHomeworkExerciseRequestsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<HomeworkExerciseRequestResponse>>($"{Root}/children/{childId}/homework/exercise-requests", ct);

    /// <summary>Sets the cutoff day (B-737): resets the child's learning state and plans and switches its planner to enforced.</summary>
    public Task<PlannerCutoffResponse> SetPlannerCutoffAsync(int childId, PlannerCutoffDto dto, CancellationToken ct = default) =>
        Http.PostAsync<PlannerCutoffResponse>($"{Root}/children/{childId}/planner/cutoff", dto, ct);

    /// <summary>Strikes a task of today's plan the child has not started (B-1203).</summary>
    public Task StrikeDailyTaskAsync(int childId, int taskId, CancellationToken ct = default) =>
        Http.DeleteAsync($"{Root}/children/{childId}/daily-tasks/{taskId}", ct);

    /// <summary>The positions the supervisor may add to today's enforced plan, each with its dose (B-1204).</summary>
    public Task<DailyTaskCandidatesResponse> ListDailyTaskCandidatesAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<DailyTaskCandidatesResponse>($"{Root}/children/{childId}/daily-tasks/candidates", ct);

    /// <summary>Adds a position to today's enforced plan as the caller's own task, at the end of the list (B-1204).</summary>
    public Task<DailyTaskResponse> AddDailyTaskAsync(int childId, AddDailyTaskDto dto, CancellationToken ct = default) =>
        Http.PostAsync<DailyTaskResponse>($"{Root}/children/{childId}/daily-tasks", dto, ct);

    /// <summary>
    /// The child's <b>weighted</b> interests – referenced against the shared taxonomy and thus
    /// machine-evaluable, unlike the free-form <c>ChildResponse.Interests</c> (which remains the language
    /// of the AI creator). Negative weights are aversions.
    /// </summary>
    public Task<IReadOnlyList<ChildInterestResponse>> ListInterestsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ChildInterestResponse>>($"{Root}/children/{childId}/interests", ct);

    /// <summary>Replaces the interests entirely; unknown tags are created.</summary>
    public Task<IReadOnlyList<ChildInterestResponse>> SetInterestsAsync(int childId,
        SetChildInterestsDto dto, CancellationToken ct = default) =>
        Http.PutAsync<IReadOnlyList<ChildInterestResponse>>($"{Root}/children/{childId}/interests", dto, ct);

    /// <summary>Sets/updates the weight of a single tag (upsert).</summary>
    public Task<ChildInterestResponse> SetInterestWeightAsync(int childId, int tagId,
        SetChildInterestWeightDto dto, CancellationToken ct = default) =>
        Http.PutAsync<ChildInterestResponse>($"{Root}/children/{childId}/interests/{tagId}", dto, ct);

    /// <summary>Removes an interest (the tag remains in the catalog).</summary>
    public Task RemoveInterestAsync(int childId, int tagId, CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Delete, $"{Root}/children/{childId}/interests/{tagId}", null, ct);

    /// <summary>The supervisors of a child (multiple supervisors per child are supported).</summary>
    public Task<IReadOnlyList<SupervisorLinkResponse>> ListSupervisorsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<SupervisorLinkResponse>>($"{Root}/children/{childId}/supervisors", ct);

    /// <summary>Links another supervisor to the child.</summary>
    public Task<SupervisorLinkResponse> AddSupervisorAsync(int childId, AddSupervisorDto dto, CancellationToken ct = default) =>
        Http.PostAsync<SupervisorLinkResponse>($"{Root}/children/{childId}/supervisors", dto, ct);

    /// <summary>The child's learn level (B-1156): XP, level and progress inside it, read-only.</summary>
    public Task<LearnLevelResponse> GetLearnLevelAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<LearnLevelResponse>($"{Root}/children/{childId}/level", ct);

    /// <summary>Points account and ledger history of a child.</summary>
    public Task<ChildPointsResponse> GetPointsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<ChildPointsResponse>($"{Root}/children/{childId}/points", ct);

    /// <summary>
    /// Books coins or gems by hand – "gifting" outside the app and at the same time the
    /// pressure valve against penalty debt.
    /// </summary>
    public Task<PointsEntryResponse> GrantPointsAsync(int childId, PointsEntryDto dto, CancellationToken ct = default) =>
        Http.PostAsync<PointsEntryResponse>($"{Root}/children/{childId}/points", dto, ct);

    /// <summary>
    /// The textbooks of a child – together with grade level and school type the fixed learning
    /// material that a generated study plan or generated exercise must align with.
    /// </summary>
    public Task<IReadOnlyList<TextbookResponse>> ListTextbooksAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<TextbookResponse>>($"{Root}/children/{childId}/textbooks", ct);

    /// <summary>Creates a textbook.</summary>
    public Task<TextbookResponse> CreateTextbookAsync(int childId, CreateTextbookDto dto, CancellationToken ct = default) =>
        Http.PostAsync<TextbookResponse>($"{Root}/children/{childId}/textbooks", dto, ct);

    /// <summary>
    /// Updates a textbook (partial) – the way to add the cataloged series and the current unit to
    /// the child afterward. Only this lets profile matching find the creator who knows this book.
    /// </summary>
    public Task<TextbookResponse> UpdateTextbookAsync(int childId, int textbookId, UpdateTextbookDto dto,
        CancellationToken ct = default) =>
        Http.PatchAsync<TextbookResponse>($"{Root}/children/{childId}/textbooks/{textbookId}", dto, ct);

    /// <summary>Daily dashboard across all supervised children: who has completed their mandatory goal today?</summary>
    public Task<Dashboard> GetDailyOverviewAsync(DateOnly? date = null, CancellationToken ct = default) =>
        Http.GetAsync<Dashboard>($"{Root}/children/daily-overview" + PuglingHttp.Query(("date", date)), ct);

    /// <summary>Every supervised child at a glance: on track with the duty, homework, next class test.</summary>
    public Task<ChildrenGlance> GetChildrenAtAGlanceAsync(CancellationToken ct = default) =>
        Http.GetAsync<ChildrenGlance>($"{Root}/children/at-a-glance", ct);

    /// <summary>
    /// The own children over time (B-39): goals, points and duty per day, week or month in <paramref name="from"/>..
    /// <paramref name="to"/> (at most 92 days), paged over the children.
    /// </summary>
    public Task<ChildrenOverview> ChildrenOverviewAsync(DateOnly? from = null, DateOnly? to = null,
        OverviewGranularity granularity = OverviewGranularity.Day, int? childId = null, CancellationToken ct = default) =>
        Http.GetAsync<ChildrenOverview>($"{Root}/children/overview" + PuglingHttp.Query(("from", from), ("to", to),
            ("granularity", granularity), ("childId", childId)), ct);

    // ---------------------------------------------------------------- Study plans & positions

    /// <summary>Study plans, optionally filtered by a child.</summary>
    public Task<IReadOnlyList<PlanResponse>> ListPlansAsync(int? childId = null, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<PlanResponse>>($"{Root}/study-plans" + PuglingHttp.Query(("childId", childId)), ct);

    /// <summary>A study plan.</summary>
    public Task<PlanResponse> GetPlanAsync(int planId, CancellationToken ct = default) =>
        Http.GetAsync<PlanResponse>($"{Root}/study-plans/{planId}", ct);

    /// <summary>
    /// Creates a study plan (a pure container). Per child, exactly <b>one</b> active plan is playable
    /// within its runtime – the server enforces this.
    /// </summary>
    public Task<PlanResponse> CreatePlanAsync(CreatePlanDto dto, CancellationToken ct = default) =>
        Http.PostAsync<PlanResponse>($"{Root}/study-plans", dto, ct);

    /// <summary>Updates a study plan (e.g. toggling active).</summary>
    public Task<PlanResponse> UpdatePlanAsync(int planId, UpdatePlanDto dto, CancellationToken ct = default) =>
        Http.PatchAsync<PlanResponse>($"{Root}/study-plans/{planId}", dto, ct);

    /// <summary>Deletes a study plan the child has not played yet (409 <c>plan_has_data</c> otherwise, B-659).</summary>
    public Task DeletePlanAsync(int planId, CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Delete, $"{Root}/study-plans/{planId}", null, ct);

    /// <summary>The positions of a study plan.</summary>
    public Task<IReadOnlyList<PositionResponse>> ListPositionsAsync(int planId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<PositionResponse>>($"{Root}/study-plans/{planId}/positions", ct);

    /// <summary>
    /// Appends a catalog exercise as a position: own mandatory goal (rhythm + threshold), points, and
    /// an optional coin penalty. Non-executable exercises are rejected with <c>403 exercise_not_executable</c>.
    /// </summary>
    public Task<PositionResponse> AddPositionAsync(int planId, CreatePositionDto dto, CancellationToken ct = default) =>
        Http.PostAsync<PositionResponse>($"{Root}/study-plans/{planId}/positions", dto, ct);

    /// <summary>
    /// Turns the child's weak words into a daily review position of the plan (B-584); <c>409 review_already_in_plan</c>
    /// when a position of the plan already practises exactly these words.
    /// </summary>
    public Task<PositionResponse> AddReviewFromWordsAsync(int planId, CreateReviewFromWordsDto dto, CancellationToken ct = default) =>
        Http.PostAsync<PositionResponse>($"{Root}/study-plans/{planId}/positions/from-words", dto, ct);

    /// <summary>Updates a position (goal, points, Leitner settings).</summary>
    public Task<PositionResponse> UpdatePositionAsync(int planId, int positionId, UpdatePositionDto dto,
        CancellationToken ct = default) =>
        Http.PatchAsync<PositionResponse>($"{Root}/study-plans/{planId}/positions/{positionId}", dto, ct);

    /// <summary>Removes a position.</summary>
    public Task DeletePositionAsync(int planId, int positionId, CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Delete, $"{Root}/study-plans/{planId}/positions/{positionId}", null, ct);

    /// <summary>Grade levels of a child per vocabulary subject (B-742); the first read of a day evaluates it.</summary>
    public Task<IReadOnlyList<SubjectLevelResponse>> ListSubjectLevelsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<SubjectLevelResponse>>($"{Root}/children/{childId}/subject-levels", ct);

    // ---------------------------------------------------------------- Objectives (OKR)

    /// <summary>Objectives (a dated wrapper around several milestones) of a child.</summary>
    public Task<IReadOnlyList<ObjectiveResponse>> ListObjectivesAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ObjectiveResponse>>($"{Root}/children/{childId}/objectives", ct);

    /// <summary>Creates an objective – optionally along with its key results.</summary>
    public Task<ObjectiveResponse> CreateObjectiveAsync(int childId, CreateObjectiveRequest request,
        CancellationToken ct = default) =>
        Http.PostAsync<ObjectiveResponse>($"{Root}/children/{childId}/objectives", request, ct);

    /// <summary>Updates an objective.</summary>
    public Task<ObjectiveResponse> UpdateObjectiveAsync(int childId, int objectiveId, UpdateObjectiveRequest request,
        CancellationToken ct = default) =>
        Http.PatchAsync<ObjectiveResponse>($"{Root}/children/{childId}/objectives/{objectiveId}", request, ct);

    /// <summary>Appends a key result to an existing objective.</summary>
    public Task<KeyResultResponse> AddKeyResultAsync(int childId, int objectiveId, CreateKeyResultRequest request,
        CancellationToken ct = default) =>
        Http.PostAsync<KeyResultResponse>($"{Root}/children/{childId}/objectives/{objectiveId}/key-results", request, ct);

    // ---------------------------------------------------------------- Family shop

    /// <summary>The article catalog of the supervisor.</summary>
    public Task<IReadOnlyList<ShopArticleDto>> ListShopArticlesAsync(CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ShopArticleDto>>($"{Root}/shop/articles", ct);

    /// <summary>Creates a shop article (what can exist at all).</summary>
    public Task<ShopArticleDto> CreateShopArticleAsync(CreateShopArticleDto dto, CancellationToken ct = default) =>
        Http.PostAsync<ShopArticleDto>($"{Root}/shop/articles", dto, ct);

    /// <summary>The listings for an article.</summary>
    public Task<IReadOnlyList<ShopListingDto>> ListShopListingsAsync(int articleId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ShopListingDto>>($"{Root}/shop/articles/{articleId}/listings", ct);

    /// <summary>Creates a listing (price in coins/gems, stock, restock rule).</summary>
    public Task<ShopListingDto> CreateShopListingAsync(int articleId, CreateShopListingDto dto, CancellationToken ct = default) =>
        Http.PostAsync<ShopListingDto>($"{Root}/shop/articles/{articleId}/listings", dto, ct);

    /// <summary>Updates a listing.</summary>
    public Task<ShopListingDto> UpdateShopListingAsync(int articleId, int listingId, UpdateShopListingDto dto,
        CancellationToken ct = default) =>
        Http.PatchAsync<ShopListingDto>($"{Root}/shop/articles/{articleId}/listings/{listingId}", dto, ct);

    /// <summary>The inventory of a child (purchased, not-yet-redeemed articles).</summary>
    public Task<IReadOnlyList<InventoryItemDto>> ListInventoryAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<InventoryItemDto>>($"{Root}/children/{childId}/shop/inventory", ct);

    /// <summary>Sets one child's own stock of a listing (B-645).</summary>
    public Task<ShopListingDto> SetShopListingStockAsync(int articleId, int listingId, int childId, int currentStock,
        CancellationToken ct = default) =>
        Http.PutAsync<ShopListingDto>($"{Root}/shop/articles/{articleId}/listings/{listingId}/stock/{childId}",
            new SetShopListingStockRequest(currentStock), ct);

    /// <summary>Redeems units straight from the child's inventory (B-665); approved at once.</summary>
    public Task<ActivationRequestDto> RedeemFromInventoryAsync(int childId, int articleId, int quantity, CancellationToken ct = default) =>
        Http.PostAsync<ActivationRequestDto>($"{Root}/children/{childId}/shop/inventory/{articleId}/redeem",
            new RedeemInventoryRequest(quantity), ct);

    /// <summary>Open and completed activation requests of a child.</summary>
    public Task<IReadOnlyList<ActivationRequestDto>> ListActivationsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ActivationRequestDto>>($"{Root}/children/{childId}/shop/activations", ct);

    /// <summary>Activation requests of all of the supervisor's children (B-747), optionally only one status; the page carries the total.</summary>
    public Task<PuglingPage<ActivationRequestDto>> ListAllActivationsAsync(ActivationRequestStatus? status = null,
        int skip = 0, int take = 100, CancellationToken ct = default) =>
        Http.GetPageAsync<ActivationRequestDto>($"{Root}/shop/activations"
            + PuglingHttp.Query(("status", status?.ToString()), ("skip", skip), ("take", take)), ct);

    /// <summary>Approves an activation (issuing supervisor only).</summary>
    public Task<ActivationRequestDto> ApproveActivationAsync(int childId, int requestId, CancellationToken ct = default) =>
        Http.PostAsync<ActivationRequestDto>($"{Root}/children/{childId}/shop/activations/{requestId}/approve", null, ct);

    /// <summary>Rejects an activation.</summary>
    public Task<ActivationRequestDto> RejectActivationAsync(int childId, int requestId, CancellationToken ct = default) =>
        Http.PostAsync<ActivationRequestDto>($"{Root}/children/{childId}/shop/activations/{requestId}/reject", null, ct);

    // ---------------------------------------------------------------- Missions & awards

    /// <summary>Missions of a child.</summary>
    public Task<IReadOnlyList<MissionDto>> ListMissionsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<MissionDto>>($"{Root}/children/{childId}/missions", ct);

    /// <summary>Creates a mission.</summary>
    public Task<MissionDto> CreateMissionAsync(int childId, CreateMissionDto dto, CancellationToken ct = default) =>
        Http.PostAsync<MissionDto>($"{Root}/children/{childId}/missions", dto, ct);

    /// <summary>Awards of a child.</summary>
    public Task<IReadOnlyList<AchievementDto>> ListAchievementsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<AchievementDto>>($"{Root}/children/{childId}/achievements", ct);

    /// <summary>Creates an award.</summary>
    public Task<AchievementDto> CreateAchievementAsync(int childId, CreateAchievementDto dto, CancellationToken ct = default) =>
        Http.PostAsync<AchievementDto>($"{Root}/children/{childId}/achievements", dto, ct);

    // ---------------------------------------------------------------- Class tests

    /// <summary>Class tests, optionally filtered by a child.</summary>
    public Task<IReadOnlyList<KlassenarbeitResponse>> ListClassTestsAsync(int? childId = null, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<KlassenarbeitResponse>>($"{Root}/class-tests" + PuglingHttp.Query(("childId", childId)), ct);

    /// <summary>
    /// Schedules a class test. The response is the <b>detail</b> (test + assigned exercises) – the
    /// endpoint returns it this way so a caller doesn't need to reload after creating.
    /// </summary>
    public Task<KlassenarbeitDetail> CreateClassTestAsync(CreateClassTestDto dto, CancellationToken ct = default) =>
        Http.PostAsync<KlassenarbeitDetail>($"{Root}/class-tests", dto, ct);

    /// <summary>Class test with exercises and tags.</summary>
    public Task<KlassenarbeitDetail> GetClassTestAsync(int classTestId, CancellationToken ct = default) =>
        Http.GetAsync<KlassenarbeitDetail>($"{Root}/class-tests/{classTestId}", ct);

    /// <summary>The scanned pages of a corrected class test (B-3202).</summary>
    public Task<IReadOnlyList<KlassenarbeitScanResponse>> ListClassTestScansAsync(int classTestId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<KlassenarbeitScanResponse>>($"{Root}/class-tests/{classTestId}/scans", ct);

    /// <summary>Adds one to five photographed pages to a class test, at most ten per test (B-3202); the server re-encodes each one.</summary>
    public async Task<IReadOnlyList<KlassenarbeitScanResponse>> AddClassTestScansAsync(int classTestId,
        IReadOnlyList<(ReadOnlyMemory<byte> Content, string FileName)> pages, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        foreach (var (content, fileName) in pages)
        {
            var file = new ReadOnlyMemoryContent(content);
            file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, "pages", fileName);
        }
        return await Http.PostContentAsync<IReadOnlyList<KlassenarbeitScanResponse>>($"{Root}/class-tests/{classTestId}/scans", form, ct);
    }

    /// <summary>One scanned page as WebP bytes (B-3202) - for a supervisor of the child only.</summary>
    public Task<byte[]> GetClassTestScanAsync(int classTestId, int scanId, CancellationToken ct = default) =>
        Http.GetBytesAsync($"{Root}/class-tests/{classTestId}/scans/{scanId}", ct);

    /// <summary>Removes one scanned page with its file.</summary>
    public Task DeleteClassTestScanAsync(int classTestId, int scanId, CancellationToken ct = default) =>
        Http.DeleteAsync($"{Root}/class-tests/{classTestId}/scans/{scanId}", ct);

    /// <summary>The mistakes entered from a corrected class test, in entry order (B-3203).</summary>
    public Task<IReadOnlyList<KlassenarbeitFehlerResponse>> ListClassTestErrorsAsync(int classTestId, int? take = null, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<KlassenarbeitFehlerResponse>>($"{Root}/class-tests/{classTestId}/errors" + PuglingHttp.Query(("take", take)), ct);

    /// <summary>Enters one mistake of a corrected class test (B-3203).</summary>
    public Task<KlassenarbeitFehlerResponse> AddClassTestErrorAsync(int classTestId, CreateKlassenarbeitFehlerDto dto, CancellationToken ct = default) =>
        Http.PostAsync<KlassenarbeitFehlerResponse>($"{Root}/class-tests/{classTestId}/errors", dto, ct);

    /// <summary>Removes a mistake.</summary>
    public Task DeleteClassTestErrorAsync(int classTestId, int errorId, CancellationToken ct = default) =>
        Http.DeleteAsync($"{Root}/class-tests/{classTestId}/errors/{errorId}", ct);

    /// <summary>Updates a class test (among other things, entering the grade afterward – the ungameable reality anchor).</summary>
    public Task<KlassenarbeitResponse> UpdateClassTestAsync(int classTestId, UpdateClassTestDto dto,
        CancellationToken ct = default) =>
        Http.PatchAsync<KlassenarbeitResponse>($"{Root}/class-tests/{classTestId}", dto, ct);

    /// <summary>Assigns exercises to a class test (the execute gate applies as with positions).</summary>
    public Task<KlassenarbeitDetail> AssignClassTestExercisesAsync(int classTestId, AssignExercisesDto dto,
        CancellationToken ct = default) =>
        Http.PostAsync<KlassenarbeitDetail>($"{Root}/class-tests/{classTestId}/exercises", dto, ct);

    /// <summary>The feedback of the caller's children on cards (B-628), optionally for one child and one status.</summary>
    public Task<IReadOnlyList<FeedbackResponse>> ListFeedbackAsync(int? childId = null, FeedbackStatus? status = null,
        CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<FeedbackResponse>>(
            $"{Root}/feedback" + PuglingHttp.Query(("childId", childId), ("status", status?.ToString())), ct);

    /// <summary>Marks a feedback done for all supervisors of the child, or open again (B-628).</summary>
    public Task<FeedbackResponse> UpdateFeedbackAsync(int feedbackId, UpdateFeedbackDto dto, CancellationToken ct = default) =>
        Http.PatchAsync<FeedbackResponse>($"{Root}/feedback/{feedbackId}", dto, ct);

    // ---------------------------------------------------------------- School access & homework (B-654, B-760)

    /// <summary>The child's WebUntis access without its password; <c>Configured</c> is false when none is set up (B-654).</summary>
    public Task<SchoolAccountResponse> GetSchoolAccountAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<SchoolAccountResponse>($"{Root}/children/{childId}/school-account", ct);

    /// <summary>Sets up or changes the child's WebUntis access; on a change an empty password keeps the stored one (B-654).</summary>
    public Task<SchoolAccountResponse> SetSchoolAccountAsync(int childId, SetSchoolAccountDto dto, CancellationToken ct = default) =>
        Http.PutAsync<SchoolAccountResponse>($"{Root}/children/{childId}/school-account", dto, ct);

    /// <summary>Removes the child's WebUntis access with its stored password; <c>not_found</c> when none is set up (B-654).</summary>
    public Task DeleteSchoolAccountAsync(int childId, CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Delete, $"{Root}/children/{childId}/school-account", null, ct);

    /// <summary>The child's homework from WebUntis for the period (both days inclusive), fetched live (B-654).</summary>
    public Task<IReadOnlyList<SchoolHomeworkResponse>> GetSchoolHomeworkAsync(int childId, DateOnly? from = null, DateOnly? to = null,
        CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<SchoolHomeworkResponse>>($"{Root}/children/{childId}/school-homework"
            + PuglingHttp.Query(("from", from), ("to", to)), ct);

    /// <summary>Ticks a WebUntis homework of the child as done, above the school's own flag; a second tick keeps the first.</summary>
    public Task<SchoolHomeworkCheckResponse> CheckSchoolHomeworkAsync(int childId, long webUntisId, CancellationToken ct = default) =>
        Http.PutAsync<SchoolHomeworkCheckResponse>($"{Root}/children/{childId}/school-homework/{webUntisId}/check", null, ct);

    /// <summary>Takes the supervisor's tick on a WebUntis homework back; <c>not_found</c> when there is none.</summary>
    public Task UncheckSchoolHomeworkAsync(int childId, long webUntisId, CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Delete, $"{Root}/children/{childId}/school-homework/{webUntisId}/check", null, ct);

    /// <summary>Takes the child's new WebUntis homework over into today's homework, one per subject (B-1260).</summary>
    public Task<SchoolHomeworkImportResponse> ImportSchoolHomeworkAsync(int childId, CancellationToken ct = default) =>
        Http.PostAsync<SchoolHomeworkImportResponse>($"{Root}/children/{childId}/school-homework/import", null, ct);

    /// <summary>Takes the child's timetable over from WebUntis (B-1445); entries made by hand stay.</summary>
    public Task<TimetableImportResponse> ImportSchoolTimetableAsync(int childId, CancellationToken ct = default) =>
        Http.PostAsync<TimetableImportResponse>($"{Root}/children/{childId}/timetable/school-import", null, ct);

    /// <summary>Takes a child's timetable over from the text of an iCalendar file (B-1446).</summary>
    public Task<TimetableImportResponse> ImportTimetableFileAsync(int childId, TimetableFileImportRequest request, CancellationToken ct = default) =>
        Http.PostAsync<TimetableImportResponse>($"{Root}/children/{childId}/timetable/file-import", request, ct);

    /// <summary>The child's homework with its hand-ins, latest due day first.</summary>
    public Task<IReadOnlyList<HomeworkResponse>> ListHomeworkAsync(int childId, int? take = null, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<HomeworkResponse>>($"{Root}/children/{childId}/homework" + PuglingHttp.Query(("take", take)), ct);

    /// <summary>Sets a homework with a due day for the child.</summary>
    public Task<HomeworkResponse> CreateHomeworkAsync(int childId, CreateHomeworkDto dto, CancellationToken ct = default) =>
        Http.PostAsync<HomeworkResponse>($"{Root}/children/{childId}/homework", dto, ct);

    /// <summary>One photo of a hand-in as WebP bytes (B-761) - for a supervisor of the child only.</summary>
    public Task<byte[]> GetHomeworkPhotoAsync(int childId, int homeworkId, int photoId, CancellationToken ct = default) =>
        Http.GetBytesAsync($"{Root}/children/{childId}/homework/{homeworkId}/photos/{photoId}", ct);

    /// <summary>Accepts the hand-in; the child's homework coins are booked once.</summary>
    public Task<HomeworkResponse> AcceptHomeworkAsync(int childId, int homeworkId, CancellationToken ct = default) =>
        Http.PostAsync<HomeworkResponse>($"{Root}/children/{childId}/homework/{homeworkId}/accept", null, ct);

    /// <summary>Gives the hand-in back for rework with a note.</summary>
    public Task<HomeworkResponse> ReworkHomeworkAsync(int childId, int homeworkId, ReworkHomeworkDto dto, CancellationToken ct = default) =>
        Http.PostAsync<HomeworkResponse>($"{Root}/children/{childId}/homework/{homeworkId}/rework", dto, ct);

    /// <summary>The savings goal a supervised child pinned (B-593), or <c>null</c> when it has none. Read only.</summary>
    public Task<SavingsGoalResponse?> GetChildSavingsGoalAsync(int childId, CancellationToken ct = default) =>
        Http.GetOptionalAsync<SavingsGoalResponse>($"{Root}/children/{childId}/savings-goal", ct);

    /// <summary>Sends a supervised child a short plain-text praise (B-377); books no coins.</summary>
    public Task<PraiseResponse> SendPraiseAsync(int childId, CreatePraiseDto dto, CancellationToken ct = default) =>
        Http.PostAsync<PraiseResponse>($"{Root}/children/{childId}/praise", dto, ct);

    /// <summary>Your own praise to a child, newest first, with when it was seen (B-377).</summary>
    public Task<PuglingPage<PraiseResponse>> ListPraiseAsync(int childId, int skip = 0, int take = 100,
        CancellationToken ct = default) =>
        Http.GetPageAsync<PraiseResponse>($"{Root}/children/{childId}/praise"
            + PuglingHttp.Query(("skip", skip), ("take", take)), ct);
}
