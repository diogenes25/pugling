using System.Text.Json.Nodes;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Pugling.Api.Auth;
using Pugling.Api.Data;
using Pugling.Api.Errors;
using Pugling.Api.OpenApi;
using Pugling.Api.Services.Shared.Push;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

// Serilog as the only logging backend: console (readable while developing) + a rolling JSON file
// (machine-readable, kept for 14 days). shared:true because in the integration tests several hosts write
// into the same file in parallel. Level/overrides come from the "Serilog" section of the configuration.
builder.Host.UseSerilog((context, services, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(new CompactJsonFormatter(), "logs/pugling-.clef",
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, shared: true));

builder.Services.AddControllers(o =>
    {
        // Why a convention and not an attribute per action: see SuccessResponseConvention.
        o.Conventions.Add(new SuccessResponseConvention());
        // A null element of a non-nullable list is malformed input, not a 500 (B-397).
        o.Filters.Add(new Pugling.Api.Errors.NullElementGuardFilter());
        // B-1442: a "view as child" token reads everything but writes only on the admitted play paths.
        o.Filters.Add(new ImpersonationWriteFilter());
    })
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        // **Unknown fields are rejected, not swallowed.** The default `Skip` turned a mistyped or outdated
        // field into a silent nothing: the caller got 201 Created and believed their value had arrived. For an
        // API-first product whose consumers are generated clients and AI agents, that is the most expensive
        // default there is - it turns a contract error into silent data loss.
        // See docs/codequalitaet-gates-plan.md (L3/B3).
        o.JsonSerializerOptions.UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
    });

// Serve model validation errors as clean, English ProblemDetails. Two problems of the default are fixed
// here: (1) if JSON deserialization fails (e.g. a string instead of an int), the raw System.Text.Json
// message leaks the internal DTO type name; (2) the body parameter bound as null additionally produces a
// misleading "field is required". The API responses are English on purpose (i18n) - localizing is the
// client's job.
builder.Services.Configure<ApiBehaviorOptions>(o =>
{
    o.InvalidModelStateResponseFactory = context =>
    {
        var modelState = context.ModelState;
        // JSON deserialization errors come with "$" path keys (e.g. "$.adultId"). If one exists, the body
        // could not be parsed - the body parameter bound as null then produces a misleading "field is
        // required" entry (without "$"). Suppress only THAT one, not real route/query/field errors (which are
        // legitimate despite a body parse error).
        var hasJsonError = modelState.Keys.Any(key => key.StartsWith('$'));
        // Only the body parameter bound as null produces that misleading "field is required" - not a genuinely
        // missing route/query parameter. So tie it to the body parameter name (instead of "every non-$ key"),
        // otherwise legitimate missing required route/query fields would be swallowed.
        var bodyParamNames = context.ActionDescriptor.Parameters
            .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);
        // The action's (body) parameter types, against which we resolve a JSON path like "$.unitType" in order
        // to name the allowed values for an invalid enum value.
        var parameterTypes = context.ActionDescriptor.Parameters.Select(p => p.ParameterType);
        var errors = new Dictionary<string, string[]>();
        // An unknown field is not a failed value check but a contract error on the caller's side - so it gets
        // its own code `unknown_field` instead of `validation_error`.
        var hasUnknownField = false;
        foreach (var (key, entry) in modelState)
        {
            if (entry.Errors.Count == 0) continue;
            if (hasJsonError && bodyParamNames.Contains(key)
                && entry.Errors.All(e => e.ErrorMessage.Contains("is required", StringComparison.Ordinal)))
                continue;

            // If the path is an enum field we know its allowed values - independent of the raw message.
            var enumType = EnumSchemaHelp.EnumTypeForJsonPath(parameterTypes, key);
            // Unknown field (`UnmappedMemberHandling.Disallow`): the raw System.Text.Json message names the
            // internal DTO type name and therefore must not reach the outside - as with the conversion errors.
            // It is recognized by its message text; the same route as the existing "could not be converted",
            // and pinned down by `UnknownFieldTests`.
            if (entry.Errors.Any(e => e.ErrorMessage.Contains("could not be mapped to any .NET member", StringComparison.Ordinal)))
                hasUnknownField = true;
            var messages = entry.Errors
                .Select(e => e.ErrorMessage.Contains("could not be mapped to any .NET member", StringComparison.Ordinal)
                    ? "Unknown field. The request contract has no such field – remove it or check the API documentation."
                    : e.ErrorMessage.Contains("could not be converted", StringComparison.Ordinal)
                    ? enumType is not null
                        // Invalid enum value: name the allowed values (instead of "something was wrong").
                        ? $"The value is not one of the allowed values: {string.Join(", ", EnumSchemaHelp.AllowedValues(enumType))}."
                        // Other conversion errors (e.g. string instead of int): the raw message leaks the DTO type.
                        : "The value is not of the expected type."
                    : e.ErrorMessage)
                .ToArray();
            // Strip only the leading "$." token of the JSON path (not by character set, otherwise a root key
            // "$" becomes the empty string and inner dots disappear).
            var name = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
            errors[name] = messages;
        }

        var apiError = hasUnknownField ? ApiErrors.UnknownField : ApiErrors.ValidationError;
        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = apiError.Title,
            Type = apiError.TypeUri,
        };
        // Machine-readable code + traceId - this path builds the ProblemDetails itself (bypassing the
        // factory), so it has to set the traceId extension itself like every other error path.
        problem.Extensions["code"] = apiError.Code;
        ProblemDetailsStamping.ApplyTraceId(problem, context.HttpContext);
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    };
});

// API versioning through a URL segment (/api/v1/…). Default 1.0; the version segment sits centrally in
// ApiRoutes.V1. Future breaking changes go through a parallel v2 instead of backwards compatibility.
builder.Services.AddApiVersioning(o =>
    {
        o.DefaultApiVersion = new ApiVersion(1, 0);
        o.AssumeDefaultVersionWhenUnspecified = true;
        o.ReportApiVersions = true;
    })
    .AddApiExplorer(o =>
    {
        o.GroupNameFormat = "'v'VVV";
        o.SubstituteApiVersionInUrl = true;
    });
