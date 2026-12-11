namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>A form that can lose typed data when it is left, so leaving it is asked about first.</summary>
public interface IUnsavedChangesForm
{
    /// <summary>True when a user-editable value differs from what the form was loaded with.</summary>
    bool HasUnsavedChanges { get; }

    /// <summary>Asks the user whether to discard the changes. True = leave, false = keep editing.</summary>
    Task<bool> ConfirmLeaveAsync();
}
