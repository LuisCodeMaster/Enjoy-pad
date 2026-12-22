using InputSoftware.Core.Models;

namespace InputSoftware.App;

public sealed class ButtonMapRow(Profile profile, ControllerButton physical) : ObservableObject
{
    public ControllerButton Physical { get; } = physical;

    public ControllerButton Target
    {
        get => profile.ButtonMap.TryGetValue(Physical, out var mapped) ? mapped : Physical;
        set
        {
            if (value == Physical) profile.ButtonMap.Remove(Physical);
            else profile.ButtonMap[Physical] = value;
            Raise();
        }
    }
}