// One uniform error schema: all errors (validation, domain errors, unhandled exceptions) as RFC-compliant
// application/problem+json instead of bare strings. The CustomizeProblemDetails hook runs for the
// middleware paths (UseExceptionHandler/UseStatusCodePages: empty 401/403/404/429, 500) and stamps a
// status-based error code there if none is set.
// Before the ProblemDetails fallback: a client abort is not a server error (see the handler).
builder.Services.AddExceptionHandler<ClientAbortExceptionHandler>();
// A save that lost a race against a parallel change or delete is a 409, not a server error (B-1731).
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    var status = ctx.ProblemDetails.Status ?? ctx.HttpContext.Response.StatusCode;
    if (status < 400) status = StatusCodes.Status500InternalServerError; // never stamp a success status
    ProblemDetailsStamping.StampFallback(ctx.ProblemDetails, status);
});
// MVC error results (Problem()/ValidationProblem() AND the [ApiController] auto-conversion of
// NotFound()/Conflict()/…) do NOT run through CustomizeProblemDetails but through the
// ProblemDetailsFactory. Replace it here so that this path stamps a code as well.
builder.Services.AddSingleton<Microsoft.AspNetCore.Mvc.Infrastructure.ProblemDetailsFactory,
    CodeStampingProblemDetailsFactory>();
// Single query stated explicitly: it is EF's default anyway, and stating it silences the
// MultipleCollectionIncludeWarning logged once per compiled query (media graph, class tests). A family's row
// counts keep the cartesian product small; split queries would trade that for non-atomic reads.
// B-1442: the walls keep every write under a "view as child" token to the supervisor's own run - tracked saves
// (ImpersonationWall) and bulk statements (ImpersonationCommandWall).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ImpersonationWall>();
builder.Services.AddScoped<ImpersonationCommandWall>();
// B-1154: the round a request drives, stamped onto its ledger credits at the save.
builder.Services.AddScoped<LedgerRunScope>();
builder.Services.AddScoped<LedgerRunStamp>();
builder.Services.AddDbContext<PuglingDbContext>((sp, o) =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=pugling.db",
        sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery))
        .AddInterceptors(sp.GetRequiredService<ImpersonationWall>(), sp.GetRequiredService<ImpersonationCommandWall>(),
            sp.GetRequiredService<LedgerRunStamp>()));
// The clock as a dependency: every rule in controllers and services reads it, so a test can freeze it for the
// second range (the anti-farming lower bound of the fast-answer bonus) and advance it by days (a child
// practising for four weeks). Token lifetime stays on the wall clock on purpose - a simulated month must not
// log the simulated child out.
builder.Services.AddSingleton(TimeProvider.System);
// B-730: "today" is the calendar day in the family's zone, formed in one place (LearningDay) - never from the UTC date.
builder.Services.Configure<LearningDayOptions>(builder.Configuration.GetSection(LearningDayOptions.SectionName));
builder.Services.AddSingleton<LearningDay>();
// The time windows of the points multiplier are configuration, not a table (E12) - which makes the service
// a pure function that needs neither a DB nor a cancellation token.
builder.Services.Configure<ScoringOptions>(builder.Configuration.GetSection(ScoringOptions.SectionName));
builder.Services.AddScoped<ScoringService>();
// B-740: the one grading key (share in percent -> grade 1..6); the table is configuration, not code.
builder.Services.AddOptions<GradingOptions>().Bind(builder.Configuration.GetSection(GradingOptions.SectionName))
    .Validate(o => GradeKey.IsValid(o.Thresholds),
        "Grading:Thresholds braucht genau fünf streng fallende Grenzen zwischen 0 und 100 (Note 1 zuerst).")
    .ValidateOnStart();
builder.Services.AddScoped<WalletService>();
builder.Services.AddScoped<ShopService>();
builder.Services.AddScoped<SavingsGoalService>();
builder.Services.AddScoped<PraiseService>();
builder.Services.AddScoped<PenaltyNoticeService>();
builder.Services.AddScoped<DayPraiseService>();
builder.Services.AddScoped<MetricsService>();
builder.Services.AddScoped<LearnLevelService>();
builder.Services.AddScoped<GamificationService>();
// Daily reward box: the positive counterpart to the PenaltyCoins stick (B-105).
builder.Services.Configure<DailyBoxOptions>(builder.Configuration.GetSection(DailyBoxOptions.SectionName));
builder.Services.AddScoped<DailyBoxService>();
builder.Services.AddScoped<LootService>();
builder.Services.Configure<ExtraTrainingOptions>(builder.Configuration.GetSection(ExtraTrainingOptions.SectionName));
builder.Services.AddScoped<ExtraTrainingService>();
builder.Services.AddScoped<MixedReviewService>();
builder.Services.Configure<ProbeOptions>(builder.Configuration.GetSection(ProbeOptions.SectionName));
builder.Services.AddScoped<ProbeService>();
// B-220: the child's queue (today, this week, overdue) - a read model over the day view, missions and objectives.
builder.Services.AddScoped<ChildQueueService>();
builder.Services.Configure<TowerGameOptions>(builder.Configuration.GetSection(TowerGameOptions.SectionName));
builder.Services.Configure<HomeworkOptions>(builder.Configuration.GetSection(HomeworkOptions.SectionName));
builder.Services.AddScoped<TowerGameService>();
builder.Services.AddScoped<OfflinePackService>();
builder.Services.AddScoped<OfflineSyncService>();
// Data Protection encrypts the tower game's item references (B-851) and the children's school passwords (B-654). The key
// ring lives next to the database (or at DataProtection:KeysPath) so that a backup of the database folder carries it: without
// it a stored school password is unreadable. Deliberately not the user profile - a service account or a moved instance
// would silently start a new ring. Accepted for now (B-654, open question B-1210): the key files are not encrypted at rest, so
// whoever holds the database folder or its backups can decrypt the school passwords; the encryption guards a leaked bare
// database file, not the whole folder.
builder.Services.AddDataProtection()
    .SetApplicationName("Pugling")
    .PersistKeysToFileSystem(new DirectoryInfo(DataProtectionKeys.ResolvePath(builder.Configuration)));
