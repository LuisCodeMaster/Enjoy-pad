using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using InputSoftware.Core;
using InputSoftware.Core.Input;
using InputSoftware.Core.Models;

namespace InputSoftware.App;

public sealed class MainViewModel : ObservableObject
{
    private readonly ProfileStore _store = new();
    private readonly AppSettingsStore _settingsStore = new();
    private readonly ControllerService _service = new();

    private Profile _currentProfile = new();
    private string _statusText = "Desativado. Clique em \"Ativar configuração\" para começar.";
    private bool _isRunning;
    private double _leftStickDotLeft = 34, _leftStickDotTop = 34;
    private double _rightStickDotLeft = 34, _rightStickDotTop = 34;
    private double _leftTriggerFillHeight, _rightTriggerFillHeight;
    private bool _isAPressed, _isBPressed, _isXPressed, _isYPressed, _isLbPressed, _isRbPressed;
    private bool _isDpadUpPressed, _isDpadDownPressed, _isDpadLeftPressed, _isDpadRightPressed;
    private bool _isBackPressed, _isStartPressed;
    private ControllerButton _selectedMacroTrigger = ControllerButton.Back;
    private bool _macroRepeat;
    private ControllerButton _stepToAdd = ControllerButton.A;
    private int? _selectedSlot;
    private string _customColorHex = ThemeService.DefaultAccentHex;

    public static readonly IReadOnlyList<ControllerButton> AssignableButtons =
    [
        ControllerButton.A, ControllerButton.B, ControllerButton.X, ControllerButton.Y,
        ControllerButton.LeftShoulder, ControllerButton.RightShoulder,
        ControllerButton.Back, ControllerButton.Start,
        ControllerButton.LeftThumb, ControllerButton.RightThumb,
        ControllerButton.DPadUp, ControllerButton.DPadDown, ControllerButton.DPadLeft, ControllerButton.DPadRight,
        ControllerButton.LeftTrigger, ControllerButton.RightTrigger,
    ];

    public ObservableCollection<string> ProfileNames { get; } = [];
    public ObservableCollection<ButtonMapRow> ButtonRows { get; } = [];
    public ObservableCollection<ControllerButton> MacroSteps { get; } = [];
    public ObservableCollection<ControllerSlotOption> AvailableSlots { get; } = [];

    public int? SelectedSlot
    {
        get => _selectedSlot;
        set { SetField(ref _selectedSlot, value); _service.PreferredSlot = value; }
    }

    public IReadOnlyList<ControllerButton> MacroTriggerButtons => AssignableButtons;
    public IReadOnlyList<ControllerButton> AssignableButtonsList => AssignableButtons;

    public string StatusText { get => _statusText; private set => SetField(ref _statusText, value); }

    public bool IsRunning
    {
        get => _isRunning;
        private set { SetField(ref _isRunning, value); Raise(nameof(ToggleButtonText)); }
    }
    public double LeftStickDotLeft { get => _leftStickDotLeft; private set => SetField(ref _leftStickDotLeft, value); }
    public double LeftStickDotTop { get => _leftStickDotTop; private set => SetField(ref _leftStickDotTop, value); }
    public double RightStickDotLeft { get => _rightStickDotLeft; private set => SetField(ref _rightStickDotLeft, value); }
    public double RightStickDotTop { get => _rightStickDotTop; private set => SetField(ref _rightStickDotTop, value); }
    public double LeftTriggerFillHeight { get => _leftTriggerFillHeight; private set => SetField(ref _leftTriggerFillHeight, value); }
    public double RightTriggerFillHeight { get => _rightTriggerFillHeight; private set => SetField(ref _rightTriggerFillHeight, value); }
    public bool IsAPressed { get => _isAPressed; private set => SetField(ref _isAPressed, value); }
    public bool IsBPressed { get => _isBPressed; private set => SetField(ref _isBPressed, value); }
    public bool IsXPressed { get => _isXPressed; private set => SetField(ref _isXPressed, value); }
    public bool IsYPressed { get => _isYPressed; private set => SetField(ref _isYPressed, value); }
    public bool IsLbPressed { get => _isLbPressed; private set => SetField(ref _isLbPressed, value); }
    public bool IsRbPressed { get => _isRbPressed; private set => SetField(ref _isRbPressed, value); }
    public bool IsDpadUpPressed { get => _isDpadUpPressed; private set => SetField(ref _isDpadUpPressed, value); }
    public bool IsDpadDownPressed { get => _isDpadDownPressed; private set => SetField(ref _isDpadDownPressed, value); }
    public bool IsDpadLeftPressed { get => _isDpadLeftPressed; private set => SetField(ref _isDpadLeftPressed, value); }
    public bool IsDpadRightPressed { get => _isDpadRightPressed; private set => SetField(ref _isDpadRightPressed, value); }
    public bool IsBackPressed { get => _isBackPressed; private set => SetField(ref _isBackPressed, value); }
    public bool IsStartPressed { get => _isStartPressed; private set => SetField(ref _isStartPressed, value); }

