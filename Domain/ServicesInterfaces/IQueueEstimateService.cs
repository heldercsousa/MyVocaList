using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Computes the estimated completion time of the queue.</summary>
public interface IQueueEstimateService
{
    /// <summary>Returns the estimate, or null when a placeholder must be shown.</summary>
    DateTime? GetEstimate(EstimateInput input, DateTime now);
}
