using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeTracker.Core;
using TimeTracker.Core.Models;
using TimeTracker.Core.Services;

namespace TimeTracker.App.ViewModels;

/// <summary>
/// Timer mode: Start / Pause / Resume / Stop. Stopping saves the session
/// immediately and reveals an inline notes prompt (no modal dialogs).
/// </summary>
public sealed partial class TimerViewModel : PageViewModel
{
    private readonly TimerService _timer;
    private readonly TimeTrackingService _tracking;
    private readonly DispatcherTimer _ticker;

    private WorkSession? _lastSaved;

    public override string Title => "Timer";
    public override string Icon => Icons.Stopwatch;

    public TimerViewModel(TimerService timer, TimeTrackingService tracking)
    {
        _timer = timer;
        _tracking = tracking;
        _ticker = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _ticker.Tick += (_, _) => OnPropertyChanged(nameof(ElapsedText));
        _timer.StateChanged += (_, _) => SyncState();
        SyncState();
    }

    [ObservableProperty] private string _stateText = "Ready";
    [ObservableProperty] private string _primaryLabel = "Start";
    [ObservableProperty] private string _primaryIcon = Icons.Play;
    [ObservableProperty] private bool _isActive;
    [ObservableProperty] private bool _isRunning;

    // Inline post-stop notes prompt
    [ObservableProperty] private bool _showNotesPrompt;
    [ObservableProperty] private string _notesInput = "";
    [ObservableProperty] private string _savedSummary = "";

    public string ElapsedText
    {
        get
        {
            var e = _timer.Elapsed;
            return $"{(int)e.TotalHours:00}:{e.Minutes:00}:{e.Seconds:00}";
        }
    }

    private void SyncState()
    {
        IsActive = _timer.IsActive;
        IsRunning = _timer.IsRunning;

        (StateText, PrimaryLabel, PrimaryIcon) = _timer.State switch
        {
            TimerState.Running => ("Recording", "Pause", Icons.Pause),
            TimerState.Paused => ("Paused", "Resume", Icons.Play),
            _ => ("Ready", "Start", Icons.Play),
        };

        if (_timer.IsRunning) _ticker.Start(); else _ticker.Stop();
        OnPropertyChanged(nameof(ElapsedText));
        StopCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void Primary()
    {
        // Starting a fresh run clears any lingering notes prompt.
        if (!_timer.IsActive) ShowNotesPrompt = false;
        _timer.Toggle();
    }

    private bool CanStop() => _timer.IsActive;

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop()
    {
        var session = _timer.Stop(); // resets timer to Idle
        if (session is null)
        {
            SavedSummary = "";
            ShowNotesPrompt = false;
            return;
        }

        _tracking.AddSession(session); // auto-saved immediately
        _lastSaved = session;
        SavedSummary = $"Saved {session.Start:HH:mm} – {session.End:HH:mm}  ·  {DateHelpers.Humanize(session.Duration)}";
        NotesInput = "";
        ShowNotesPrompt = true;
    }

    /// <summary>Attaches the typed note to the just-saved session and closes the prompt.</summary>
    [RelayCommand]
    private void SaveNotes()
    {
        if (_lastSaved is not null && !string.IsNullOrWhiteSpace(NotesInput))
        {
            _lastSaved.Notes = NotesInput.Trim();
            _tracking.UpdateSession(_lastSaved);
        }
        ShowNotesPrompt = false;
        _lastSaved = null;
    }

    [RelayCommand]
    private void DismissNotes()
    {
        ShowNotesPrompt = false;
        _lastSaved = null;
    }
}