    public string ProfileName
    {
        get => _currentProfile.Name;
        set { _currentProfile.Name = value; Raise(); }
    }

    public double LeftDeadzone { get => _currentProfile.LeftStick.Deadzone; set { _currentProfile.LeftStick.Deadzone = value; Raise(); } }
    public double LeftCurve { get => _currentProfile.LeftStick.CurveExponent; set { _currentProfile.LeftStick.CurveExponent = value; Raise(); } }
    public bool LeftInvertX { get => _currentProfile.LeftStick.InvertX; set { _currentProfile.LeftStick.InvertX = value; Raise(); } }
    public bool LeftInvertY { get => _currentProfile.LeftStick.InvertY; set { _currentProfile.LeftStick.InvertY = value; Raise(); } }

    public double RightDeadzone { get => _currentProfile.RightStick.Deadzone; set { _currentProfile.RightStick.Deadzone = value; Raise(); } }
    public double RightCurve { get => _currentProfile.RightStick.CurveExponent; set { _currentProfile.RightStick.CurveExponent = value; Raise(); } }
    public bool RightInvertX { get => _currentProfile.RightStick.InvertX; set { _currentProfile.RightStick.InvertX = value; Raise(); } }
    public bool RightInvertY { get => _currentProfile.RightStick.InvertY; set { _currentProfile.RightStick.InvertY = value; Raise(); } }

    public double TriggerCurve { get => _currentProfile.TriggerCurveExponent; set { _currentProfile.TriggerCurveExponent = value; Raise(); } }

    public double VibrationIntensity { get => _currentProfile.VibrationIntensity; set { _currentProfile.VibrationIntensity = value; Raise(); } }

    public string CustomColorHex { get => _customColorHex; set => SetField(ref _customColorHex, value); }

    public ControllerButton SelectedMacroTrigger
    {
        get => _selectedMacroTrigger;
        set { SetField(ref _selectedMacroTrigger, value); LoadMacroForSelection(); }
    }

    public bool MacroRepeat { get => _macroRepeat; set => SetField(ref _macroRepeat, value); }

    public ControllerButton StepToAdd { get => _stepToAdd; set => SetField(ref _stepToAdd, value); }

    public string ToggleButtonText => IsRunning ? "Desativar" : "Ativar configuração";

    public RelayCommand NewProfileCommand { get; }
    public RelayCommand SaveProfileCommand { get; }
    public RelayCommand DeleteProfileCommand { get; }
    public RelayCommand LoadProfileCommand { get; }
    public RelayCommand StartCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand ToggleCommand { get; }
    public RelayCommand SaveMacroCommand { get; }
    public RelayCommand RemoveMacroCommand { get; }
    public RelayCommand AddMacroStepCommand { get; }
    public RelayCommand RemoveLastMacroStepCommand { get; }
    public RelayCommand ClearMacroStepsCommand { get; }
    public RelayCommand RefreshSlotsCommand { get; }
    public RelayCommand ApplyPresetCommand { get; }
    public RelayCommand TestVibrationCommand { get; }
    public RelayCommand ApplyAccentColorCommand { get; }
    public RelayCommand ApplyCustomColorCommand { get; }

