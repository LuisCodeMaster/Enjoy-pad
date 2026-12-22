using InputSoftware.Core.Models;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace InputSoftware.Core.Output;

public sealed class VirtualXbox360Output : IDisposable
{
    private readonly ViGEmClient _client;
    private readonly IXbox360Controller _controller;

    /// <summary>Raised when a game sends a rumble/vibration command to this virtual controller.</summary>
    public event Action<byte, byte>? VibrationReceived;

    public VirtualXbox360Output()
    {
        _client = new ViGEmClient();
        _controller = _client.CreateXbox360Controller();
        _controller.FeedbackReceived += OnFeedbackReceived;
        _controller.Connect();
    }

    private void OnFeedbackReceived(object sender, Xbox360FeedbackReceivedEventArgs e)
        => VibrationReceived?.Invoke(e.LargeMotor, e.SmallMotor);

    public void Apply(ControllerState state)
    {
        _controller.SetButtonState(Xbox360Button.A, state.IsPressed(ControllerButton.A));
        _controller.SetButtonState(Xbox360Button.B, state.IsPressed(ControllerButton.B));
        _controller.SetButtonState(Xbox360Button.X, state.IsPressed(ControllerButton.X));
        _controller.SetButtonState(Xbox360Button.Y, state.IsPressed(ControllerButton.Y));
        _controller.SetButtonState(Xbox360Button.LeftShoulder, state.IsPressed(ControllerButton.LeftShoulder));
        _controller.SetButtonState(Xbox360Button.RightShoulder, state.IsPressed(ControllerButton.RightShoulder));
        _controller.SetButtonState(Xbox360Button.Back, state.IsPressed(ControllerButton.Back));
        _controller.SetButtonState(Xbox360Button.Start, state.IsPressed(ControllerButton.Start));
        _controller.SetButtonState(Xbox360Button.LeftThumb, state.IsPressed(ControllerButton.LeftThumb));
        _controller.SetButtonState(Xbox360Button.RightThumb, state.IsPressed(ControllerButton.RightThumb));
        _controller.SetButtonState(Xbox360Button.Up, state.IsPressed(ControllerButton.DPadUp));
        _controller.SetButtonState(Xbox360Button.Down, state.IsPressed(ControllerButton.DPadDown));
        _controller.SetButtonState(Xbox360Button.Left, state.IsPressed(ControllerButton.DPadLeft));
        _controller.SetButtonState(Xbox360Button.Right, state.IsPressed(ControllerButton.DPadRight));

        _controller.SetAxisValue(Xbox360Axis.LeftThumbX, state.LeftStickX);
        _controller.SetAxisValue(Xbox360Axis.LeftThumbY, state.LeftStickY);
        _controller.SetAxisValue(Xbox360Axis.RightThumbX, state.RightStickX);
        _controller.SetAxisValue(Xbox360Axis.RightThumbY, state.RightStickY);

        _controller.SetSliderValue(Xbox360Slider.LeftTrigger, state.LeftTrigger);
        _controller.SetSliderValue(Xbox360Slider.RightTrigger, state.RightTrigger);
    }

    public void Dispose()
    {
        _controller.FeedbackReceived -= OnFeedbackReceived;
        _controller.Disconnect();
        _client.Dispose();
    }
}
