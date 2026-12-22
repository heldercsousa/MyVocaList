using MyVocaList.Contracts.Models;
using MyVocaList.Domain.Entity;
using MyVocaList.UI.Models;

namespace MyVocaList.UI.ViewModels;

/// <summary>
/// State and handlers of the Add-singer sheet (REQ-QUEUE-25, 26, 27, 27a, 46). The host calls <see cref="Open"/>,
/// binds <see cref="IsOpen"/> to the sheet and refreshes the queue on <see cref="SingerAdded"/>.
/// </summary>
public partial class AddSingerSheetViewModel : ViewModelBase
{
    /// <summary>Maximum matches shown (REQ-QUEUE-25).</summary>
    public const int MaxMatches = 20;

    private readonly IPersonService _personService;
    private readonly IQueueService _queueService;
    private int _eventId;

    public AddSingerSheetViewModel(IPersonService personService, IQueueService queueService)
    {
        _personService = personService;
        _queueService = queueService;
        OptionSource = new MenuOptionSource(SearchAsync);
    }

    /// <summary>Raised after a singer was appended and the sheet closed; the host refreshes the queue.</summary>
    public event EventHandler? SingerAdded;

    /// <summary>Service message for a person already Waiting or Singing (REQ-QUEUE-27a); mirrors the service text.</summary>
    public const string AlreadyInQueueMessage = QueueService.AlreadyInQueueMessage;

    /// <summary>Raised after the sheet closed because the person is already queued; carries the message for the host's feedback line (REQ-QUEUE-27a).</summary>
    public event EventHandler<string>? AlreadyInQueue;

    /// <summary>Person matches for the typed text, for the <c>AutocompleteField</c>.</summary>
    public IMenuOptionSource OptionSource { get; }

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private string _typedName = string.Empty;
    [ObservableProperty] private string _message = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AddTypedNameText))]
    private bool _offersAddTypedName;

    /// <summary>Label of the "Add &lt;typed name&gt;" action (REQ-QUEUE-27).</summary>
    public string AddTypedNameText => $"Add {TypedName.Trim()}";

    /// <summary>Picks an existing person (REQ-QUEUE-26). Parameter: the picked <see cref="AutocompleteSuggestion"/>.</summary>
    public IAsyncRelayCommand<AutocompleteSuggestion?> SelectCommand => field ??= new AsyncRelayCommand<AutocompleteSuggestion?>(SelectAsync);

    /// <summary>Creates the typed person and appends their entry (REQ-QUEUE-27).</summary>
    public IAsyncRelayCommand AddTypedNameCommand => field ??= new AsyncRelayCommand(AddTypedNameAsync);

    /// <summary>Cancel, Back and tap outside.</summary>
    public IRelayCommand CloseCommand => field ??= new RelayCommand(() => IsOpen = false);

    /// <summary>Resets the sheet for <paramref name="eventId"/> and opens it.</summary>
    public void Open(int eventId)
    {
        _eventId = eventId;
        TypedName = string.Empty;
        Message = string.Empty;
        OffersAddTypedName = false;
        IsOpen = true;
    }

    partial void OnTypedNameChanged(string value)
    {
        OffersAddTypedName = false;
        OnPropertyChanged(nameof(AddTypedNameText));
    }

    private async Task<IReadOnlyList<AutocompleteSuggestion>> SearchAsync(string query, CancellationToken ct)
    {
        var trimmed = query?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            OffersAddTypedName = false;
            return [];
        }

        var persons = await Task.Run(() => _personService.SearchPersonsAsync(trimmed, MaxMatches, ct), ct);
        ct.ThrowIfCancellationRequested();
        var matches = persons.Select(p => new AutocompleteSuggestion(p.FullName, p.GetDisplayIdentifier(), p)).ToList();
        OffersAddTypedName = matches.Count == 0;
        return matches;
    }

    private async Task SelectAsync(AutocompleteSuggestion? suggestion)
    {
        if (suggestion?.Data is not Person person) return;
        var (success, message, _) = await _queueService.AddSingerAsync(_eventId, person.Id);
        Complete(success, message);
    }

    private async Task AddTypedNameAsync()
    {
        var (success, message, _) = await _queueService.AddNewSingerAsync(_eventId, TypedName.Trim());
        Complete(success, message);
    }

    private void Complete(bool success, string message)
    {
        if (!success && message == AlreadyInQueueMessage)
        {
            Message = string.Empty;
            IsOpen = false;
            AlreadyInQueue?.Invoke(this, message);
            return;
        }

        if (!success)
        {
            Message = message;
            return;
        }

        Message = string.Empty;
        IsOpen = false;
        SingerAdded?.Invoke(this, EventArgs.Empty);
    }
}
