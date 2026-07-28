using SonicEdge.ViewModels;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SonicEdge.Gaming.Models;
using SonicEdge.Gaming.Services;

namespace SonicEdge.Gaming;

public class GamerModeViewModel : INotifyPropertyChanged
{
    private static readonly Brush ImprovedBrush = new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x50));
    private static readonly Brush WorseBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x6B));
    private static readonly Brush NeutralBrush = new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x94));

    private readonly BackupService _backupService = new();
    private readonly RestorePointService _restorePointService = new();
    private readonly ResourceMonitorService _resourceMonitor = new();
    private readonly DispatcherTimer _resourceTimer;
    private readonly StringBuilder _logBuilder = new();

    public ObservableCollection<TweakState> Tweaks { get; }

    /// <summary>Tweaks grouped by category for the UI.</summary>
    public ICollectionView TweaksView { get; }

    public ICommand ApplyCommand { get; }
    public ICommand RevertCommand { get; }

    public GamerModeViewModel()
    {
        Tweaks = new ObservableCollection<TweakState>
        {
            // Gaming performance
            new(new PowerPlanTweak(), isChecked: true),
            new(new GameSchedulingTweak(), isChecked: true),
            new(new GameDvrTweak(), isChecked: true),
            new(new VisualEffectsTweak(), isChecked: true),
            new(new BackgroundAppsTweak(), isChecked: true),
            new(new NetworkLatencyTweak(), isChecked: true),

            // Windows extras with no downside — on by default.
            new(new WidgetsTweak(), isChecked: true),
            new(new BingSearchTweak(), isChecked: true),
            new(new ContentSuggestionsTweak(), isChecked: true),
            new(new CopilotTweak(), isChecked: true),
            new(new EdgePreloadTweak(), isChecked: true),
            new(new CompatAppraiserTweak(), isChecked: true),
            new(new DeliveryOptimizationTweak(), isChecked: true),
            new(new TransparencyTweak(), isChecked: true),
            new(new UpdateAutoRestartTweak(), isChecked: true),

            // Mild trade-offs — off by default, user opts in.
            new(new SysMainTweak(), isChecked: false),
            new(new SearchIndexingTweak(), isChecked: false),
            new(new TelemetryTweak(), isChecked: false),
            new(new ErrorReportingTweak(), isChecked: false),
            new(new NotificationToastsTweak(), isChecked: false),
            new(new OneDriveAutostartTweak(), isChecked: false),
            new(new HibernationTweak(), isChecked: false),
            new(new MapsBrokerTweak(), isChecked: false),
            new(new PhoneServiceTweak(), isChecked: false),
            new(new TouchKeyboardTweak(), isChecked: false),

            // Advanced security trade-off: off by default, needs explicit confirmation.
            new(new MemoryIntegrityTweak(), isChecked: false),
        };

        TweaksView = CollectionViewSource.GetDefaultView(Tweaks);
        TweaksView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(TweakState.Category)));
        TweaksView.Filter = item =>
        {
            if (string.IsNullOrWhiteSpace(FilterText) || item is not TweakState state)
            {
                return true;
            }
            return state.Name.Contains(FilterText, StringComparison.OrdinalIgnoreCase)
                || state.Description.Contains(FilterText, StringComparison.OrdinalIgnoreCase);
        };

        ApplyCommand = new RelayCommand(async () => await ApplyAsync(), () => !IsBusy);
        RevertCommand = new RelayCommand(async () => await RevertAsync(), () => !IsBusy);

        Baseline = _resourceMonitor.LoadBaseline();

        _resourceTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _resourceTimer.Tick += (_, _) =>
        {
            Current = _resourceMonitor.Sample();
            UpdateDeltas();
        };
        _resourceTimer.Start();
        Current = _resourceMonitor.Sample();

        Log("Gamer Mode started (running as Administrator).");
        _ = RefreshStatusesAsync();
    }

    private ResourceSnapshot? _baseline;
    public ResourceSnapshot? Baseline
    {
        get => _baseline;
        private set
        {
            _baseline = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasBaseline));
        }
    }

    public bool HasBaseline => Baseline is not null;

    private ResourceSnapshot? _current;
    public ResourceSnapshot? Current
    {
        get => _current;
        private set
        {
            _current = value;
            OnPropertyChanged();
        }
    }

    private string _cpuDeltaText = string.Empty;
    public string CpuDeltaText { get => _cpuDeltaText; private set { _cpuDeltaText = value; OnPropertyChanged(); } }

    private Brush _cpuDeltaBrush = NeutralBrush;
    public Brush CpuDeltaBrush { get => _cpuDeltaBrush; private set { _cpuDeltaBrush = value; OnPropertyChanged(); } }

    private string _ramDeltaText = string.Empty;
    public string RamDeltaText { get => _ramDeltaText; private set { _ramDeltaText = value; OnPropertyChanged(); } }

    private Brush _ramDeltaBrush = NeutralBrush;
    public Brush RamDeltaBrush { get => _ramDeltaBrush; private set { _ramDeltaBrush = value; OnPropertyChanged(); } }

    private string _processDeltaText = string.Empty;
    public string ProcessDeltaText { get => _processDeltaText; private set { _processDeltaText = value; OnPropertyChanged(); } }

    private Brush _processDeltaBrush = NeutralBrush;
    public Brush ProcessDeltaBrush { get => _processDeltaBrush; private set { _processDeltaBrush = value; OnPropertyChanged(); } }

    /// <summary>Recomputes the change-vs-baseline labels. Lower usage = green.</summary>
    private void UpdateDeltas()
    {
        if (Baseline is null || Current is null)
        {
            CpuDeltaText = RamDeltaText = ProcessDeltaText = string.Empty;
            return;
        }

        if (Baseline.CpuPercent is double beforeCpu && Current.CpuPercent is double nowCpu)
        {
            (CpuDeltaText, CpuDeltaBrush) = FormatDelta(nowCpu - beforeCpu, 1.0, "0.# pts");
        }
        else
        {
            CpuDeltaText = string.Empty;
        }

        (RamDeltaText, RamDeltaBrush) = FormatDelta(Current.RamUsedGb - Baseline.RamUsedGb, 0.05, "0.0 GB");

        if (Baseline.ProcessCount > 0 && Current.ProcessCount > 0)
        {
            (ProcessDeltaText, ProcessDeltaBrush) = FormatDelta(Current.ProcessCount - Baseline.ProcessCount, 0.5, "0");
        }
        else
        {
            ProcessDeltaText = string.Empty;
        }
    }

    private static (string Text, Brush Brush) FormatDelta(double delta, double deadband, string format)
    {
        if (Math.Abs(delta) < deadband)
        {
            return ("• unchanged", NeutralBrush);
        }
        var arrow = delta < 0 ? "▼" : "▲";
        var brush = delta < 0 ? ImprovedBrush : WorseBrush;
        return ($"{arrow} {Math.Abs(delta).ToString(format)}", brush);
    }

    private string _filterText = string.Empty;
    public string FilterText
    {
        get => _filterText;
        set
        {
            _filterText = value;
            OnPropertyChanged();
            TweaksView.Refresh();
        }
    }

    public string AppliedSummary
    {
        get
        {
            var applied = Tweaks.Count(t => t.IsApplied);
            return $"{applied} of {Tweaks.Count} applied";
        }
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (_isBusy != value)
            {
                _isBusy = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    private string _logText = string.Empty;
    public string LogText
    {
        get => _logText;
        private set
        {
            _logText = value;
            OnPropertyChanged();
        }
    }

    private async Task ApplyAsync()
    {
        // Confirm the risky Memory Integrity tweak on the UI thread before doing anything.
        var memoryIntegrity = Tweaks.FirstOrDefault(t => t.IsRisky && t.IsChecked);
        if (memoryIntegrity is not null)
        {
            var answer = MessageBox.Show(
                "Disable Memory Integrity (VBS/HVCI)?\n\n" +
                "This turns off a real Windows security protection in exchange for a small performance gain.\n\n" +
                "• It can trip strict anti-cheat systems (Riot Vanguard, some EAC titles).\n" +
                "• A reboot is required for the change to take effect.\n\n" +
                "Do you want to include this tweak?",
                "Gamer Mode — security trade-off",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            if (answer != MessageBoxResult.Yes)
            {
                memoryIntegrity.IsChecked = false;
                Log($"'{memoryIntegrity.Name}' skipped — not confirmed by user.");
            }
        }

        var selected = Tweaks.Where(t => t.IsChecked).ToList();
        if (selected.Count == 0)
        {
            Log("Nothing to apply — no tweaks are checked.");
            return;
        }

        // First Apply: freeze the current live reading as the "before" baseline.
        if (Baseline is null && Current is not null)
        {
            Baseline = Current;
            _resourceMonitor.SaveBaseline(Baseline, Log);
            Log($"Resource baseline captured: CPU {Baseline.CpuText}, RAM {Baseline.RamText}, {Baseline.ProcessText} processes.");
        }

        IsBusy = true;
        try
        {
            await Task.Run(() =>
            {
                var allTweaks = Tweaks.Select(t => t.Tweak).ToList();

                // Safety net, before the first change is ever made.
                if (!_backupService.BackupExists)
                {
                    _restorePointService.TryCreateRestorePoint("Gamer Mode — before tweaks", Log);
                }
                if (!_backupService.EnsureBackup(allTweaks, Log))
                {
                    Log("Apply cancelled: no baseline backup could be written, so changes would not be revertible.");
                    return;
                }

                Log($"Applying {selected.Count} tweak(s)...");
                foreach (var state in selected)
                {
                    try
                    {
                        state.Tweak.Apply(Log);
                    }
                    catch (Exception ex)
                    {
                        Log($"'{state.Name}' failed unexpectedly — {ex.Message}. Continuing with remaining tweaks.");
                    }
                }
                Log("Apply finished.");
            });
        }
        finally
        {
            await RefreshStatusesAsync();
            IsBusy = false;
        }
    }

    private async Task RevertAsync()
    {
        IsBusy = true;
        try
        {
            await Task.Run(() =>
            {
                var backup = _backupService.Load(Log);
                if (backup is null)
                {
                    Log("Nothing to revert — no baseline backup found (Apply has never completed on this machine).");
                    return;
                }

                Log("Reverting ALL tweaks to the original baseline...");
                foreach (var state in Tweaks)
                {
                    try
                    {
                        var originalValues = backup.GetValueOrDefault(state.Tweak.Id)
                                             ?? new Dictionary<string, string?>();
                        state.Tweak.Revert(originalValues, Log);
                    }
                    catch (Exception ex)
                    {
                        Log($"'{state.Name}' failed to revert unexpectedly — {ex.Message}. Continuing with remaining tweaks.");
                    }
                }
                Log("Revert finished. The baseline backup is kept for future use.");
            });
        }
        finally
        {
            await RefreshStatusesAsync();
            IsBusy = false;
        }
    }

    private async Task RefreshStatusesAsync()
    {
        var results = await Task.Run(() =>
            Tweaks.Select(t =>
            {
                try
                {
                    return t.Tweak.IsApplied();
                }
                catch
                {
                    return false;
                }
            }).ToList());

        for (var i = 0; i < Tweaks.Count; i++)
        {
            Tweaks[i].IsApplied = results[i];
        }
        OnPropertyChanged(nameof(AppliedSummary));
    }

    private void Log(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        void Append()
        {
            _logBuilder.AppendLine(line);
            LogText = _logBuilder.ToString();
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            Append();
        }
        else
        {
            dispatcher.Invoke(Append);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
