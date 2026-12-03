namespace Pugling.Contracts;

/// <summary>Where a timetable entry came from; a further import way (a file, B-1446) adds its own value.</summary>
public enum TimetableSource
{
    /// <summary>Entered by a supervisor.</summary>
    Manual,
    /// <summary>Taken over from the school's WebUntis (B-1445).</summary>
    WebUntis,
}