// B-654: the school's WebUntis - the first outgoing call of the API. Cookies are carried per fetch by hand, never in a
// shared container, so two children's sessions cannot mix.
builder.Services.Configure<WebUntisOptions>(builder.Configuration.GetSection(WebUntisOptions.SectionName));
builder.Services.AddHttpClient<IWebUntisConnector, WebUntisConnector>()
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false });
builder.Services.AddScoped<SchoolHomeworkService>();
builder.Services.AddScoped<SchoolTimetableService>();
builder.Services.AddScoped<DayPreviewService>();
builder.Services.AddScoped<WarmUpService>();
builder.Services.AddScoped<PlacementService>();
// B-1260: the school homework taken over into the day's homework, by the timer on school days and on the supervisor's call.
builder.Services.AddScoped<SchoolHomeworkImportService>();
if (builder.Configuration.GetValue($"{WebUntisOptions.SectionName}:{nameof(WebUntisOptions.DailyImportEnabled)}", true))
    builder.Services.AddHostedService<SchoolHomeworkImportTimer>();
// The position-based learning engine: practice/Leitner per study plan position.
builder.Services.AddScoped<PositionPlayService>();
builder.Services.AddScoped<ExerciseFeedbackService>();
// The supervisor's judgement of a feedback and the correction a justified one books (B-767, B-768).
builder.Services.AddScoped<FeedbackCorrectionService>();
builder.Services.AddScoped<HomeworkStoffService>();
builder.Services.AddScoped<HomeworkService>();
builder.Services.Configure<StudyTimeOptions>(builder.Configuration.GetSection(StudyTimeOptions.SectionName));
builder.Services.AddScoped<StudyTimeService>();
// B-761: the homework photos beside the database - a folder, so stateless.
builder.Services.AddSingleton<HomeworkPhotoStore>();
// Goal/points engine of the position model: the done rule per check mode + idempotent goal points.
builder.Services.AddScoped<PositionProgressService>();
// B-731: which days owe a duty (Monday to Saturday outside the child's pauses).
builder.Services.AddScoped<DutyCalendar>();
// B-733: the supervisor's evaluation per day and subject, stored once per closed day.
builder.Services.AddScoped<DailyEvaluationService>();
builder.Services.AddScoped<TargetStatusService>();
builder.Services.AddScoped<DailySummaryService>();
builder.Services.AddScoped<DailyPlanner>();
builder.Services.AddScoped<PlannerCutoffService>();
builder.Services.AddScoped<DailyTaskStrikeService>();
builder.Services.AddScoped<DailyTaskAddService>();
// B-3204: Web Push - the server's VAPID key beside the database, the sender (a stub in the test hosts), the reminder pass the
// day planner's timer calls, and the configuration of hour and quiet time.
builder.Services.Configure<ReminderOptions>(builder.Configuration.GetSection(ReminderOptions.SectionName));
builder.Services.AddSingleton<VapidKeys>();
builder.Services.AddHttpClient<IPushSender, WebPushSender>(c => c.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        ConnectCallback = PushEndpoint.ConnectAsync,
    });
builder.Services.AddScoped<PushReminderService>();
// B-734: the day planner's timer; off in the test hosts, where it would run in every integration test.
if (builder.Configuration.GetValue("Planner:BackgroundEnabled", true))
    builder.Services.AddHostedService<DailyPlanTimer>();
// The preparation duty before a class test (B-752): reconciled on the child's login, right before the penalty settlement.
builder.Services.Configure<ClassTestPrepOptions>(builder.Configuration.GetSection(ClassTestPrepOptions.SectionName));
builder.Services.AddScoped<ClassTestPrepService>();
builder.Services.AddScoped<AssignmentService>();
builder.Services.AddScoped<ClassTestScanService>();
// Learning report per position: "which word sits and which does not" (box/mastery + test hit rate).
builder.Services.AddScoped<PositionReportService>();
// Birkenbihl automation: tokenize a sentence + look the words up in the vocabulary store (word-for-word decoding).
builder.Services.AddScoped<BirkenbihlDecodingService>();
// Find-or-create: makes sure every word used in an exercise sits in the central store.
builder.Services.AddScoped<VocabularyStoreService>();
// Finds the knowledgeable creator for a child (series > subject > grade > school type). Deterministic, so
// that the same data yields the same teacher - where an exercise came from stays traceable.
builder.Services.AddScoped<CreatorProfileService>();
builder.Services.AddScoped<MediaDemandService>();
// Find-or-create for the shared interest taxonomy - the one place where text becomes a tag (the creator
// tags images, the supervisor maintains interests, the backfill takes over free text). Separate paths would
// create duplicates and make the "image ↔ child" matching run dry exactly there.
builder.Services.AddScoped<InterestTagService>();
// Markdown snapshot of the test remarks: the only bridge to the skills, which run against a throwaway DB
// and can only see the real remarks as a file in the repository.
builder.Services.AddScoped<RemarkExportService>();
// Image ⇢ carrier assignment (vocabulary/item/exercise). Three carriers, one flow - the service keeps it in
// one place; the controllers differ only in route and rights check.
builder.Services.AddScoped<MediaLinkService>();
// The place where the media store and the child profile meet: "many renditions" become ONE image (filter
// hard by suitability/dislikes, then score by interests) - and the choice is frozen, because image
// constancy is the retention effect when learning vocabulary.
builder.Services.AddScoped<MediaSelector>();
// Image upload: storage behind an interface (today the local file system, later possibly blob storage)
// plus the server-side variant generation. Both stateless → singleton.
builder.Services.AddSingleton(builder.Configuration.GetSection("Media").Get<MediaOptions>() ?? new MediaOptions());
builder.Services.AddSingleton<IMediaStorage, LocalMediaStorage>();
// Test remarks: the cross-account view (`?scope=all`) is open in **development** and closed otherwise. The
// default lives here and not in an appsettings file so that a fresh clone is served correctly without an
// extra step; an explicit `Remarks:GlobalRead` in the configuration wins.
builder.Services.AddSingleton(builder.Configuration.GetSection("Remarks").Get<RemarkOptions>()
    ?? new RemarkOptions { GlobalRead = builder.Environment.IsDevelopment() });
