namespace MyVocaList.Domain.ReadModels;

/// <summary>Read model of one queue entry row.</summary>
public sealed record QueueEntryView(int EntryId, int PersonId, string PersonName, int Round, int Position,
    bool IsReady, int? SongId, string? SongTitle, string? ArtistName, DateTime? PerformanceStartTime, TimeSpan? Duration,
    int PausedSeconds = 0)
{
    /// <summary>1-based number shown on Waiting rows; <see cref="Position"/> stays 0-based.</summary>
    public int DisplayPosition => Position + 1;
}