    public MainViewModel()
    {
        NewProfileCommand = new RelayCommand(_ => NewProfile());
        SaveProfileCommand = new RelayCommand(_ => SaveProfile());
        DeleteProfileCommand = new RelayCommand(_ => DeleteProfile());
        LoadProfileCommand = new RelayCommand(name => LoadProfile((string)name!));
        StartCommand = new RelayCommand(_ => StartService(), _ => !IsRunning);
        StopCommand = new RelayCommand(_ => StopService(), _ => IsRunning);
        ToggleCommand = new RelayCommand(_ => { if (IsRunning) StopService(); else StartService(); });
        SaveMacroCommand = new RelayCommand(_ => SaveMacro());
        RemoveMacroCommand = new RelayCommand(_ => RemoveMacro());
        AddMacroStepCommand = new RelayCommand(_ => MacroSteps.Add(StepToAdd));
        RemoveLastMacroStepCommand = new RelayCommand(_ => { if (MacroSteps.Count > 0) MacroSteps.RemoveAt(MacroSteps.Count - 1); }, _ => MacroSteps.Count > 0);
        ClearMacroStepsCommand = new RelayCommand(_ => MacroSteps.Clear(), _ => MacroSteps.Count > 0);
        RefreshSlotsCommand = new RelayCommand(_ => RefreshSlots());
        ApplyPresetCommand = new RelayCommand(name => ApplyPreset((string)name!));
        TestVibrationCommand = new RelayCommand(_ => TestVibration());
        ApplyAccentColorCommand = new RelayCommand(hex => ThemeService.TrySetAccentColor((string)hex!));
        ApplyCustomColorCommand = new RelayCommand(_ =>
        {
            if (!ThemeService.TrySetAccentColor(CustomColorHex))
                MessageBox.Show("Cor inválida. Use o formato #RRGGBB, por exemplo #3D9DFF.");
        });

        _service.RawStateUpdated += OnRawStateUpdated;
        _service.ConnectionChanged += OnConnectionChanged;

        RefreshProfileNames();
        LoadOrCreateDefault();
        RefreshSlots();
    }

    private void ApplyPreset(string preset)
    {
        var left = _currentProfile.LeftStick;
        var right = _currentProfile.RightStick;

        switch (preset)
        {
            case "Padrao":
                left.Deadzone = 0.08; left.CurveExponent = 1.0;
                right.Deadzone = 0.08; right.CurveExponent = 1.0;
                _currentProfile.TriggerCurveExponent = 1.0;
                break;
            case "Luta":
                // Direcionais precisos e rápidos para combos; gatilhos pouco usados em jogos de luta.
                left.Deadzone = 0.05; left.CurveExponent = 0.9;
                right.Deadzone = 0.08; right.CurveExponent = 1.0;
                _currentProfile.TriggerCurveExponent = 1.0;
                break;
            case "Corrida":
                // Mais zona morta pra não "puxar" sozinho em linha reta; gatilhos mais suaves pra dosar acelerador/freio.
                left.Deadzone = 0.12; left.CurveExponent = 1.0;
                right.Deadzone = 0.08; right.CurveExponent = 1.0;
                _currentProfile.TriggerCurveExponent = 1.4;
                break;
            case "Tiro":
                // Manche direito (mira) mais sensível perto do centro, pra ajustes finos de pontaria.
                left.Deadzone = 0.08; left.CurveExponent = 1.0;
                right.Deadzone = 0.05; right.CurveExponent = 0.8;
                _currentProfile.TriggerCurveExponent = 1.0;
                break;
            case "Plataforma":
                left.Deadzone = 0.1; left.CurveExponent = 1.0;
                right.Deadzone = 0.08; right.CurveExponent = 1.0;
                _currentProfile.TriggerCurveExponent = 1.0;
                break;
        }

        Raise(nameof(LeftDeadzone));
        Raise(nameof(LeftCurve));
        Raise(nameof(RightDeadzone));
        Raise(nameof(RightCurve));
        Raise(nameof(TriggerCurve));
        StatusText = $"Modo aplicado. Ajuste fino continua disponível nos controles acima.";
    }