builder.Services.AddSingleton<MediaImageProcessor>();
// Maintains the stably identified items of a vocabulary exercise (id-preserving sync config → item table).
builder.Services.AddScoped<ExerciseItemService>();
builder.Services.AddScoped<WeakWordReviewService>();
// Rolls the cross-plan learning state per (child, item) forward and records the answer history.
builder.Services.AddScoped<ItemProgressService>();
builder.Services.AddScoped<KnowledgeService>();
builder.Services.AddScoped<CardService>();
// B-732: why a typed answer was wrong, decided where it is graded (the synonym check reads the vocabulary store).
builder.Services.AddScoped<AnswerErrorClassifier>();
// Child-centric drill-down view on vocabulary progress along the catalog hierarchy (subject→series unit→exercise→item).
builder.Services.AddScoped<ChildLearnProgressService>();
// B-741: the grade level per child and vocabulary subject, evaluated lazily once per learning day.
builder.Services.AddScoped<SubjectLevelService>();
// Outcome/mastery goals per child on a catalog scope; evaluated live against the learning state.
// "Big goals" (the OKR core): evaluation (learning state + class test grade), supervisor CRUD and idempotent rewards.
builder.Services.AddScoped<ObjectiveEvaluationService>();
builder.Services.AddScoped<ObjectiveService>();
builder.Services.AddScoped<ObjectiveRewardService>();
// The supervisor's cross-child daily dashboard ("who managed what today?").
builder.Services.AddScoped<ChildrenDashboardService>();
// The supervisor's one look per child: on track, homework, next class test.
builder.Services.AddScoped<ChildrenGlanceService>();
builder.Services.AddScoped<ClassTestReadinessService>();
builder.Services.AddScoped<AuthAccess>();
builder.Services.AddScoped<ExercisePermissionService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<PlanOwnershipFilter>();
builder.Services.AddScoped<ChildOwnershipFilter>();
// Operations/monitoring probe: checks whether the API is running AND the database is reachable/migrated.
builder.Services.AddHealthChecks().AddDbContextCheck<PuglingDbContext>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<ArithmeticProblemGenerator>();
builder.Services.AddSingleton<AnswerGrader>();
// Exercise types as a plugin contract: one class per type (IExerciseType), resolved through the registry
// (replaces the former ExerciseType enum and the switch/checker sites scattered around).
builder.Services.AddExerciseTypes();
// Extraction of the exercise contents from the ConfigJson (a thin facade over the registry).
builder.Services.AddSingleton<ExerciseContentProvider>();
// DB-backed resolution (vocabulary store refs → ContentItems, among others); scoped because of the DbContext.
builder.Services.AddScoped<ExerciseContentResolver>();
// Preview mode: the supervisor plays an exercise through without side effects (uses resolver + AnswerGrader); scoped because of the resolver.
builder.Services.AddScoped<ExercisePreviewService>();
// Allowed origins from the configuration (`Cors:Origins`, comma-separated or as an array); the default is
// the Vite dev server. Configurable because a prod deploy runs under its own name - a hard-wired localhost
// would be the reason the app "loads nothing without an error message" there.
var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
    ?? builder.Configuration.GetValue<string>("Cors:Origins")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? ["http://localhost:5173"];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    // WithExposedHeaders: otherwise the browser app may not read the paging header X-Total-Count
    // (AllowAnyHeader covers request headers only, not the release of response headers).
    p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()
        .WithExposedHeaders("X-Total-Count")));

// Login throttle against PIN brute force: only a few attempts per IP per minute (policy "login" on the auth
// endpoints). Switchable through configuration, because the in-process test server would otherwise share
// one IP partition and its many test logins would wrongly get 429.
var loginRateLimitEnabled = builder.Configuration.GetValue("RateLimiting:LoginEnabled", true);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", http => loginRateLimitEnabled
        ? RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })
        : RateLimitPartition.GetNoLimiter("disabled"));
});

// JWT authentication (the PIN login issues the tokens, see AuthController/TokenService).
// Fail fast: outside development, signing with the dev fallback key is NOT allowed.
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]))
    throw new InvalidOperationException("Konfiguration 'Jwt:Key' muss in Nicht-Dev-Umgebungen gesetzt sein.");
var tokenService = new TokenService(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = tokenService.SigningKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        // A valid signature is not enough once the account is deleted (B-245).
        o.Events = new JwtBearerEvents { OnTokenValidated = TokenSubjectCheck.ValidateAsync };
    });
builder.Services.AddAuthorization();

