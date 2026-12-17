namespace Pugling.Client;

/// <summary>
/// Typed access to the <b>read views</b> of the Student tier (<c>api/v1/student/…</c>): a child's
/// cross-plan vocabulary learning state, their word rollup, and the catalog-hierarchical
/// drill-down view. These endpoints are deliberately only <c>[Authorize]</c> and separate the roles inline –
/// a <b>Supervisor</b> account may therefore also read its child's state. This is exactly what an agent's
/// weakness analysis relies on; playing itself (practice/test) is out of scope here.
/// </summary>
public sealed class StudentApi(HttpClient http)
{
    private const string Root = "api/v1/student";

    /// <summary>The underlying HttpClient – an escape hatch for endpoints that don't (yet) have a wrapper.</summary>
    public HttpClient Http { get; } = http;

    // ---------------------------------------------------------------- Vocabulary progress (flat)

    /// <summary>
    /// The item learning state of a child across all study plans. <paramref name="onlyWeak"/> returns the
    /// shaky candidates (low box / poor hit rate) – the basis for targeted remedial exercises.
    /// </summary>
    public Task<IReadOnlyList<ItemProgressResponse>> ListVocabularyProgressAsync(int childId,
        int? exerciseId = null, int? maxBox = null, bool onlyWeak = false,
        int skip = 0, int take = 50, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ItemProgressResponse>>($"{Root}/children/{childId}/vocabulary-progress"
            + PuglingHttp.Query(("exerciseId", exerciseId), ("maxBox", maxBox), ("onlyWeak", onlyWeak),
                ("skip", skip), ("take", take)), ct);

    /// <summary>
    /// The learning state per <b>word</b> (aggregated across all exercises using this store word) – the
    /// "poorly learned words" view, because the same word can appear in multiple exercises.
    /// <paramref name="sourceLang"/>/<paramref name="targetLang"/> narrow it to one language pair (omitted = all).
    /// </summary>
    public Task<IReadOnlyList<WordMasteryResponse>> ListWordMasteryAsync(int childId, bool onlyWeak = false,
        int skip = 0, int take = 50, string? sourceLang = null, string? targetLang = null, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<WordMasteryResponse>>($"{Root}/children/{childId}/vocabulary-progress/by-word"
            + PuglingHttp.Query(("onlyWeak", onlyWeak), ("sourceLang", sourceLang), ("targetLang", targetLang),
                ("skip", skip), ("take", take)), ct);

    /// <summary>The answer history of an item (what was answered when and how).</summary>
    public Task<IReadOnlyList<HistoryResponse>> ListItemHistoryAsync(int childId, int itemId,
        int skip = 0, int take = 50, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<HistoryResponse>>($"{Root}/children/{childId}/vocabulary-progress/{itemId}/history"
            + PuglingHttp.Query(("skip", skip), ("take", take)), ct);

    // ---------------------------------------------------------------- Progress along the catalog

    /// <summary>
    /// The subjects relevant to the child with aggregated progress. <paramref name="active"/> distinguishes
    /// currently assigned content from purely historical content.
    /// </summary>
    public Task<IReadOnlyList<SubjectProgressResponse>> ListSubjectProgressAsync(int childId,
        string? search = null, bool? active = null, string? sort = null, string? dir = null,
        int skip = 0, int take = 50, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<SubjectProgressResponse>>($"{Root}/children/{childId}/learn/subjects"
            + PuglingHttp.Query(("search", search), ("active", active), ("sort", sort), ("dir", dir),
                ("skip", skip), ("take", take)), ct);

    /// <summary>The series units of a subject with aggregated progress.</summary>
    public Task<IReadOnlyList<SeriesUnitProgressResponse>> ListSeriesUnitProgressAsync(int childId, int subjectId,
        string? search = null, bool? active = null, string? sort = null, string? dir = null,
        int skip = 0, int take = 50, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<SeriesUnitProgressResponse>>($"{Root}/children/{childId}/learn/subjects/{subjectId}/series-units"
            + PuglingHttp.Query(("search", search), ("active", active), ("sort", sort), ("dir", dir),
                ("skip", skip), ("take", take)), ct);

    /// <summary>The vocabulary exercises of a series unit with the child's progress per exercise.</summary>
    public Task<IReadOnlyList<ExerciseProgressResponse>> ListExerciseProgressAsync(int childId, int subjectId,
        int seriesUnitId, string? search = null, bool? active = null, string? sort = null, string? dir = null,
        int skip = 0, int take = 50, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<ExerciseProgressResponse>>(
            $"{Root}/children/{childId}/learn/subjects/{subjectId}/series-units/{seriesUnitId}/vocabulary"
            + PuglingHttp.Query(("search", search), ("active", active), ("sort", sort), ("dir", dir),
                ("skip", skip), ("take", take)), ct);

    /// <summary>
    /// "Different image": rejects the frozen image choice of a carrier and redraws. Without an alternative
    /// the existing choice remains unchanged (<c>409 media_no_alternative</c>) instead of making the card imageless.
    /// </summary>
    public Task<SelectedMediaResponse> ReshuffleMediaAsync(int childId, ReshuffleMediaDto dto,
        CancellationToken ct = default) =>
        Http.PostAsync<SelectedMediaResponse>($"{Root}/children/{childId}/media-picks/reshuffle", dto, ct);

    // ---------------------------------------------------------------- The child describes itself (B-50)

    /// <summary>
    /// The selectable interest keywords the child may pick from. Unlike the creator's view this list
    /// carries no usage counts - it is a picking list, not a catalog view.
    /// </summary>
    public Task<IReadOnlyList<InterestTagOptionResponse>> ListInterestOptionsAsync(InterestFacet? facet = null,
        int skip = 0, int take = 50, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<InterestTagOptionResponse>>($"{Root}/interest-tags"
            + PuglingHttp.Query(("facet", facet), ("skip", skip), ("take", take)), ct);

    /// <summary>Own grade levels per vocabulary subject (B-742); the first read of a day evaluates it.</summary>
    public Task<IReadOnlyList<SubjectLevelResponse>> ListMySubjectLevelsAsync(CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<SubjectLevelResponse>>($"{Root}/me/subject-levels", ct);

    /// <summary>The logged-in child's own interest profile (weighted keywords plus free-text wishes).</summary>
    public Task<MyInterestProfileResponse> GetMyInterestsAsync(CancellationToken ct = default) =>
        Http.GetAsync<MyInterestProfileResponse>($"{Root}/me/interests", ct);

    /// <summary>The child's unread praise (B-377), newest first, at most five.</summary>
    public Task<IReadOnlyList<MyPraiseResponse>> ListMyPraiseAsync(CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<MyPraiseResponse>>($"{Root}/me/praise", ct);

    /// <summary>Stamps the shown praise as seen (B-377); foreign or already seen ids are ignored.</summary>
    public Task MarkMyPraiseSeenAsync(MarkPraiseSeenDto dto, CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Post, $"{Root}/me/praise/seen", dto, ct);

    /// <summary>Own penalties booked since the last confirmation (B-1692), oldest first, with their sum.</summary>
    public Task<PenaltyNoticeResponse> GetMyPenaltyNoticeAsync(CancellationToken ct = default) =>
        Http.GetAsync<PenaltyNoticeResponse>($"{Root}/me/penalty-notice", ct);

    /// <summary>The verdict on the last learning day with a duty (B-5206), or <c>null</c> when it owed nothing to applaud.</summary>
    public Task<DayPraiseResponse?> GetMyDayPraiseAsync(CancellationToken ct = default) =>
        Http.GetOptionalAsync<DayPraiseResponse>($"{Root}/me/day-praise", ct);

    /// <summary>Confirms the penalty notice up to the newest id it showed (B-1692).</summary>
    public Task MarkMyPenaltyNoticeSeenAsync(MarkPenaltyNoticeSeenDto dto, CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Post, $"{Root}/me/penalty-notice/seen", dto, ct);

    /// <summary>The child's own savings goal (B-593), or <c>null</c> when none is pinned.</summary>
    public Task<SavingsGoalResponse?> GetMySavingsGoalAsync(CancellationToken ct = default) =>
        Http.GetOptionalAsync<SavingsGoalResponse>($"{Root}/me/savings-goal", ct);

    /// <summary>Pins a listing of the own family shop as the savings goal, replacing an earlier one (B-593).</summary>
    public Task<SavingsGoalResponse> SetMySavingsGoalAsync(SetSavingsGoalDto dto, CancellationToken ct = default) =>
        Http.PutAsync<SavingsGoalResponse>($"{Root}/me/savings-goal", dto, ct);

    /// <summary>Removes the own savings goal (B-593).</summary>
    public Task ClearMySavingsGoalAsync(CancellationToken ct = default) =>
        Http.SendAsync(HttpMethod.Delete, $"{Root}/me/savings-goal", null, ct);

    /// <summary>The child's own learn level (B-1156): XP, level and progress inside it.</summary>
    public Task<LearnLevelResponse> GetMyLearnLevelAsync(CancellationToken ct = default) =>
        Http.GetAsync<LearnLevelResponse>($"{Root}/me/level", ct);

    /// <summary>The child's earned coins this week against its own previous week up to now (B-253).</summary>
    public Task<WeekCoinsResponse> GetWeekCoinsAsync(CancellationToken ct = default) =>
        Http.GetAsync<WeekCoinsResponse>($"{Root}/me/points/week", ct);

    /// <summary>
    /// Replaces the child's own interests entirely. Resolves against <b>existing</b> tags only - an unknown
    /// id yields <c>invalid_reference</c> rather than quietly creating taxonomy.
    /// </summary>
    public Task<MyInterestProfileResponse> SetMyInterestsAsync(SetMyInterestsDto dto, CancellationToken ct = default) =>
        Http.PutAsync<MyInterestProfileResponse>($"{Root}/me/interests", dto, ct);

    /// <summary>Adds a free-text wish outside the taxonomy; it lands in the supervisor-visible interest list.</summary>
    public Task<MyInterestProfileResponse> AddMyInterestWishAsync(AddInterestWishDto dto, CancellationToken ct = default) =>
        Http.PostAsync<MyInterestProfileResponse>($"{Root}/me/interests/wishes", dto, ct);

    // ---------------------------------------------------------------- Bonus training

    /// <summary>The vocabulary positions the child's tower game can build a run from.</summary>
    public Task<TowerGameOverview> GetTowerGameAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<TowerGameOverview>($"{Root}/children/{childId}/tower-game", ct);

    /// <summary>Starts a tower-game run from one plan position - the child's own seat only.</summary>
    public Task<TowerRunResponse> StartTowerRunAsync(int childId, StartTowerRunDto dto, CancellationToken ct = default) =>
        Http.PostAsync<TowerRunResponse>($"{Root}/children/{childId}/tower-game/runs", dto, ct);

    /// <summary>Assigns a token to a tower and returns the server's grading.</summary>
    public Task<TowerAssignResult> AssignTowerTokenAsync(int childId, AssignTowerTokenDto dto, CancellationToken ct = default) =>
        Http.PostAsync<TowerAssignResult>($"{Root}/children/{childId}/tower-game/assign", dto, ct);

    /// <summary>Counts play time of a running tower-game level; <c>TimeUp</c> tells the app to end it.</summary>
    public Task<TowerHeartbeatResult> TowerHeartbeatAsync(int childId, int runId, CancellationToken ct = default) =>
        Http.PostAsync<TowerHeartbeatResult>($"{Root}/children/{childId}/tower-game/runs/{runId}/heartbeat", null, ct);

    /// <summary>
    /// Ends a tower-game level with the wave the app reached; the server decides whether it is won, pays the coins and
    /// books the trophies.
    /// </summary>
    public Task<TowerRunEndResult> EndTowerRunAsync(int childId, int runId, EndTowerRunDto dto, CancellationToken ct = default) =>
        Http.PostAsync<TowerRunEndResult>($"{Root}/children/{childId}/tower-game/runs/{runId}/end", dto, ct);

    /// <summary>The towers of a tower-game run: level and the words each received since its last upgrade.</summary>
    public Task<IReadOnlyList<TowerSlotState>> GetTowersAsync(int childId, int runId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<TowerSlotState>>($"{Root}/children/{childId}/tower-game/runs/{runId}/towers", ct);

    /// <summary>Starts the writing round that upgrades the tower at <paramref name="slot"/>.</summary>
    public Task<TowerUpgradeState> StartTowerUpgradeAsync(int childId, int runId, int slot, CancellationToken ct = default) =>
        Http.PostAsync<TowerUpgradeState>($"{Root}/children/{childId}/tower-game/runs/{runId}/towers/{slot}/upgrade", null, ct);

    /// <summary>The run's most recent writing round, open or over (where it stands after a lost reply).</summary>
    public Task<TowerUpgradeState> GetTowerUpgradeAsync(int childId, int runId, CancellationToken ct = default) =>
        Http.GetAsync<TowerUpgradeState>($"{Root}/children/{childId}/tower-game/runs/{runId}/upgrade", ct);

    /// <summary>Chooses a stronger help for the word asked now in the open writing round.</summary>
    public Task<TowerUpgradeState> EaseTowerUpgradeAsync(int childId, int runId, EaseTowerUpgradeDto dto, CancellationToken ct = default) =>
        Http.PostAsync<TowerUpgradeState>($"{Root}/children/{childId}/tower-game/runs/{runId}/upgrade/ease", dto, ct);

    /// <summary>Sends the written answer for the word asked now and returns the server's grading.</summary>
    public Task<TowerUpgradeAnswerResult> AnswerTowerUpgradeAsync(int childId, int runId, AnswerTowerUpgradeDto dto,
        CancellationToken ct = default) =>
        Http.PostAsync<TowerUpgradeAnswerResult>($"{Root}/children/{childId}/tower-game/runs/{runId}/upgrade/answer", dto, ct);

    /// <summary>Leaves the open writing round; the tower keeps its words.</summary>
    public Task<TowerUpgradeState> CancelTowerUpgradeAsync(int childId, int runId, CancellationToken ct = default) =>
        Http.PostAsync<TowerUpgradeState>($"{Root}/children/{childId}/tower-game/runs/{runId}/upgrade/cancel", null, ct);

    /// <summary>The tower game's hero skins with their prices and what the child owns.</summary>
    public Task<TowerSkinState> GetTowerSkinsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<TowerSkinState>($"{Root}/children/{childId}/tower-game/skins", ct);

    /// <summary>Buys a tower-game hero skin for gems - the child's own seat only.</summary>
    public Task<TowerSkinState> BuyTowerSkinAsync(int childId, string skinId, CancellationToken ct = default) =>
        Http.PostAsync<TowerSkinState>($"{Root}/children/{childId}/tower-game/skins/{skinId}/purchase", null, ct);

    /// <summary>Opens today's tower-game chest and books its gems - the child's own seat only.</summary>
    public Task<TowerGameChestOpened> OpenTowerGameChestAsync(int childId, CancellationToken ct = default) =>
        Http.PostAsync<TowerGameChestOpened>($"{Root}/children/{childId}/tower-game/chest/open", null, ct);

    /// <summary>Today's bonus training of the child: open or locked, bonus coins against the cap, the exercise pool.</summary>
    public Task<ExtraTrainingOverview> GetExtraTrainingAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<ExtraTrainingOverview>($"{Root}/children/{childId}/extra-training", ct);

    /// <summary>Starts (or resumes) a bonus run of an exercise - the child's own seat only.</summary>
    public Task<ExtraRunResponse> StartExtraRunAsync(int childId, int exerciseId, CancellationToken ct = default) =>
        Http.PostAsync<ExtraRunResponse>($"{Root}/children/{childId}/extra-training/{exerciseId}/runs", null, ct);

    /// <summary>Submits the answers of a bonus run and returns the graded result with the coins booked.</summary>
    public Task<ExtraRunResult> SubmitExtraRunAsync(int childId, int runId, SubmitExtraRunDto dto, CancellationToken ct = default) =>
        Http.PostAsync<ExtraRunResult>($"{Root}/children/{childId}/extra-training/runs/{runId}/submit", dto, ct);

    // ---------------------------------------------------------------- Mock exam (B-1750)

    /// <summary>GET …/class-tests/{classTestId}/probes – the mock exams of a class test with the forecast per day (B-1750).</summary>
    public Task<ProbeOverview> GetProbesAsync(int childId, int classTestId, CancellationToken ct = default) =>
        Http.GetAsync<ProbeOverview>($"{Root}/children/{childId}/class-tests/{classTestId}/probes", ct);

    /// <summary>POST …/class-tests/{classTestId}/probes – starts a mock exam round or resumes today's open one.</summary>
    public Task<ProbeRunResponse> StartProbeAsync(int childId, int classTestId, CancellationToken ct = default) =>
        Http.PostAsync<ProbeRunResponse>($"{Root}/children/{childId}/class-tests/{classTestId}/probes", null, ct);

    /// <summary>POST …/probes/{runId}/answers – answers the card at the cursor and returns the next one.</summary>
    public Task<ProbeRunResponse> AnswerProbeAsync(int childId, int classTestId, int runId, ProbeAnswerDto dto,
        CancellationToken ct = default) =>
        Http.PostAsync<ProbeRunResponse>($"{Root}/children/{childId}/class-tests/{classTestId}/probes/{runId}/answers", dto, ct);

    /// <summary>POST …/probes/{runId}/submit – grades the round into a percentage and a forecast grade.</summary>
    public Task<ProbeResult> SubmitProbeAsync(int childId, int classTestId, int runId, CancellationToken ct = default) =>
        Http.PostAsync<ProbeResult>($"{Root}/children/{childId}/class-tests/{classTestId}/probes/{runId}/submit", null, ct);

    // ---------------------------------------------------------------- Mixed review (B-764)

    /// <summary>Today's mixed review of the child: the bonus lock, the cards due for it, an open round, the shared coins.</summary>
    public Task<MixedReviewOverview> GetMixedReviewAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<MixedReviewOverview>($"{Root}/children/{childId}/mixed-review", ct);

    /// <summary>Starts (or resumes) a mixed review round - the child's own seat only.</summary>
    public Task<MixedReviewRunResponse> StartMixedReviewAsync(int childId, CancellationToken ct = default) =>
        Http.PostAsync<MixedReviewRunResponse>($"{Root}/children/{childId}/mixed-review/runs", null, ct);

    /// <summary>Submits the answers of a mixed review round and returns the graded result with the coins booked.</summary>
    public Task<MixedReviewResult> SubmitMixedReviewAsync(int childId, int runId, SubmitMixedReviewDto dto, CancellationToken ct = default) =>
        Http.PostAsync<MixedReviewResult>($"{Root}/children/{childId}/mixed-review/runs/{runId}/submit", dto, ct);

    // ---------------------------------------------------------------- The child's day

    /// <summary>Today's duties of all active plans of the child, with the streak and the daily chest (B-606).</summary>
    public Task<TodayResponse> GetTodayAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<TodayResponse>($"{Root}/children/{childId}/today", ct);

    /// <summary>The child's own curve: consolidated words per evaluated day of the last four weeks (B-1206).</summary>
    public Task<ProgressCurveResponse> GetProgressCurveAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<ProgressCurveResponse>($"{Root}/children/{childId}/progress-curve", ct);

    /// <summary>The child's queue: due today, this week and overdue, ordered by what doing nothing costs (B-220).</summary>
    public Task<QueueResponse> GetQueueAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<QueueResponse>($"{Root}/children/{childId}/queue", ct);

    // ---------------------------------------------------------------- Class tests

    /// <summary>The child's upcoming class tests, earliest first, without grade (B-750).</summary>
    public Task<IReadOnlyList<UpcomingClassTestResponse>> GetUpcomingClassTestsAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<UpcomingClassTestResponse>>($"{Root}/children/{childId}/class-tests/upcoming", ct);

    /// <summary>How sure the child is in the vocabulary of a class test's bundle (B-751).</summary>
    public Task<ClassTestReadinessResponse> GetClassTestReadinessAsync(int childId, int classTestId, CancellationToken ct = default) =>
        Http.GetAsync<ClassTestReadinessResponse>($"{Root}/children/{childId}/class-tests/{classTestId}/readiness", ct);

    /// <summary>The subjects of the child's next school day with their topic (B-1447).</summary>
    public Task<DayPreviewResponse> GetDayPreviewAsync(int childId, CancellationToken ct = default) =>
        Http.GetAsync<DayPreviewResponse>($"{Root}/children/{childId}/day-preview", ct);

    // ---------------------------------------------------------------- Daily reward chest

    /// <summary>Opens the oldest waiting reward chest and books its draw - the child's own seat only.</summary>
    public Task<DailyBoxOpened> OpenDailyBoxAsync(int childId, CancellationToken ct = default) =>
        Http.PostAsync<DailyBoxOpened>($"{Root}/children/{childId}/daily-box/open", null, ct);

    /// <summary>The child reports a card (or the whole exercise) of a position with reasons and/or a text (B-628).</summary>
    public Task<FeedbackReceipt> ReportFeedbackAsync(int planId, int positionId, CreateFeedbackDto dto,
        CancellationToken ct = default) =>
        Http.PostAsync<FeedbackReceipt>($"{Root}/study-plans/{planId}/positions/{positionId}/feedback", dto, ct);

    /// <summary>The fixed feedback reasons with their reach (B-628).</summary>
    public Task<IReadOnlyList<FeedbackReasonInfo>> ListFeedbackReasonsAsync(CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<FeedbackReasonInfo>>($"{Root}/feedback-reasons", ct);

    /// <summary>The child's own homework with its hand-ins (B-760).</summary>
    public Task<IReadOnlyList<HomeworkResponse>> ListMyHomeworkAsync(int? take = null, CancellationToken ct = default) =>
        Http.GetAsync<IReadOnlyList<HomeworkResponse>>($"{Root}/homework" + PuglingHttp.Query(("take", take)), ct);

    /// <summary>
    /// Hands a homework in with one to five photos of the exercise book - the child's own seat only (B-760, B-761). Each
    /// photo is a file's content and its name; the server re-encodes it.
    /// </summary>
    public async Task<HomeworkResponse> SubmitHomeworkAsync(int homeworkId, IReadOnlyList<(ReadOnlyMemory<byte> Content, string FileName)> photos,
        CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        foreach (var (content, fileName) in photos)
        {
            var file = new ReadOnlyMemoryContent(content);
            file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, "photos", fileName);
        }
        return await Http.PostContentAsync<HomeworkResponse>($"{Root}/homework/{homeworkId}/submissions", form, ct);
    }

    /// <summary>"Ja, erledigt" for homework from school: done at once, without a photo and without coins (B-761 decision 9).</summary>
    public Task<HomeworkResponse> ConfirmHomeworkAsync(int homeworkId, CancellationToken ct = default) =>
        Http.PostAsync<HomeworkResponse>($"{Root}/homework/{homeworkId}/confirmation", null, ct);

    /// <summary>One photo of the own homework as WebP bytes (B-761).</summary>
    public Task<byte[]> GetMyHomeworkPhotoAsync(int homeworkId, int photoId, CancellationToken ct = default) =>
        Http.GetBytesAsync($"{Root}/homework/{homeworkId}/photos/{photoId}", ct);
}