    private async void TestVibration()
    {
        if (SelectedSlot is null)
        {
            MessageBox.Show("Selecione um controle primeiro.");
            return;
        }

        var intensity = Math.Clamp(VibrationIntensity, 0, 2);
        var strength = (ushort)Math.Clamp(0.5 * 65535 * intensity, 0, 65535);
        XInputReader.SetVibration(SelectedSlot.Value, strength, strength);
        await Task.Delay(500);
        XInputReader.SetVibration(SelectedSlot.Value, 0, 0);
    }

    private void RefreshSlots()
    {
        var connected = XInputReader.GetConnectedSlots()
            .Where(s => s != _service.VirtualSlot)
            .OrderBy(s => s)
            .ToList();
        var vendorIds = ControllerDeviceNames.GetConnectedPhysicalVendorIds();

        AvailableSlots.Clear();
        for (var i = 0; i < connected.Count; i++)
        {
            var name = i < vendorIds.Count
                ? ControllerDeviceNames.NameForVendorId(vendorIds[i])
                : $"Controle {i + 1}";
            AvailableSlots.Add(new ControllerSlotOption(connected[i], name));
        }

        if (SelectedSlot is null || !connected.Contains(SelectedSlot.Value))
            SelectedSlot = connected.Count > 0 ? connected[0] : null;
    }

    private void RefreshProfileNames()
    {
        ProfileNames.Clear();
        foreach (var name in _store.ListProfileNames()) ProfileNames.Add(name);
    }

    private void LoadOrCreateDefault()
    {
        var names = _store.ListProfileNames();
        if (names.Count == 0)
        {
            SetProfile(new Profile { Name = "Default" });
            return;
        }

        var lastUsed = _settingsStore.Load().LastProfileName;
        var nameToLoad = lastUsed is not null && names.Contains(lastUsed) ? lastUsed : names[0];
        LoadProfile(nameToLoad);
    }

    private void NewProfile() => SetProfile(new Profile { Name = "Novo perfil" });

    private void LoadProfile(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        SetProfile(_store.Load(name));
        _settingsStore.Save(new AppSettings { LastProfileName = name });
    }

    private void SaveProfile()
    {
        if (string.IsNullOrWhiteSpace(_currentProfile.Name))
        {
            MessageBox.Show("De um nome ao perfil antes de salvar.");
            return;
        }
        _store.Save(_currentProfile);
        RefreshProfileNames();
        _settingsStore.Save(new AppSettings { LastProfileName = _currentProfile.Name });
        StatusText = $"Perfil '{_currentProfile.Name}' salvo.";
    }

    private void DeleteProfile()
    {
        _store.Delete(_currentProfile.Name);
        RefreshProfileNames();
        LoadOrCreateDefault();
    }

    private void SetProfile(Profile profile)
    {
        _currentProfile = profile;
        _service.ActiveProfile = profile;

        ButtonRows.Clear();
        foreach (var button in AssignableButtons)
            ButtonRows.Add(new ButtonMapRow(_currentProfile, button));

        LoadMacroForSelection();

        Raise(nameof(ProfileName));
        Raise(nameof(LeftDeadzone));
        Raise(nameof(LeftCurve));
        Raise(nameof(LeftInvertX));
        Raise(nameof(LeftInvertY));
        Raise(nameof(RightDeadzone));
        Raise(nameof(RightCurve));
        Raise(nameof(RightInvertX));
        Raise(nameof(RightInvertY));
        Raise(nameof(TriggerCurve));
        Raise(nameof(VibrationIntensity));
    }

    private void LoadMacroForSelection()
    {
        MacroSteps.Clear();
        if (_currentProfile.Macros.TryGetValue(_selectedMacroTrigger, out var macro))
        {
            foreach (var step in macro.Steps) MacroSteps.Add(step.Button);
            MacroRepeat = macro.Repeat;
        }
        else
        {
            MacroRepeat = false;
        }
    }