// OpenAPI: a bearer security scheme so that Swagger UI shows an "Authorize" button.
builder.Services.AddOpenApi(o =>
{
    // `OpenApi:ExamplesEnabled=false` yields the **contract-pure** document: schemas, paths and status codes,
    // without the verified examples. Only the test that checks in docs/openapi/v1.json switches it off - the
    // examples are documentation, not contract, and they are not byte-stable (see OpenApiExampleCatalog.Empty).
    o.AddOperationTransformer(new OpenApiExamplesOperationTransformer(
        builder.Configuration.GetValue("OpenApi:ExamplesEnabled", true)
            ? OpenApiExampleCatalog.Load(builder.Environment.ContentRootPath)
            : OpenApiExampleCatalog.Empty));

    // Spell enum fields out in the documentation: the JsonStringEnumConverter already emits the enum values
    // in the schema; here we additionally write the allowed values into the description so that Swagger/Scalar
    // show them readably (and the 400 message "allowed values: …" has its counterpart in the docs).
    o.AddSchemaTransformer((schema, context, _) =>
    {
        // Nullable<TEnum> is NOT IsEnum - so an enum the generator reaches through a "TEnum?" field first
        // ended up as bare type integer without values, although the API sends the name.
        var enumType = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (enumType.IsEnum)
        {
            var names = EnumSchemaHelp.AllowedValues(enumType);
            // The API accepts/returns enums as STRINGS (the global JsonStringEnumConverter); otherwise the
            // generator annotates them as integer without a value list - so write reality into the schema:
            // string + explicit enum values, plus the values in the description for Swagger/Scalar.
            schema.Type = JsonSchemaType.String;
            // A [Flags] enum travels as a COMMA-SEPARATED COMBINATION (e.g. "Realschule, Gymnasium"), not one
            // of the single names - an `enum` list of just the individual names would reject exactly the
            // values the server actually sends (B-60). Structural check on the attribute, not on the type
            // name, so every future [Flags] type is covered for free (same rule as
            // PuglingDbContext.ApplyEnumConvention's [Flags] exception).
            if (!enumType.IsDefined(typeof(FlagsAttribute), inherit: false))
                schema.Enum = [.. names.Select(n => (JsonNode)JsonValue.Create(n))];
            var hint = enumType.IsDefined(typeof(FlagsAttribute), inherit: false)
                ? $"Comma-separated combination of: {string.Join(", ", names)}."
                : $"Allowed values: {string.Join(", ", names)}.";
            schema.Description = string.IsNullOrEmpty(schema.Description) ? hint : $"{schema.Description}\n\n{hint}";
        }
        else if (schema.Properties is { Count: > 0 })
        {
            // Set required correctly: the generator marks EVERY record constructor parameter as required -
            // including nullable (optional) ones such as "string?"/"TEnum?". Recompute it from the nullability
            // so that Swagger/Scalar report required vs. optional truthfully (partial-update DTOs above all).
            // SortedSet instead of HashSet - the same reason as with the tags below: only the sorted set
            // promises an enumeration order, and the serializer emits `required` in that order. Since the
            // document is checked in and diffed (docs/openapi/README.md), that order is now part of a gate;
            // HashSet happened to enumerate in insertion order, which is an implementation detail, not a
            // promise.
            // A parameter with a DEFAULT VALUE is optional, however non-nullable it may be: omitting
            // `bool ClearBirthYear = false` or `string Format = "webp"` is legal and the server fills in the
            // default. Nullability alone cannot see that; the generator has already written the default into
            // the property schema, so that is the reliable signal. An explicitly `required`/[JsonRequired]
            // member keeps precedence - otherwise this would silently contradict the promise that
            // EnumSchemaHelp.RequiredJsonPropertyNames makes.
            // KNOWN LIMIT: `required` is a statement per SCHEMA, "has a default" one about binding the
            // REQUEST. Where one schema serves both directions, a field that is always present in the
            // response now looks optional - today that is only ArithmeticProblem.Tolerance.
            var explicitlyRequired = context.JsonTypeInfo.Properties
                .Where(p => p.IsRequired)
                .Select(p => p.Name)
                .ToHashSet(StringComparer.Ordinal);
            var withDefault = schema.Properties
                .Where(p => p.Value.Default is not null && !explicitlyRequired.Contains(p.Key))
                .Select(p => p.Key);
            schema.Required = new SortedSet<string>(
                EnumSchemaHelp.RequiredJsonPropertyNames(context.JsonTypeInfo).Except(withDefault),
                StringComparer.Ordinal);
        }
        return Task.CompletedTask;
    });

    // The single values of a [Flags] enum, as a SIBLING schema (B-149). Its own schema deliberately carries
    // no `enum` list (see above, B-60) - which leaves the individual names unreachable for a generated
    // client, so the frontend kept them as a hand-written copy that nothing checked. The sibling is purely
    // additive: no operation references it (the generator emits it regardless), the [Flags] schema itself
    // stays untouched, and the frontend can derive its selection list from the generated union type - a
    // missing value then fails the build instead of showing up as a disabled option nobody can pick.
    o.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Components ??= new OpenApiComponents();
        doc.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        // Reflective over the [Flags] TYPES, not over a name like "SchoolTypes" - a second one added later
        // is covered for free. Same rule as the B-60 gate it deliberately does not trip.
        var flagsEnums = typeof(PointKind).Assembly.GetTypes()
            .Where(t => t.IsEnum && t.IsDefined(typeof(FlagsAttribute), inherit: false))
            .Where(t => doc.Components.Schemas.ContainsKey(t.Name));
        foreach (var type in flagsEnums)
        {
            var names = EnumSchemaHelp.AllowedValues(type);
            var sibling = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = [.. names.Select(n => (JsonNode)JsonValue.Create(n))],
                Description = $"A SINGLE value of the [Flags] enum `{type.Name}`. That type itself travels as "
                    + "a comma-separated combination and therefore carries no value list; this sibling exists "
                    + "so a generated client can reason about the individual names.",
            };
            // Add, never overwrite. Contract schemas already exist by the time document transformers run, so
            // a DTO named `SchoolTypesValue` would silently be REPLACED by this string enum - the operations
            // would keep pointing at a schema that no longer describes what they send, and no gate would
            // notice (the uniqueness gate only sees C# types, not synthesised names). Failing loud here turns
            // that into a red ContractDocumentTests run naming the collision.
            if (!doc.Components.Schemas.TryAdd($"{type.Name}Value", sibling))
                throw new InvalidOperationException(
                    $"Schema '{type.Name}Value' already exists - the [Flags] sibling name (B-149) collides "
                    + "with a contract type. Rename that type; the suffix is reserved.");
        }
        return Task.CompletedTask;
    });

    o.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Components ??= new OpenApiComponents();
        doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT aus POST /api/auth/adult bzw. /api/auth/child einfügen.",
        };
        doc.Security =
        [
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", doc)] = new List<string>()
            }
        ];
        return Task.CompletedTask;
    });
    // Control the tag order in Swagger/Scalar: the tags follow the tier (creator → supervisor → student, auth
    // first), alphabetically within a tier. Without this the UI shows the groups in random controller load
    // order. Rank by the tag prefix that carries the role.
    o.AddDocumentTransformer((doc, _, _) =>
    {
        if (doc.Tags is { Count: > 0 })
        {
            static int Rank(string name) => name switch
            {
                "Auth" => 0,
                _ when name.StartsWith("Creator – ", StringComparison.Ordinal) => 1,
                _ when name.StartsWith("Supervisor – ", StringComparison.Ordinal) => 2,
                _ when name.StartsWith("Student – ", StringComparison.Ordinal) => 3,
                _ => 9,
            };
            // SortedSet instead of HashSet: its enumeration order is contractually the comparer order (HashSet
            // guarantees none), and the OpenAPI serializer emits the tags in enumeration order. Comparer =
            // (rank, then name) - a total order over unique tag names, so nothing gets deduplicated.
            var byRankThenName = Comparer<OpenApiTag>.Create((a, b) =>
                Rank(a.Name ?? "").CompareTo(Rank(b.Name ?? "")) is var r and not 0
                    ? r
                    : string.CompareOrdinal(a.Name, b.Name));
            doc.Tags = new SortedSet<OpenApiTag>(doc.Tags, byRankThenName);
        }
        return Task.CompletedTask;
    });
    // Document the error codes in the schema: extend the ProblemDetails schemas with the machine-readable
    // code property (with an enum of all known codes) so that Swagger/clients know them.
    o.AddDocumentTransformer((doc, _, _) =>
    {
        if (doc.Components?.Schemas is { } schemas)
        {
            foreach (var name in new[] { "ProblemDetails", "HttpValidationProblemDetails" })
            {
                if (schemas.TryGetValue(name, out var schema) && schema is OpenApiSchema s)
                {
                    s.Properties ??= new Dictionary<string, IOpenApiSchema>();
                    s.Properties["code"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Description = "Stabiler, maschinenlesbarer Fehler-Code (Client-Verzweigung/-Lokalisierung).",
                        Enum = [.. ApiErrors.AllCodes.Select(c => (JsonNode)JsonValue.Create(c))],
                    };
                }
            }
        }
        return Task.CompletedTask;
    });

    // B-100 (AC1): every non-anonymous operation names 401 (and, where a role gates it, 403) - today only
    // 5 of 323 operations declare it via an explicit [ProducesResponseType], so a client reading the
    // document alone cannot tell "needs auth" from "public". [AllowAnonymous]/[Authorize(Roles=…)] on either
    // the controller or the action both surface on EndpointMetadata (ASP.NET Core merges them for MVC
    // actions), so a single check covers both levels.
    o.AddOperationTransformer((operation, context, _) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAllowAnonymous>().Any())
            return Task.CompletedTask;

        var problemDetails = new OpenApiSchemaReference("ProblemDetails", context.Document);
        operation.Responses ??= new OpenApiResponses();
        operation.Responses.TryAdd("401", new OpenApiResponse
        {
            Description = "Unauthorized",
            Content = new Dictionary<string, OpenApiMediaType> { ["application/json"] = new() { Schema = problemDetails } },
        });
        if (metadata.OfType<IAuthorizeData>().Any(a => !string.IsNullOrEmpty(a.Roles)))
            operation.Responses.TryAdd("403", new OpenApiResponse
            {
                Description = "Forbidden",
                Content = new Dictionary<string, OpenApiMediaType> { ["application/json"] = new() { Schema = problemDetails } },
            });
        return Task.CompletedTask;
    });

    // B-100 (AC2): every operation that paginates via skip/take also declares the response header it
    // actually sends - `httpPaged` (frontend/src/lib/api.ts) reads `X-Total-Count` today, the document
    // just never said so. Keyed off the query parameters themselves, not a route/controller list, so a
    // future paginated endpoint is covered without a second place to remember it.
    o.AddOperationTransformer((operation, _, _) =>
    {
        if (operation.Parameters?.Any(p => p.Name is "skip" or "take") != true || operation.Responses is null)
            return Task.CompletedTask;

        foreach (var (status, response) in operation.Responses)
        {
            if (!status.StartsWith("2", StringComparison.Ordinal) || response is not OpenApiResponse r) continue;
            r.Headers ??= new Dictionary<string, IOpenApiHeader>();
            r.Headers.TryAdd("X-Total-Count", new OpenApiHeader
            {
                Description = "Total row count before paging (skip/take).",
                Schema = new OpenApiSchema { Type = JsonSchemaType.Integer },
            });
        }
        return Task.CompletedTask;
    });

    // B-100 (AC3), decision 2: rather than chase why [EndpointSummary] fails to resolve specifically on
    // ExerciseControllerBase<TConfig>'s shared Create/Update (12 types share one generic method, so a
    // static attribute there could not be type-specific anyway), read the type-specific label straight
    // from the manifest - the same source of truth the frontend uses for display names
    // (frontend/CLAUDE.md, "Übungstypen kommen aus dem Server-Manifest"). The route's last non-parameter
    // segment IS the type's AuthoringRoute by construction (ExerciseRoutes.Base + "/<segment>").
    o.AddOperationTransformer((operation, context, _) =>
    {
        if (!string.IsNullOrEmpty(operation.Summary) || context.Description.HttpMethod is not ("POST" or "PUT"))
            return Task.CompletedTask;
        // Narrowed to methods actually declared on the generic base (not just "route ends in a name that
        // happens to match some AuthoringRoute") - a future non-exercise POST/PUT sharing a segment name
        // (e.g. a hypothetical "list"/"grammar" endpoint elsewhere) must not silently inherit a wrong,
        // plausible-looking exercise-type summary.
        var declaringType = (context.Description.ActionDescriptor as Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor)?.MethodInfo.DeclaringType;
        if (declaringType is not { IsGenericType: true } || declaringType.GetGenericTypeDefinition() != typeof(ExerciseControllerBase<>))
            return Task.CompletedTask;

        var segment = context.Description.RelativePath?.Split('/').LastOrDefault(s => !s.Contains('{', StringComparison.Ordinal));
        if (segment is null)
            return Task.CompletedTask;

        var registry = context.ApplicationServices.GetRequiredService<Pugling.Api.Exercises.ExerciseTypeRegistry>();
        var manifest = registry.Manifests.FirstOrDefault(m => m.AuthoringRoute == segment);
        if (manifest is null)
            return Task.CompletedTask;

        operation.Summary = context.Description.HttpMethod == "POST"
            ? $"Legt eine neue {manifest.Label}-Übung an."
            : $"Aktualisiert eine {manifest.Label}-Übung.";
        return Task.CompletedTask;
    });

    // Last on purpose: it rewrites the prose every transformer above (and the XML doc generator) produced,
    // so it must see their final text (B-147, B-138). ContractDocumentTests holds the result.
    o.AddDocumentTransformer((doc, _, _) =>
    {
        OpenApiProseNormalizer.Apply(doc);
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// B-730: resolve the configured zone now - a host without the zone data must fail at startup with a message naming the
// setting, not with a 500 on the child's first answer.
app.Services.GetRequiredService<LearningDay>();

// B-119: behind Azure App Service's front-end, the connection Kestrel sees is the loopback hop from
// IIS/ANCM, not the real client - every user would share one rate-limiter partition (Program.cs below,
// policy "login"). Default options only honor the header from KnownNetworks (loopback), which is exactly
// what that hop is; a request from anywhere else keeps its own RemoteIpAddress, so this cannot become a
// spoofing vector for a client that isn't already local. Must run before anything that reads the
// connection address - first middleware in the pipeline.
// B-125: the same hop also hides that the client spoke HTTPS - the front end terminates TLS. Without the
// scheme, every absolute URL built from Request.Scheme (each CreatedAtAction's Location header, the
// documented server URL) would say http:// and send a client back down from HTTPS. XForwardedHost is
// deliberately NOT honored: it is a known poisoning vector and no link here is built from a configured
// host name.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
});

