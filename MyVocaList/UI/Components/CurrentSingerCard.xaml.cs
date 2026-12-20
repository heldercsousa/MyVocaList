using System.Windows.Input;

namespace MyVocaList.UI.Components;

/// <summary>Now Singing card: singer, song and timer, with Finish, Absent and Change song actions (REQ-QUEUE-12).</summary>
public partial class CurrentSingerCard : ContentView
{
    public static readonly BindableProperty SingerNameProperty =
        BindableProperty.Create(nameof(SingerName), typeof(string), typeof(CurrentSingerCard), string.Empty);

    public static readonly BindableProperty SongTextProperty =
        BindableProperty.Create(nameof(SongText), typeof(string), typeof(CurrentSingerCard), "No song");

    public static readonly BindableProperty TimerTextProperty =
        BindableProperty.Create(nameof(TimerText), typeof(string), typeof(CurrentSingerCard), string.Empty);

    public static readonly BindableProperty IsEmptyProperty =
        BindableProperty.Create(nameof(IsEmpty), typeof(bool), typeof(CurrentSingerCard), true,
            propertyChanged: (b, _, _) => ((CurrentSingerCard)b).OnIsEmptyChanged());

    public static readonly BindableProperty IsNotEmptyProperty =
        BindableProperty.Create(nameof(IsNotEmpty), typeof(bool), typeof(CurrentSingerCard), false);

    public static readonly BindableProperty FinishCommandProperty =
        BindableProperty.Create(nameof(FinishCommand), typeof(ICommand), typeof(CurrentSingerCard));

    public static readonly BindableProperty AbsentCommandProperty =
        BindableProperty.Create(nameof(AbsentCommand), typeof(ICommand), typeof(CurrentSingerCard));

    public static readonly BindableProperty ChangeSongCommandProperty =
        BindableProperty.Create(nameof(ChangeSongCommand), typeof(ICommand), typeof(CurrentSingerCard));

    public static readonly BindableProperty OpenCommandProperty =
        BindableProperty.Create(nameof(OpenCommand), typeof(ICommand), typeof(CurrentSingerCard));

    public CurrentSingerCard()
    {
        InitializeComponent();
        OnIsEmptyChanged();
    }

    public string SingerName { get => (string)GetValue(SingerNameProperty); set => SetValue(SingerNameProperty, value); }
    public string SongText { get => (string)GetValue(SongTextProperty); set => SetValue(SongTextProperty, value); }
    public string TimerText { get => (string)GetValue(TimerTextProperty); set => SetValue(TimerTextProperty, value); }
    public bool IsEmpty { get => (bool)GetValue(IsEmptyProperty); set => SetValue(IsEmptyProperty, value); }

    /// <summary>Inverse of <see cref="IsEmpty"/>; kept in sync so XAML needs no converter.</summary>
    public bool IsNotEmpty => (bool)GetValue(IsNotEmptyProperty);

    public ICommand FinishCommand { get => (ICommand)GetValue(FinishCommandProperty); set => SetValue(FinishCommandProperty, value); }
    public ICommand AbsentCommand { get => (ICommand)GetValue(AbsentCommandProperty); set => SetValue(AbsentCommandProperty, value); }
    public ICommand ChangeSongCommand { get => (ICommand)GetValue(ChangeSongCommandProperty); set => SetValue(ChangeSongCommandProperty, value); }
    public ICommand OpenCommand { get => (ICommand)GetValue(OpenCommandProperty); set => SetValue(OpenCommandProperty, value); }

    private void OnIsEmptyChanged() => SetValue(IsNotEmptyProperty, !IsEmpty);
}