    private void SaveMacro()
    {
        if (MacroSteps.Count == 0)
        {
            RemoveMacro();
            return;
        }

        var steps = MacroSteps.Select(b => new MacroStep { Button = b, HoldMs = 50, DelayAfterMs = 60 }).ToList();

        _currentProfile.Macros[_selectedMacroTrigger] = new Macro
        {
            Name = $"Macro_{_selectedMacroTrigger}",
            Steps = steps,
            Repeat = MacroRepeat,
        };
        StatusText = "Combo salvo nesse botão.";
    }

    private void RemoveMacro()
    {
        _currentProfile.Macros.Remove(_selectedMacroTrigger);
        MacroSteps.Clear();
        StatusText = "Combo removido desse botão.";
    }

    private void StartService()
    {
        RefreshSlots();
        if (_service.Start())
        {
            IsRunning = true;
            StatusText = "✓ Configuração ativa. Pode jogar normalmente.";
        }
        else
        {
            StatusText = "Controle não encontrado.";
            MessageBox.Show("Não encontramos o controle. Verifique se ele está conectado e tente novamente.");
        }
    }

    private void StopService()
    {
        _service.Stop();
        IsRunning = false;
        StatusText = "Desativado.";
    }

    private void OnConnectionChanged(bool connected)
    {
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            StatusText = connected
                ? "✓ Configuração ativa. Pode jogar normalmente."
                : "⚠ Controle desconectado. Reconecte e a configuração volta sozinha.";
        });
    }

    private void OnRawStateUpdated(ControllerState state)
    {
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            const double ringRadius = 34; // (90 - dot size 22) / 2
            const double center = 34;

            var (leftX, leftY) = ApplyDeadzone(state.LeftStickX, state.LeftStickY, LeftDeadzone);
            LeftStickDotLeft = center + leftX * ringRadius;
            LeftStickDotTop = center - leftY * ringRadius;

            var (rightX, rightY) = ApplyDeadzone(state.RightStickX, state.RightStickY, RightDeadzone);
            RightStickDotLeft = center + rightX * ringRadius;
            RightStickDotTop = center - rightY * ringRadius;

            LeftTriggerFillHeight = 80.0 * (state.LeftTrigger / 255.0);
            RightTriggerFillHeight = 80.0 * (state.RightTrigger / 255.0);

            IsAPressed = state.IsPressed(ControllerButton.A);
            IsBPressed = state.IsPressed(ControllerButton.B);
            IsXPressed = state.IsPressed(ControllerButton.X);
            IsYPressed = state.IsPressed(ControllerButton.Y);
            IsLbPressed = state.IsPressed(ControllerButton.LeftShoulder);
            IsRbPressed = state.IsPressed(ControllerButton.RightShoulder);
            IsDpadUpPressed = state.IsPressed(ControllerButton.DPadUp);
            IsDpadDownPressed = state.IsPressed(ControllerButton.DPadDown);
            IsDpadLeftPressed = state.IsPressed(ControllerButton.DPadLeft);
            IsDpadRightPressed = state.IsPressed(ControllerButton.DPadRight);
            IsBackPressed = state.IsPressed(ControllerButton.Back);
            IsStartPressed = state.IsPressed(ControllerButton.Start);
        });
    }

    private static (double x, double y) ApplyDeadzone(short rawX, short rawY, double deadzone)
    {
        const double max = 32767.0;
        var x = rawX / max;
        var y = rawY / max;

        var magnitude = Math.Sqrt(x * x + y * y);
        if (magnitude < deadzone) return (0, 0);

        var scale = (magnitude - deadzone) / (1.0 - deadzone);
        scale = Math.Clamp(scale, 0, 1);

        var normX = magnitude > 0 ? x / magnitude : 0;
        var normY = magnitude > 0 ? y / magnitude : 0;
        return (normX * scale, normY * scale);
    }
}
