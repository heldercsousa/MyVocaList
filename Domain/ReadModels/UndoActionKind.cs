namespace MyVocaList.Domain.ReadModels;

/// <summary>Kind of queue action captured in the one-step undo unit.</summary>
public enum UndoActionKind { Finish, Absent, Move, Remove, Add }
