namespace Pugling.Contracts;

/// <summary>Where a timetable entry came from; a further import way (a file, B-1446) adds its own value.</summary>
public enum TimetableSource
{
    /// <summary>Entered by a supervisor.</summary>
    Manual,
    /// <summary>Taken over from the school's WebUntis (B-1445).</summary>
    WebUntis,
    /// <summary>Read from an iCalendar file the supervisor uploaded (B-1446).</summary>
    File,
}

/// <summary>Where the topic of a lesson in the preview of tomorrow comes from (B-1447).</summary>
public enum DayPreviewTopicSource
{
    /// <summary>No topic: neither the school nor a book names one.</summary>
    None,
    /// <summary>The school's own lesson text (WebUntis, B-1445).</summary>
    School,
    /// <summary>The current unit of the child's book in the subject, kept by hand.</summary>
    Unit,
}
