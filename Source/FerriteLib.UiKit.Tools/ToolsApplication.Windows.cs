using FerriteLib.UiKit.Kernel;
using FerriteLib.UiKit.Tools.Transport;

namespace FerriteLib.UiKit.Tools;

public sealed partial class ToolsApplication
{
    private readonly Dictionary<int, WindowDraw> windowDraws = new();
    private sealed record WindowDraw(UiLayoutRect Viewport, UiLayoutPoint Requested, UiLayoutRect Face,
        UiLayoutRect Content, string Policy, int Frame, int Definition);
    public bool HasWindowShell(int identity)
    {
#if FER_WINDOW_SHELL
        return previews.TryGetValue(identity, out var owned) && owned.Page is UiPreviewInstance { WindowShell: not null };
#else
        return false;
#endif
    }

    // The native owner supplies the target logical viewport and the already-qualified frame.
    // Exactly one branch advances the original Host. Kind=Window/Settings alone selects neither.
    public void DrawNativePreview(int identity, UiLayoutRect viewport, UiFrame frame, IUiExecution drawing, UiLayoutPoint windowOrigin = default)
    {
        if (!previews.TryGetValue(identity, out var owned)) throw new RpcFault(-32011, "No owned preview with that identity.");
        PumpMeasuredDocuments(identity, owned.Host);
#if FER_WINDOW_SHELL
        if (owned.Page is UiPreviewInstance { WindowShell: not null } preview)
        {
            if (!windowSizes.TryGetValue(identity, out var policy)) throw new NotSupportedException("No author window-size policy attached.");
            UiLayoutPoint requested;
            UiLayoutRect face;
            if (windowDraws.TryGetValue(identity, out var previous) && previous.Viewport.Equals(viewport))
            { requested = previous.Requested; face = previous.Face; }
            else
            {
                requested = policy.Size(new UiLayoutPoint(viewport.Width, viewport.Height));
                if (!float.IsFinite(requested.X) || !float.IsFinite(requested.Y) || requested.X <= 0 || requested.Y <= 0)
                    throw new ArgumentException("Author InitialSize returned an invalid logical size.");
                float width = Math.Min(viewport.Width, requested.X), height = Math.Min(viewport.Height, requested.Y);
                face = new UiLayoutRect(viewport.X + (viewport.Width - width) / 2, viewport.Y + (viewport.Height - height) / 2, width, height);
            }
            if (owned.Host.Session.IsActive && frame.InputAllowed && frame.Phase == UiFramePhase.KeyDown)
            {
                owned.Host.Session.SetFrame(frame, drawing);
                if (frame.Key == UiKey.Escape) owned.Host.TryHandleCancel();
                else if (frame.Key is UiKey.Return or UiKey.KeypadEnter) owned.Host.TryHandleAccept();
                // Unanswered keys are not a license to bypass the author's close/veto policy.
            }
            preview.WindowShell.Draw(face, frame, drawing, windowOrigin);
            windowDraws[identity] = new WindowDraw(viewport, requested, face,
                preview.WindowShell.ContentRect(face, drawing), policy.Source, owned.Host.Session.Frame, owned.Host.DefinitionRevision);
            NoteMeasuredPaint(identity, owned.Host, frame);
            return;
        }
#endif
        owned.Host.DrawFrame(viewport, frame, drawing);
        NoteMeasuredPaint(identity, owned.Host, frame);
    }

    public object ReadPreviewCapability(int? identity)
    {
        if (!identity.HasValue || !previews.TryGetValue(identity.Value, out var owned))
            return new { kind = "Closed", windowShell = false };
#if FER_WINDOW_SHELL
        if (owned.Page is UiPreviewInstance { WindowShell: not null } preview)
            return new { kind = "WindowShell", windowShell = true, contract = ToolsCompatibility.WindowShellContract,
                closed = preview.WindowShell.IsClosed, attached = ReferenceEquals(preview.WindowShell.Host, owned.Host),
                pageActive = owned.Host.Session.IsActive, failure = preview.WindowShell.LastFailure?.Message };
#endif
        return new { kind = "Page", windowShell = false, pageActive = owned.Host.Session.IsActive };
    }

    public object? ReadWindowLayout(int? identity) => identity.HasValue && windowDraws.TryGetValue(identity.Value, out var last)
        ? new { logicalViewport = last.Viewport, requestedSize = last.Requested, face = last.Face, content = last.Content,
            policy = last.Policy, hostFrame = last.Frame, definition = last.Definition,
            source = "author InitialSize + original shell ContentRect with paired drawing at native callback; completed chrome is in original diagnostics" } : null;

    public bool IsWindowShellClosed(int identity)
    {
#if FER_WINDOW_SHELL
        return previews.TryGetValue(identity, out var owned)
            && owned.Page is UiPreviewInstance { WindowShell.IsClosed: true };
#else
        return false;
#endif
    }

    private void RetireClosedWindowShells()
    {
#if FER_WINDOW_SHELL
        foreach (int identity in previews.Keys.Where(IsWindowShellClosed).ToArray()) Close(identity);
#endif
    }
}
