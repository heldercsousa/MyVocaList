namespace MyVocaList.Domain.ReadModels;

/// <summary>The outcome of a promotion attempt on the queue.</summary>
public enum PromotionOutcome { Promoted, NeedsReadyDecision, NothingToPromote, NothingToMove, Blocked }

/// <summary>Result of promoting the next singer (REQ-QUEUE-30).</summary>
public sealed record PromotionResult(PromotionOutcome Outcome, int? PromotedEntryId, int? CandidateEntryId, string? Message);
