using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SonicEdge.Models;
using SonicEdge.Services;

namespace SonicEdge.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private static readonly Brush Success = new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x50));
    private static readonly Brush Danger = new SolidColorBrush(Color.FromRgb(0xFF, 0x5C, 0x5C));
    private static readonly Brush Faint = new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0xA8));

    /// <summary>Sentinel meaning "apply to every output" (no Device: scoping).</summary>
    public static readonly AudioDevice AllOutputs = new()
    {
        Id = "*ALL*",
        FriendlyName = "All outputs  (recommended)",
        ShortName = "*ALL*",
    };

    private readonly EqualizerApoService _apo = new();
    private readonly DispatcherTimer _debounce;
    private bool _loadingPreset;
    private string? _savedDeviceId;
    private string? _savedMicId;

    public MainViewModel()
    {
        // Fixed 10-band octave graphic EQ.
        double[] freqs = { 31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 };
        Bands = new ObservableCollection<EqBand>(freqs.Select(f => new EqBand(f)));
        foreach (var b in Bands) b.PropertyChanged += OnBandChanged;

        Presets = new ObservableCollection<Preset>(Preset.All);

        VoiceEffects = new ObservableCollection<VoiceEffectOption>(VoiceEffectOption.All);
        VoiceEffects[0].IsSelected = true;   // "Normal" by default
        SelectVoiceEffectCommand = new RelayCommand(SelectVoiceEffect);

        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        _debounce.Tick += (_, _) => { _debounce.Stop(); SaveSettings(); if (ApoInstalled) ApplyNow(); };

        LoadSavedSettings();

        ResetCommand = new RelayCommand(Reset);
        ApplyCommand = new RelayCommand(ApplyNow, () => ApoInstalled);
        OpenConfigCommand = new RelayCommand(() => _apo.OpenConfigFolder(), () => ApoInstalled);
        InstallApoCommand = new RelayCommand(() => _ = InstallEngineAsync(), () => !IsInstallingEngine);
        ManualDownloadCommand = new RelayCommand(() => EqualizerApoService.OpenDownloadPage());
        RefreshCommand = new RelayCommand(RefreshEnvironment);
        UpdateActionCommand = new RelayCommand(() => _ = UpdateActionAsync(), () => !_isCheckingUpdate);

        RefreshEnvironment();
    }

    // ---- Navigation ---------------------------------------------------------------
    private int _selectedTabIndex;
    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set
        {
            if (!Set(ref _selectedTabIndex, value)) return;
            OnPropertyChanged(nameof(IsEqTab));
            OnPropertyChanged(nameof(IsSpatialTab));
            OnPropertyChanged(nameof(IsMicTab));
            OnPropertyChanged(nameof(IsVoiceTab));
            OnPropertyChanged(nameof(IsGamerTab));
            OnPropertyChanged(nameof(IsSensorsTab));
            if (_selectedTabIndex == 5) Sensors.EnsureStarted();
        }
    }
    public bool IsEqTab => _selectedTabIndex == 0;
    public bool IsSpatialTab => _selectedTabIndex == 1;
    public bool IsMicTab => _selectedTabIndex == 2;
    public bool IsVoiceTab => _selectedTabIndex == 3;
    public bool IsGamerTab => _selectedTabIndex == 4;
    public bool IsSensorsTab => _selectedTabIndex == 5;

    /// <summary>The integrated gaming-tweak engine, surfaced as the Gamer Mode tab.</summary>
    public SonicEdge.Gaming.GamerModeViewModel GamerMode { get; } = new();

    /// <summary>Live CPU/GPU/motherboard temps and fan speeds (Fans &amp; Sensors tab).</summary>
    public SensorsViewModel Sensors { get; } = new();

    // ---- Collections & selections -------------------------------------------------
    public ObservableCollection<EqBand> Bands { get; }
    public ObservableCollection<Preset> Presets { get; }
    public ObservableCollection<AudioDevice> Devices { get; } = new();

    private AudioDevice? _selectedDevice;
    public AudioDevice? SelectedDevice
    {
        get => _selectedDevice;
        set { if (Set(ref _selectedDevice, value)) Schedule(); }
    }

    private Preset? _selectedPreset;
    public Preset? SelectedPreset
    {
        get => _selectedPreset;
        set { if (Set(ref _selectedPreset, value) && value is not null) LoadPreset(value); }
    }

    // ---- Toggles & sliders --------------------------------------------------------
    private bool _masterEnabled = true;
    public bool MasterEnabled
    {
        get => _masterEnabled;
        set { if (Set(ref _masterEnabled, value)) Schedule(); }
    }

    private double _preamp;
    public double Preamp
    {
        get => _preamp;
        set { if (Set(ref _preamp, Math.Round(value, 1))) { OnPropertyChanged(nameof(PreampText)); Schedule(); } }
    }
    public string PreampText => $"{(_preamp > 0 ? "+" : "")}{_preamp:0.#} dB";

    private bool _tamerEnabled = true;
    public bool TamerEnabled
    {
        get => _tamerEnabled;
        set { if (Set(ref _tamerEnabled, value)) { MarkCustom(); Schedule(); } }
    }

    private double _tamerIntensity = 55;
    public double TamerIntensity
    {
        get => _tamerIntensity;
        set { if (Set(ref _tamerIntensity, Math.Round(value))) { OnPropertyChanged(nameof(TamerText)); MarkCustom(); Schedule(); } }
    }
    public string TamerText => $"{_tamerIntensity:0}%";

    private bool _footstepBoost;
    public bool FootstepBoost
    {
        get => _footstepBoost;
        set { if (Set(ref _footstepBoost, value)) { MarkCustom(); Schedule(); } }
    }

    // ---- 3D / spatial audio -------------------------------------------------------
    private bool _spatialEnabled;
    public bool SpatialEnabled
    {
        get => _spatialEnabled;
        set { if (Set(ref _spatialEnabled, value)) { MarkCustom(); Schedule(); } }
    }

    private double _spatialWidth = 100;
    public double SpatialWidth
    {
        get => _spatialWidth;
        set { if (Set(ref _spatialWidth, Math.Round(value))) { OnPropertyChanged(nameof(SpatialWidthText)); MarkCustom(); Schedule(); } }
    }
    public string SpatialWidthText => _spatialWidth <= 1 ? "Mono" : $"{_spatialWidth:0}%";

    private double _crossfeed;
    public double Crossfeed
    {
        get => _crossfeed;
        set { if (Set(ref _crossfeed, Math.Round(value))) { OnPropertyChanged(nameof(CrossfeedText)); MarkCustom(); Schedule(); } }
    }
    public string CrossfeedText => _crossfeed < 1 ? "Off" : $"{_crossfeed:0}%";

    // ---- Microphone ---------------------------------------------------------------
    public ObservableCollection<AudioDevice> MicDevices { get; } = new();

    private AudioDevice? _selectedMic;
    public AudioDevice? SelectedMic
    {
        get => _selectedMic;
        set { if (Set(ref _selectedMic, value)) Schedule(); }
    }

    private bool _micEnabled;
    public bool MicEnabled
    {
        get => _micEnabled;
        set { if (Set(ref _micEnabled, value)) Schedule(); }
    }

    private double _micBoost;
    public double MicBoost
    {
        get => _micBoost;
        set { if (Set(ref _micBoost, Math.Round(value))) { OnPropertyChanged(nameof(MicBoostText)); Schedule(); } }
    }
    public string MicBoostText => $"+{_micBoost:0} dB";

    private bool _voiceClarity = true;
    public bool VoiceClarity
    {
        get => _voiceClarity;
        set { if (Set(ref _voiceClarity, value)) Schedule(); }
    }

    private bool _noiseSuppression;
    public bool NoiseSuppression
    {
        get => _noiseSuppression;
        set
        {
            if (!Set(ref _noiseSuppression, value)) return;
            if (value) EnableNoiseSuppression();
            else Schedule();
        }
    }

    private bool _isInstallingPlugin;
    public bool IsInstallingPlugin
    {
        get => _isInstallingPlugin;
        private set { if (Set(ref _isInstallingPlugin, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    /// <summary>Cached path to the RNNoise plugin once installed.</summary>
    private string? _pluginDllPath;

    // ---- Voice changer ------------------------------------------------------------
    public ObservableCollection<VoiceEffectOption> VoiceEffects { get; }

    private bool _voiceChangerEnabled;
    public bool VoiceChangerEnabled
    {
        get => _voiceChangerEnabled;
        set { if (Set(ref _voiceChangerEnabled, value)) Schedule(); }
    }

    private string _selectedVoiceKey = "off";

    public ICommand SelectVoiceEffectCommand { get; }

    private void SelectVoiceEffect(object? param)
    {
        if (param is not VoiceEffectOption chosen) return;
        foreach (var e in VoiceEffects) e.IsSelected = ReferenceEquals(e, chosen);
        _selectedVoiceKey = chosen.Key;
        Schedule();
    }

    // ---- Environment status -------------------------------------------------------
    private bool _apoInstalled;
    public bool ApoInstalled { get => _apoInstalled; private set => Set(ref _apoInstalled, value); }

    private string _apoStatusText = "Checking…";
    public string ApoStatusText { get => _apoStatusText; private set => Set(ref _apoStatusText, value); }

    private string _statusText = "";
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }

    private Brush _statusBrush = Faint;
    public Brush StatusBrush { get => _statusBrush; private set => Set(ref _statusBrush, value); }

    // ---- Commands -----------------------------------------------------------------
    public ICommand ResetCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand OpenConfigCommand { get; }
    public ICommand InstallApoCommand { get; }
    public ICommand ManualDownloadCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand UpdateActionCommand { get; }

    // ---- Updates ------------------------------------------------------------------
    public string VersionText => $"v{UpdateService.CurrentVersion}";

    private bool _isCheckingUpdate;
    private bool _updateAvailable;
    private string? _latestInstallerUrl;

    private string _updateButtonText = "Check for updates";
    public string UpdateButtonText { get => _updateButtonText; private set => Set(ref _updateButtonText, value); }

    private string _updateStatus = "";
    public string UpdateStatus { get => _updateStatus; private set => Set(ref _updateStatus, value); }

    private Brush _updateStatusBrush = Faint;
    public Brush UpdateStatusBrush { get => _updateStatusBrush; private set => Set(ref _updateStatusBrush, value); }

    private async Task UpdateActionAsync()
    {
        if (_isCheckingUpdate) return;
        if (_updateAvailable && _latestInstallerUrl is not null) { await InstallUpdateAsync(); return; }
        await CheckForUpdateAsync();
    }

    private async Task CheckForUpdateAsync()
    {
        _isCheckingUpdate = true;
        CommandManager.InvalidateRequerySuggested();
        SetUpdate("Checking for updates…", Faint);
        try
        {
            var info = await UpdateService.GetLatestAsync();
            if (info is null)
            {
                SetUpdate("No update found (or GitHub unreachable).", Faint);
            }
            else if (UpdateService.IsNewer(info) && info.InstallerUrl is not null)
            {
                _updateAvailable = true;
                _latestInstallerUrl = info.InstallerUrl;
                UpdateButtonText = $"Install {info.Tag}";
                SetUpdate($"Update available: {info.Tag}", Success);
            }
            else
            {
                SetUpdate("You're on the latest version.", Faint);
            }
        }
        finally
        {
            _isCheckingUpdate = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task InstallUpdateAsync()
    {
        if (_latestInstallerUrl is null) return;
        _isCheckingUpdate = true;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            var progress = new Progress<string>(s => SetUpdate(s, Faint));
            var error = await UpdateService.DownloadAndRunAsync(_latestInstallerUrl, progress);
            if (error is not null) { SetUpdate(error, Danger); return; }
            SetUpdate("Installer launched — closing SonicEdge…", Success);
            System.Windows.Application.Current?.Shutdown();
        }
        finally
        {
            _isCheckingUpdate = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void SetUpdate(string text, Brush brush)
    {
        UpdateStatus = text;
        UpdateStatusBrush = brush;
    }

    private bool _isInstallingEngine;
    public bool IsInstallingEngine
    {
        get => _isInstallingEngine;
        private set { if (Set(ref _isInstallingEngine, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    /// <summary>Raised whenever the response curve needs redrawing.</summary>
    public event Action? CurveChanged;

    public IReadOnlyList<(double Hz, double Db)> BuildCurve() => ResponseCurve.Compute(PlaybackSnapshot());

    // ---- Behavior -----------------------------------------------------------------
    private async Task InstallEngineAsync()
    {
        if (ApoInstalled || IsInstallingEngine) return;
        IsInstallingEngine = true;
        try
        {
            var progress = new Progress<string>(s => SetStatus(s, Faint));
            var error = await EngineInstaller.DownloadAndRunAsync(progress);
            if (error is not null)
            {
                SetStatus(error, Danger);
                return;
            }
            SetStatus("Engine installer launched — tick your output device, then reboot. Click Re-check afterwards.",
                Success);
        }
        finally
        {
            IsInstallingEngine = false;
        }
    }

    private void RefreshEnvironment()
    {
        var apo = _apo.Refresh();
        ApoInstalled = apo.Installed;
        ApoStatusText = apo.Installed
            ? $"Equalizer APO detected  ·  {apo.ConfigDir}"
            : "Equalizer APO is not installed — install it, then click Re-check.";

        LoadDevices();
        LoadMicDevices();

        // Pick up a previously installed noise-removal plugin.
        if (apo.ConfigDir is not null && NoisePluginInstaller.IsInstalled(apo.ConfigDir))
            _pluginDllPath = NoisePluginInstaller.DllPath(apo.ConfigDir);

        if (ApoInstalled) ApplyNow();
        else SetStatus("Waiting for Equalizer APO…", Faint);

        CurveChanged?.Invoke();
    }

    private void LoadDevices()
    {
        // Prefer the current selection; on first load fall back to the saved device id.
        var wantId = _selectedDevice is null ? _savedDeviceId
            : ReferenceEquals(_selectedDevice, AllOutputs) ? null
            : _selectedDevice.Id;

        Devices.Clear();
        Devices.Add(AllOutputs);
        foreach (var d in AudioDeviceService.GetActiveOutputs())
            Devices.Add(d);

        _selectedDevice = (wantId is null ? null : Devices.FirstOrDefault(d => d.Id == wantId)) ?? AllOutputs;
        OnPropertyChanged(nameof(SelectedDevice));
    }

    private void LoadMicDevices()
    {
        var wantId = _selectedMic is null ? _savedMicId : _selectedMic.Id;

        MicDevices.Clear();
        foreach (var d in AudioDeviceService.GetActiveInputs())
            MicDevices.Add(d);

        _selectedMic = (wantId is null ? null : MicDevices.FirstOrDefault(d => d.Id == wantId))
            ?? MicDevices.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedMic));
    }

    private async void EnableNoiseSuppression()
    {
        if (!ApoInstalled || _apo.Status.ConfigDir is null)
        {
            SetStatus("Install the audio engine first, then enable noise removal.", Danger);
            _noiseSuppression = false;
            OnPropertyChanged(nameof(NoiseSuppression));
            return;
        }

        var configDir = _apo.Status.ConfigDir;
        if (NoisePluginInstaller.IsInstalled(configDir))
        {
            _pluginDllPath = NoisePluginInstaller.DllPath(configDir);
            Schedule();
            return;
        }

        if (IsInstallingPlugin) return;
        IsInstallingPlugin = true;
        try
        {
            var progress = new Progress<string>(s => SetStatus(s, Faint));
            var error = await NoisePluginInstaller.InstallAsync(configDir, progress);
            if (error is not null)
            {
                SetStatus(error, Danger);
                _noiseSuppression = false;
                OnPropertyChanged(nameof(NoiseSuppression));
                return;
            }
            _pluginDllPath = NoisePluginInstaller.DllPath(configDir);
            SetStatus("Noise-removal plugin installed.", Success);
            Schedule();
        }
        finally
        {
            IsInstallingPlugin = false;
        }
    }

    private void LoadPreset(Preset p)
    {
        _loadingPreset = true;
        for (int i = 0; i < Bands.Count && i < p.Gains.Length; i++)
            Bands[i].Gain = p.Gains[i];
        Preamp = p.Preamp;
        TamerEnabled = p.TamerEnabled;
        TamerIntensity = p.TamerIntensity;
        FootstepBoost = p.FootstepBoost;
        SpatialEnabled = p.SpatialEnabled;
        SpatialWidth = p.SpatialWidth;
        Crossfeed = p.Crossfeed;
        _loadingPreset = false;
        Schedule();
    }

    private void Reset()
    {
        _loadingPreset = true;
        foreach (var b in Bands) b.Gain = 0;
        Preamp = 0;
        TamerEnabled = false;
        TamerIntensity = 55;
        FootstepBoost = false;
        SpatialEnabled = false;
        SpatialWidth = 100;
        Crossfeed = 0;
        _selectedPreset = Presets.FirstOrDefault(p => p.Name == "Flat");
        OnPropertyChanged(nameof(SelectedPreset));
        _loadingPreset = false;
        Schedule();
    }

    private void LoadSavedSettings()
    {
        var s = SettingsStore.Load();
        if (s is null) return;

        _loadingPreset = true;

        if (s.BandGains is not null)
            for (int i = 0; i < Bands.Count && i < s.BandGains.Length; i++)
                Bands[i].Gain = s.BandGains[i];

        _preamp = s.Preamp; OnPropertyChanged(nameof(Preamp)); OnPropertyChanged(nameof(PreampText));
        _masterEnabled = s.MasterEnabled; OnPropertyChanged(nameof(MasterEnabled));
        _tamerEnabled = s.TamerEnabled; OnPropertyChanged(nameof(TamerEnabled));
        _tamerIntensity = s.TamerIntensity; OnPropertyChanged(nameof(TamerIntensity)); OnPropertyChanged(nameof(TamerText));
        _footstepBoost = s.FootstepBoost; OnPropertyChanged(nameof(FootstepBoost));
        _spatialEnabled = s.SpatialEnabled; OnPropertyChanged(nameof(SpatialEnabled));
        _spatialWidth = s.SpatialWidth; OnPropertyChanged(nameof(SpatialWidth)); OnPropertyChanged(nameof(SpatialWidthText));
        _crossfeed = s.Crossfeed; OnPropertyChanged(nameof(Crossfeed)); OnPropertyChanged(nameof(CrossfeedText));

        _micEnabled = s.MicEnabled; OnPropertyChanged(nameof(MicEnabled));
        _micBoost = s.MicBoost; OnPropertyChanged(nameof(MicBoost)); OnPropertyChanged(nameof(MicBoostText));
        _voiceClarity = s.VoiceClarity; OnPropertyChanged(nameof(VoiceClarity));
        _noiseSuppression = s.NoiseSuppression; OnPropertyChanged(nameof(NoiseSuppression));

        _voiceChangerEnabled = s.VoiceChangerEnabled; OnPropertyChanged(nameof(VoiceChangerEnabled));
        _selectedVoiceKey = string.IsNullOrEmpty(s.VoiceEffect) ? "off" : s.VoiceEffect;
        foreach (var e in VoiceEffects) e.IsSelected = e.Key == _selectedVoiceKey;

        _selectedPreset = Presets.FirstOrDefault(p => p.Name == s.PresetName);
        OnPropertyChanged(nameof(SelectedPreset));

        SelectedTabIndex = Math.Clamp(s.SelectedTabIndex, 0, 5);

        _savedDeviceId = s.DeviceId;
        _savedMicId = s.MicId;

        _loadingPreset = false;
    }

    private void SaveSettings()
    {
        if (_loadingPreset) return;
        SettingsStore.Save(new SavedSettings
        {
            BandGains = Bands.Select(b => b.Gain).ToArray(),
            Preamp = Preamp,
            MasterEnabled = MasterEnabled,
            TamerEnabled = TamerEnabled,
            TamerIntensity = TamerIntensity,
            FootstepBoost = FootstepBoost,
            SpatialEnabled = SpatialEnabled,
            SpatialWidth = SpatialWidth,
            Crossfeed = Crossfeed,
            PresetName = SelectedPreset?.Name,
            DeviceId = ReferenceEquals(SelectedDevice, AllOutputs) ? null : SelectedDevice?.Id,
            MicEnabled = MicEnabled,
            MicId = SelectedMic?.Id,
            MicBoost = MicBoost,
            VoiceClarity = VoiceClarity,
            NoiseSuppression = NoiseSuppression,
            VoiceChangerEnabled = VoiceChangerEnabled,
            VoiceEffect = _selectedVoiceKey,
            SelectedTabIndex = SelectedTabIndex,
        });
    }

    private void OnBandChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EqBand.Gain)) return;
        MarkCustom();
        Schedule();
    }

    /// <summary>A manual tweak means we're no longer on a named preset.</summary>
    private void MarkCustom()
    {
        if (_loadingPreset || _selectedPreset is null) return;
        _selectedPreset = null;
        OnPropertyChanged(nameof(SelectedPreset));
    }

    private void Schedule()
    {
        CurveChanged?.Invoke();
        _debounce.Stop();
        _debounce.Start();
    }

    private void ApplyNow()
    {
        if (!ApoInstalled) { SetStatus("Equalizer APO is not installed.", Danger); return; }
        var text = ConfigBuilder.Build(PlaybackSnapshot(), MicSnapshot(), RenderDevices());
        var error = _apo.Apply(text);
        if (error is null)
            SetStatus($"Applied live  ·  {DateTime.Now:HH:mm:ss}", Success);
        else
            SetStatus(error, Danger);
    }

    private List<AudioDevice> RenderDevices() =>
        Devices.Where(d => !ReferenceEquals(d, AllOutputs)).ToList();

    private EqState PlaybackSnapshot() => new()
    {
        Bands = Bands.ToList(),
        Preamp = Preamp,
        MasterEnabled = MasterEnabled,
        TamerEnabled = TamerEnabled,
        TamerIntensity = TamerIntensity,
        FootstepBoost = FootstepBoost,
        SpatialEnabled = SpatialEnabled,
        SpatialWidth = SpatialWidth,
        Crossfeed = Crossfeed,
        Device = ReferenceEquals(SelectedDevice, AllOutputs) ? null : SelectedDevice,
    };

    private MicState MicSnapshot() => new()
    {
        Enabled = MicEnabled,
        Device = SelectedMic,
        Boost = MicBoost,
        VoiceClarity = VoiceClarity,
        NoiseSuppression = NoiseSuppression,
        PluginDllPath = _pluginDllPath,
        VoiceChangerOn = VoiceChangerEnabled,
        VoiceEffect = _selectedVoiceKey,
    };

    private void SetStatus(string text, Brush brush)
    {
        StatusText = text;
        StatusBrush = brush;
    }

    // ---- INotifyPropertyChanged ---------------------------------------------------
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