// Unhandled exceptions → problem+json (500); empty error responses (e.g. 404/403/401) likewise.
app.UseExceptionHandler();
app.UseStatusCodePages();

// Single-host deploy: the same app serves the built React PWA (frontend/dist → wwwroot) and serves /api/*
// same-origin. Static assets are public, hence before authentication.
// Locally wwwroot is empty (the frontend runs through Vite :5173 with an /api proxy) → nothing happens here.
app.UseDefaultFiles();
app.UseStaticFiles();

// Serve uploaded images from their OWN folder - deliberately not from wwwroot: the deploy copies the built
// frontend there, and a redeploy would delete the family's images with it. Public like the other static
// assets (the URLs are unguessable enough and appear in the cards anyway).
{
    var media = app.Services.GetRequiredService<MediaOptions>();
    // Through the interface, not by casting to the local storage: a storage that serves its files itself
    // (blob storage) returns no provider - the middleware then quietly drops out instead of blowing up
    // startup with an InvalidCastException.
    if (app.Services.GetRequiredService<IMediaStorage>().CreateContentProvider() is { } mediaFiles)
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = mediaFiles,
            RequestPath = media.PublicPath.TrimEnd('/'),
        });
}

// The tower game as a web build (Godot Web export, dropped next to the API by scripts/heimnetz.ps1): playable and
// installable as a PWA at /turm/, which is the way onto phones whose Family Link forbids installing an APK. Absent
// folder = nothing mapped. .pck (the game data) has no registered mime type, so unknown extensions are served too.
{
    var webGame = Path.Combine(AppContext.BaseDirectory, "turm");
    if (Directory.Exists(webGame))
    {
        var files = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(webGame);
        app.UseStaticFiles(new StaticFileOptions { FileProvider = files, RequestPath = "/turm", ServeUnknownFileTypes = true });
        // The folder itself, answered by hand: UseDefaultFiles with its own provider did not rewrite /turm/ (the request
        // fell through to the SPA), and a MapGet is an ambiguous match with the SPA fallback. Without the slash the
        // page's relative asset URLs would resolve against the site root, hence the redirect.
        app.Use(async (ctx, next) =>
        {
            if (ctx.Request.Path.Equals("/turm", StringComparison.OrdinalIgnoreCase))
                ctx.Response.Redirect("/turm/");
            else if (ctx.Request.Path.Equals("/turm/", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.ContentType = "text/html";
                await ctx.Response.SendFileAsync(Path.Combine(webGame, "index.html"));
            }
            else
                await next();
        });
    }
}

// One summary line per request (method, path, status, duration) instead of the noisy framework defaults;
// enriched with identity/traceId so that a 4xx/5xx can be attributed immediately.
app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diag, http) =>
    {
        diag.Set("TraceId", System.Diagnostics.Activity.Current?.Id ?? http.TraceIdentifier);
        if (http.User.FindFirst("fid")?.Value is { } fid) diag.Set("Fid", fid);
        if (http.User.FindFirst("cid")?.Value is { } cid) diag.Set("Cid", cid);
        if (http.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value is { } role) diag.Set("Role", role);
    };
    // This middleware sits INSIDE UseExceptionHandler, so it still sees the abort as an exception - without
    // this step it logged it at Error even though the handler clears it up as a 499 afterwards. A user who
    // navigated away should not fill the error list.
    options.GetLevel = (http, _, ex) =>
        ex is OperationCanceledException && http.RequestAborted.IsCancellationRequested
            ? Serilog.Events.LogEventLevel.Debug
            : ex is not null || http.Response.StatusCode >= StatusCodes.Status500InternalServerError
                ? Serilog.Events.LogEventLevel.Error
                : Serilog.Events.LogEventLevel.Information;
});

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PuglingDbContext>();
    // SQLite creates the DB file itself, but not its directory. In hosting (e.g. Azure App Service) the DB
    // deliberately sits outside the deploy directory (Data Source=/home/data/…) so that it survives
    // deployments - the folder must exist before Migrate. Locally a no-op.
    var dataSource = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(
        db.Database.GetConnectionString()).DataSource;
    if (Path.GetDirectoryName(Path.GetFullPath(dataSource)) is { Length: > 0 } dbDir)
        Directory.CreateDirectory(dbDir);
    // The migration chain was folded into a single `InitialCreate` (legacy data was explicitly expendable). A
    // DB still carrying entries of the *old* chain therefore has a complete schema but none of the known
    // migrations - `Migrate()` would want to apply the InitialCreate and fail with `table "Adults" already
    // exists`. That message points at nothing, so it is caught here and replaced by one an action follows from.
    if (await db.Database.CanConnectAsync())
    {
        var known = db.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
        if (applied.Count > 0 && applied.TrueForAll(m => !known.Contains(m)))
            throw new InvalidOperationException(
                $"Die Datenbank '{dataSource}' stammt aus der alten Migrationskette "
                + $"({applied.Count} angewandte, davon keine bekannt – z. B. '{applied[0]}'). "
                + "Die Kette wurde zu einer InitialCreate zusammengefaltet. Zeige den ConnectionString "
                + "auf eine neue Datei oder lösche die vorhandene – ein Upgrade-Pfad existiert bewusst nicht.");
    }
    // `await` throughout: top-level statements may do that, and a blocking `GetAwaiter().GetResult()` at
    // startup is exactly the pattern that produces deadlocks elsewhere.
    await db.Database.MigrateAsync(); // applies pending EF migrations (the schema upgrade path)

    // The seed is demo/development data and therefore runs by default in development only - but overridable
    // through a setting, because the Azure instance runs in Production and needs the demo family there
    // (`Seed__Enabled=true`, see docs/db-struktur-umbau-plan.md). The former three "backfills" now sit inside
    // it: they were not a legacy-data path but seed follow-up - without them a fresh DB has people without a
    // login and vocabulary exercises without items.
    if (app.Configuration.GetValue("Seed:Enabled", app.Environment.IsDevelopment()))
    {
        await Seed.RunAsync(db,
            scope.ServiceProvider.GetRequiredService<ExerciseItemService>(),
            scope.ServiceProvider.GetRequiredService<AccountService>(),
            scope.ServiceProvider.GetRequiredService<InterestTagService>(),
            // Deliberately None: seeding at startup hangs on no request that could be aborted.
            CancellationToken.None);
        // B-1301: the browser tests' family with an enforced day plan - off unless the Playwright configuration switches it on.
        if (app.Configuration.GetValue("Seed:PlannerChild", false))
            await PlannerChildSeed.RunAsync(db,
                scope.ServiceProvider.GetRequiredService<AccountService>(),
                scope.ServiceProvider.GetRequiredService<ExerciseItemService>(),
                scope.ServiceProvider.GetRequiredService<LearningDay>(),
                scope.ServiceProvider.GetRequiredService<DailyPlanner>(),
                CancellationToken.None);
        // B-761: the browser tests' child with homework from school - off unless the Playwright configuration switches it on.
        if (app.Configuration.GetValue("Seed:SchoolHomeworkChild", false))
            await SchoolHomeworkSeed.RunAsync(db,
                scope.ServiceProvider.GetRequiredService<AccountService>(),
                scope.ServiceProvider.GetRequiredService<LearningDay>(),
                scope.ServiceProvider.GetRequiredService<TimeProvider>(),
                CancellationToken.None);
        // B-748: the browser tests' children with yesterday met and missed (and one test without a level, B-1851) - off unless the Playwright configuration switches it on.
        if (app.Configuration.GetValue("Seed:MorningGlance", false))
            await MorningGlanceSeed.RunAsync(db,
                scope.ServiceProvider.GetRequiredService<AccountService>(),
                scope.ServiceProvider.GetRequiredService<ExerciseItemService>(),
                scope.ServiceProvider.GetRequiredService<LearningDay>(),
                CancellationToken.None);
    }
}

