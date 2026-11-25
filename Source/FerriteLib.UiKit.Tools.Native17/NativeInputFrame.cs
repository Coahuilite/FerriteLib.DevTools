#if WAYLITH_WINDOWING
using RimWorldWaylith.Imgui;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace FerriteLib.UiKit.Tools.Native17;

/// <summary>
/// Owns the offline host's input-frame lifetime. Waylith and UnityStubs still
/// deliver input; ImguiDispatch remains the sole consumer of its frame edges.
/// </summary>
internal sealed class NativeInputFrame : IDisposable
{
    private readonly ImGuiHost host;
    private Vector2? buttonPosition;
    private bool dispatching;
    private bool consumed;

    internal NativeInputFrame(ImGuiHost host)
    {
        this.host = host;
        InputSystem.onEvent += ObserveButtonPosition;
    }

    private void ObserveButtonPosition(InputEventPtr inputEvent, InputDevice device)
    {
        if (device is not Mouse mouse
            || !(mouse.leftButton.HasValueChangeInEvent(inputEvent)
                || mouse.rightButton.HasValueChangeInEvent(inputEvent)
                || mouse.middleButton.HasValueChangeInEvent(inputEvent)))
            return;

        // The original device state event carries the button's actual position,
        // even if the window bridge parks the pointer after releasing capture.
        buttonPosition = mouse.position.ReadValueFromEvent(inputEvent);
    }

    internal Vector2 ReadPointer()
    {
        Vector3 current = Input.mousePosition;
        Vector2 position = new(current.x, current.y);
        // Preserve ordinary motion/drag/repaint. Only a real, pending button
        // edge may use its sampled position in place of the parked sentinel.
        if (dispatching && position.x == -1f && position.y == -1f && buttonPosition.HasValue
            && (HasButtonEdge(0) || HasButtonEdge(1) || HasButtonEdge(2)))
            position = buttonPosition.Value;

        // Same physical top-down conversion as ImguiDispatch's default pointer.
        return new Vector2(position.x, host.DisplayHeight - 1f - position.y);
    }

    private static bool HasButtonEdge(int button) =>
        Input.GetMouseButtonDown(button) || Input.GetMouseButtonUp(button);

    internal void Dispatch(Action consume)
    {
        dispatching = true;
        try
        {
            consume();
            consumed = true;
        }
        finally { dispatching = false; }
    }

    // MainThreadWorkDone follows the original update and drawing callbacks.
    // A frame which skipped input dispatch must not erase unconsumed edges.
    internal void Complete()
    {
        if (!consumed) return;
        InputSystem.BeginFrame();
        buttonPosition = null;
        consumed = false;
    }

    public void Dispose() => InputSystem.onEvent -= ObserveButtonPosition;
}
#endif
