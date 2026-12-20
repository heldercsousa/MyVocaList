namespace MyVocaList.Domain.ReadModels;

/// <summary>Read model of one queue entry row.</summary>
public sealed record QueueEntryView(int EntryId, int PersonId, string PersonName, int Round, int Position,
    bool IsReady, int? SongId, string? SongTitle, string? ArtistName, DateTime? PerformanceStartTime, TimeSpan? Duration,
    int PausedSeconds = 0);
