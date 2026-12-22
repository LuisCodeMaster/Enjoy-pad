using InputSoftware.Core.Models;

namespace InputSoftware.Core.Engine;

internal sealed class MacroPlayer
{
    private readonly Macro _macro;
    private int _stepIndex;
    private DateTime? _stepStartedAt;
    private bool _inHoldPhase;

    public bool IsFinished { get; private set; }

    public MacroPlayer(Macro macro)
    {
        _macro = macro;
        _inHoldPhase = true;
    }

    public void Advance(DateTime now, HashSet<ControllerButton> outputButtons)
    {
        if (IsFinished || _macro.Steps.Count == 0) { IsFinished = true; return; }

        var step = _macro.Steps[_stepIndex];
        _stepStartedAt ??= now;

        var elapsed = (now - _stepStartedAt.Value).TotalMilliseconds;

        if (_inHoldPhase)
        {
            outputButtons.Add(step.Button);
            if (elapsed >= step.HoldMs)
            {
                _inHoldPhase = false;
                _stepStartedAt = now;
            }
            return;
        }

        if (elapsed >= step.DelayAfterMs)
        {
            _stepIndex++;
            _stepStartedAt = null;
            _inHoldPhase = true;

            if (_stepIndex >= _macro.Steps.Count)
            {
                if (_macro.Repeat) _stepIndex = 0;
                else IsFinished = true;
            }
        }
    }
}