// The OpenAPI document at /openapi/v1.json + Swagger UI at /swagger + Scalar UI at /scalar/v1
app.MapOpenApi();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/openapi/v1.json", "Pugling API v1");
    o.RoutePrefix = "swagger";
    // Keep the bearer token entered through "Authorize" in the browser (localStorage) so that a reload while
    // trying things out does not immediately force authorizing again.
    o.EnablePersistAuthorization();
});
app.MapScalarApiReference(options =>
{
    options
        .WithTitle("Pugling API v1")
        .AddPreferredSecuritySchemes("bearer")
        // As with Swagger: keep the entered authentication across reloads.
        .EnablePersistentAuthentication();
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
// After authentication: lift identity (fid/cid/role) + traceId into the log context so that every log line
// from controllers/services (the points entries above all) carries them.
app.UseMiddleware<RequestLogContextMiddleware>();
// The health endpoint is deliberately anonymous (no [Authorize]) - for load balancers/monitoring.
app.MapHealthChecks("/health");
// The Android build of the tower game, dropped next to the published API by scripts/heimnetz.ps1. Anonymous on
// purpose (the phone's browser downloads it before anyone is signed in) and not under api/ (no versioned contract:
// it is a file, not a resource). 404 when the file is absent, which the frontend uses to hide its install button.
// Only the APK mime type makes Android offer to install the download instead of just storing it.
{
    var apkPath = Path.Combine(AppContext.BaseDirectory, "downloads", "pugling-tower.apk");
    app.MapMethods("/download/pugling-tower.apk", ["GET", "HEAD"], () =>
        File.Exists(apkPath)
            ? Results.File(new FileInfo(apkPath).OpenRead(), "application/vnd.android.package-archive", "pugling-tower.apk")
            : Results.NotFound()).AllowAnonymous()
        .WithSummary("Downloads the tower game Android package; 404 when no package is deployed.");
}
app.MapControllers();
// Client-side routing: let every path not served by /api, /swagger, /health etc. fall back to the SPA, so
// that direct calls to /sohn, /vater and so on load index.html (React Router takes over). Only applies if
// wwwroot/index.html exists (the prod build) - locally a 404, which does not matter.
// An unknown API path is a 404 problem, never the SPA: answered with index.html and 200, a frontend that is newer
// than the API (a stale published build) fails on parsing HTML as JSON instead of saying what is missing. A known path
// with the wrong method still gets the router's own 405: its method policy answers before any fallback is considered.
app.MapFallback("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html");
app.Run();

/// <summary>Made visible for integration tests (WebApplicationFactory&lt;Program&gt;).</summary>
public partial class Program;
