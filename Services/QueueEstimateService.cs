using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Domain.ServicesInterfaces;

namespace MyVocaList.Services;

/// <inheritdoc />
public sealed class QueueEstimateService : IQueueEstimateService
{
    private const int MinDoneForEstimate = 5;

    /// <inheritdoc />
    public DateTime? GetEstimate(EstimateInput input, DateTime now)
    {
        if (input.DoneDurationSeconds.Count < MinDoneForEstimate)
        {
            return null;
        }

        var remainingEntries = input.WaitingCount + (input.IsSinging ? 1 : 0);
        if (remainingEntries == 0)
        {
            return null;
        }

        // While Paused the open pause is frozen by substituting PausedAt for now.
        var effectiveNow = input.Status == EventStatus.Paused && input.PausedAt is { } pausedAt ? pausedAt : now;

        var elapsedSeconds = 0.0;
        if (input.IsSinging && input.SingingStart is { } start)
        {
            elapsedSeconds = Math.Max(0, (effectiveNow - start).TotalSeconds - input.SingingPausedSeconds);
        }

        var average = input.DoneDurationSeconds.Average();
        var estimate = effectiveNow.AddSeconds(remainingEntries * average - elapsedSeconds);
        return estimate < effectiveNow ? effectiveNow : estimate;
    }
}
