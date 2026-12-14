namespace Pugling.Contracts;

/// <summary>Who made a tagging (for traceability in the dashboard).</summary>
public enum TaggedBy
{
    /// <summary>The supervisor tagged it.</summary>
    Vater = 0,
    /// <summary>The student tagged it themselves (e.g. "this came up in the test").</summary>
    Sohn = 1,
}

/// <summary>Status of a class test in its lifecycle.</summary>
public enum KlassenarbeitStatus
{
    /// <summary>Planned / still upcoming.</summary>
    Planned = 0,
    /// <summary>Written (grade may be added later).</summary>
    Written = 1,
    /// <summary>Cancelled / called off.</summary>
    Cancelled = 2,
}

/// <summary>What kind of mistake the teacher marked in a corrected class test (B-3203).</summary>
public enum KlassenarbeitFehlerArt
{
    /// <summary>Spelling, accents, grammar endings - the form was wrong.</summary>
    Spelling = 0,
    /// <summary>The content was wrong or missing.</summary>
    Content = 1,
    /// <summary>Anything else (task misread, ran out of time, …).</summary>
    Other = 2,
}
