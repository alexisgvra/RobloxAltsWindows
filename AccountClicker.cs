// RobloxAltsWindows - ordinary Windows input only. See LICENSE.
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;

public sealed class ClickOutcome
{
    public readonly bool Sent;
    public readonly string Status;
    public ClickOutcome(bool sent, string status) { Sent = sent; Status = status; }
}

public sealed class AccountClickDelivery
{
    uint pendingMouseUp, pendingPostUp;
    IntPtr pendingPostWindow, pendingPosition;
    public Func<IntPtr> Foreground = Native.GetForegroundWindow;
    public Func<IntPtr, bool> Focus = Native.SetForegroundWindow;
    public Func<IntPtr, int, int, bool> Valid = (window, x, y) =>
    {
        Native.Rect rect;
        return window != IntPtr.Zero && Native.IsWindow(window) && !Native.IsIconic(window) && Native.GetClientRect(window, out rect) && x >= 0 && y >= 0 && x < rect.Right && y < rect.Bottom;
    };
    public Func<IntPtr, int, int, bool> Uncovered = (window, x, y) =>
    {
        Point point = new Point(x, y);
        return Native.ClientToScreen(window, ref point) && Native.IsTargetAtPoint(window, point);
    };
    public Action<IntPtr, int, int> MovePointer = (window, x, y) =>
    {
        Point point = new Point(x, y);
        if (Native.ClientToScreen(window, ref point)) System.Windows.Forms.Cursor.Position = point;
    };
    public Func<IntPtr, int, int, bool> PointerAtTarget = (window, x, y) =>
    {
        Point point = new Point(x, y);
        return Native.ClientToScreen(window, ref point) && System.Windows.Forms.Cursor.Position == point;
    };
    public Func<uint, bool> MouseButton = Native.SendMouseButton;
    public Func<int, bool> UserHoldingButton = button => (Native.GetAsyncKeyState(button == 1 ? 2 : 1) & 0x8000) != 0;
    public Func<IntPtr, uint, IntPtr, IntPtr, bool> Post = Native.PostMessage;
    public Func<int, CancellationToken, Task> Wait = (milliseconds, cancellation) => Task.Delay(milliseconds, cancellation);

    public bool ReleaseHeldInput()
    {
        if (pendingPostUp != 0)
        {
            bool sent = Post(pendingPostWindow, pendingPostUp, IntPtr.Zero, pendingPosition);
            pendingPostUp = 0;
            return sent;
        }
        if (pendingMouseUp == 0) return true;
        uint up = pendingMouseUp;
        if (!MouseButton(up) && !MouseButton(up)) return false;
        pendingMouseUp = 0;
        return true;
    }

    // mode: 0 = background messages, 1 = already-active game, 2 = explicit focus turns.
    public async Task<ClickOutcome> Deliver(IntPtr window, int x, int y, int button, bool twice, int mode, CancellationToken cancellation, Func<bool> enabled)
    {
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (!ReleaseHeldInput()) return new ClickOutcome(false, "Stopped: previous mouse release was rejected");
            if (!enabled()) return new ClickOutcome(false, "Stopped");
            if (!Valid(window, x, y)) return new ClickOutcome(false, "Skipped: missing/minimized window or position outside game");
            if (mode != 0)
            {
                if (UserHoldingButton(button)) return new ClickOutcome(false, "Skipped: mouse button is already held");
                if (Foreground() != window)
                {
                    if (mode != 2) return new ClickOutcome(false, "Waiting: game must be active");
                    if (!Focus(window)) return new ClickOutcome(false, "Skipped: Windows refused focus");
                    await Wait(300, cancellation);
                }
                if (!enabled() || Foreground() != window) return new ClickOutcome(false, "Skipped: focus changed before click");
            }
            for (int sequence = 0; sequence < (twice ? 2 : 1); sequence++)
            {
                cancellation.ThrowIfCancellationRequested();
                if (!enabled() || !Valid(window, x, y)) return new ClickOutcome(false, "Stopped or target changed");
                if (mode != 0 && (Foreground() != window || !Uncovered(window, x, y)))
                    return new ClickOutcome(false, "Skipped: game is inactive or another window covers the target");
                bool held = false, released = false;
                uint down = mode == 0 ? (button == 1 ? 0x204u : 0x201u) : (button == 1 ? 8u : 2u);
                uint up = mode == 0 ? (button == 1 ? 0x205u : 0x202u) : (button == 1 ? 16u : 4u);
                IntPtr position = new IntPtr((y << 16) | (x & 65535));
                try
                {
                    if (mode == 0)
                    {
                        uint message = sequence == 1 ? (button == 1 ? 0x206u : 0x203u) : down;
                        held = Post(window, message, new IntPtr(button == 1 ? 2 : 1), position);
                        if (held) { pendingPostUp = up; pendingPostWindow = window; pendingPosition = position; }
                    }
                    else
                    {
                        if (UserHoldingButton(button)) return new ClickOutcome(false, "Skipped: mouse button is already held");
                        MovePointer(window, x, y);
                        if (!enabled() || Foreground() != window || !Uncovered(window, x, y) || !PointerAtTarget(window, x, y))
                            return new ClickOutcome(false, "Skipped: target changed while moving pointer");
                        held = MouseButton(down);
                        if (held) pendingMouseUp = up;
                    }
                    if (!held) return new ClickOutcome(false, "Skipped: Windows input was rejected");
                    // At 10 FPS a frame lasts 100 ms. Allow a full frame for both press and release.
                    await Wait(130, cancellation);
                }
                finally
                {
                    if (held)
                    {
                        released = ReleaseHeldInput(); // Also safe if F8 already released it synchronously.
                    }
                }
                if (!released) return new ClickOutcome(false, "Skipped: mouse release was rejected");
                if (!enabled() || (mode != 0 && Foreground() != window)) return new ClickOutcome(false, "Stopped or focus changed during press");
                if (mode != 0 && (!PointerAtTarget(window, x, y) || !Uncovered(window, x, y))) return new ClickOutcome(false, "Skipped: pointer or target changed during press");
                if (twice && sequence == 0) await Wait(120, cancellation);
            }
            return new ClickOutcome(true, mode == 0 ? "Background messages sent; verify in-game" : "Mouse sequence sent; verify in-game");
        }
        catch (OperationCanceledException) { return new ClickOutcome(false, "Stopped"); }
    }
}
