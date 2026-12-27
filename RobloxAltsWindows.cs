// RobloxAltsWindows - local Roblox account launcher. See README.md and license notices.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

public static class Twilight
{
    internal static readonly Icon AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    public static readonly Color Background = Color.FromArgb(13, 10, 22);
    public static readonly Color Surface = Color.FromArgb(24, 18, 36);
    public static readonly Color Input = Color.FromArgb(17, 12, 28);
    public static readonly Color Text = Color.FromArgb(239, 232, 255);
    public static readonly Color Lavender = Color.FromArgb(192, 170, 224);
    public static readonly Color Violet = Color.FromArgb(152, 83, 245);
    public static readonly Color Border = Color.FromArgb(68, 43, 92);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int length);
    public static void DarkTitleBar(Form form)
    {
        try
        {
            int on = 1;
            DwmSetWindowAttribute(form.Handle, 20, ref on, 4);
        }
        catch
        {
        }
    }

    public static GraphicsPath Round(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int diameter = radius * 2;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Apply(Control control)
    {
        control.BackColor = Surface;
        control.ForeColor = Text;
        if (control is Form)
        {
            control.BackColor = Background;
            ((Form)control).Icon = AppIcon;
        }
        var label = control as Label;
        if (label != null)
        {
            label.UseMnemonic = false;
            if (label.Text.StartsWith("01  /") || label.Text.StartsWith("02  /"))
                label.ForeColor = Color.FromArgb(207, 170, 255);
            else
                label.ForeColor = Lavender;
        }

        var input = control as TextBox;
        if (input != null)
        {
            input.BackColor = Input;
            input.BorderStyle = BorderStyle.FixedSingle;
        }

        var number = control as NumericUpDown;
        if (number != null)
        {
            number.BackColor = Input;
            number.BorderStyle = BorderStyle.FixedSingle;
        }

        var combo = control as ComboBox;
        if (combo != null)
        {
            combo.BackColor = Input;
            combo.FlatStyle = FlatStyle.Flat;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.DrawItem += delegate (object sender, DrawItemEventArgs e)
            {
                bool selected = (e.State & DrawItemState.Selected) != 0;
                using (var brush = new SolidBrush(selected ? Color.FromArgb(66, 35, 102) : Input))
                    e.Graphics.FillRectangle(brush, e.Bounds);
                if (e.Index >= 0)
                    TextRenderer.DrawText(e.Graphics, combo.Items[e.Index].ToString(), combo.Font, e.Bounds, Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            };
        }

        var check = control as CheckBox;
        if (check != null)
        {
            check.FlatStyle = FlatStyle.Flat;
            check.ForeColor = Lavender;
        }

        var button = control as Button;
        if (button != null)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            bool primary = button.Text == "Add account" || button.Text == "Launch selected" || button.Text == "Start clicking" || button.Text == "Save signed-in account";
            button.BackColor = primary ? Color.FromArgb(109, 48, 195) : Color.FromArgb(43, 29, 63);
            if (button.Text.StartsWith("STOP ALL") || button.Text.StartsWith("Reset Roblox"))
                button.BackColor = Color.FromArgb(91, 30, 74);
            button.ForeColor = Text;
            button.UseVisualStyleBackColor = false;
        }

        foreach (Control child in control.Controls)
            Apply(child);
    }

    public static void GroupCards(FlowLayoutPanel content)
    {
        Control[] children = content.Controls.Cast<Control>().ToArray();
        content.Controls.Clear();
        TwilightCard card = null;
        FlowLayoutPanel inner = null;
        foreach (Control child in children)
        {
            if (card == null || (child is Label && child.Text.StartsWith("02  /")))
            {
                inner = new FlowLayoutPanel
                {
                    Location = new Point(16, 16),
                    Width = 768,
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    Margin = Padding.Empty
                };
                card = new TwilightCard
                {
                    Width = 800,
                    Height = 32,
                    Padding = new Padding(16),
                    Margin = new Padding(0, 0, 0, 14)
                };
                card.Controls.Add(inner);
                content.Controls.Add(card);
            }

            inner.Controls.Add(child);
            card.Height += child.Height + child.Margin.Vertical;
        }

        content.SizeChanged += delegate
        {
            FitPage(content);
        };
        FitPage(content);
    }

    public static void FitPage(FlowLayoutPanel page)
    {
        if (page.Tag is bool && (bool)page.Tag)
            return;
        page.Tag = true;
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int width = Math.Min(1100, Math.Max(240, page.ClientSize.Width - page.Padding.Horizontal - (page.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0) - 6));
                foreach (TwilightCard card in page.Controls.OfType<TwilightCard>())
                {
                    card.Width = width;
                    var inner = card.Controls.OfType<FlowLayoutPanel>().First();
                    int available = Math.Max(200, width - 32);
                    inner.Width = available;
                    foreach (Control section in inner.Controls)
                    {
                        var row = section as FlowLayoutPanel;
                        if (row != null)
                        {
                            row.Width = available - row.Margin.Horizontal;
                            row.WrapContents = true;
                            row.SuspendLayout();
                            foreach (Control field in row.Controls)
                            {
                                if (!(field.Tag is int))
                                    field.Tag = field.Width;
                                int originalWidth = (int)field.Tag;
                                field.Width = Math.Min(originalWidth, Math.Max(80, row.Width - field.Margin.Horizontal));
                                if (field is TextBox)
                                    field.Width = row.Width >= 430 ? row.Width - 198 : row.Width - 6;
                                if (field is CheckBox)
                                    field.Height = Math.Max(25, TextRenderer.MeasureText(field.Text, field.Font, new Size(Math.Max(40, field.Width - 25), 0), TextFormatFlags.WordBreak).Height + 5);
                            }

                            row.ResumeLayout(true);
                            row.PerformLayout();
                            row.Height = Math.Max(36, row.Controls.Cast<Control>().Select(c => c.Bottom + c.Margin.Bottom + 2).DefaultIfEmpty(36).Max());
                        }
                        else
                        {
                            section.Width = available - section.Margin.Horizontal;
                            if (section is Label)
                                section.Height = Math.Max(28, TextRenderer.MeasureText(section.Text, section.Font, new Size(Math.Max(80, section.Width), 0), TextFormatFlags.WordBreak).Height + 8);
                        }
                    }

                    inner.PerformLayout();
                    inner.Height = inner.Controls.Cast<Control>().Select(c => c.Bottom + c.Margin.Bottom).DefaultIfEmpty(0).Max();
                    card.Height = inner.Height + 32;
                }

                page.PerformLayout();
            }
        }
        finally
        {
            page.Tag = false;
        }
    }
}

public class TwilightButton : Button
{
    bool hover;
    public TwilightButton()
    {
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent == null ? Twilight.Surface : Parent.BackColor);
        Color fill = Enabled ? (hover ? ControlPaint.Light(BackColor, 0.12f) : BackColor) : Color.FromArgb(35, 28, 47);
        using (var path = Twilight.Round(new Rectangle(1, 1, Math.Max(1, Width - 3), Math.Max(1, Height - 3)), 7))
        using (var brush = new SolidBrush(fill))
        using (var border = new Pen(Focused ? Twilight.Violet : Twilight.Border))
        {
            e.Graphics.FillPath(brush, path);
            e.Graphics.DrawPath(border, path);
        }

        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : Twilight.Lavender, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

public class TwilightCard : Panel
{
    public TwilightCard()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Twilight.Round(new Rectangle(0, 0, Width - 1, Height - 1), 10))
        using (var border = new Pen(Twilight.Border))
            e.Graphics.DrawPath(border, path);
    }
}

public class TwilightBanner : Panel
{
    public TwilightBanner()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using (var gradient = new LinearGradientBrush(ClientRectangle, Color.FromArgb(27, 13, 48), Color.FromArgb(91, 26, 152), 8f))
            e.Graphics.FillRectangle(gradient, ClientRectangle);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var glow = new SolidBrush(Color.FromArgb(27, 182, 94, 255)))
            e.Graphics.FillEllipse(glow, Width - 430, -205, 590, 345);
        using (var mist = new SolidBrush(Color.FromArgb(25, 13, 5, 33)))
            e.Graphics.FillEllipse(mist, Width / 3, 56, Width, 110);
        using (var edge = new Pen(Color.FromArgb(87, 46, 124)))
            e.Graphics.DrawLine(edge, 0, Height - 1, Width, Height - 1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var title = new Font("Segoe UI Semibold", Width < 800 ? 16 : 19))
        using (var subtitle = new Font("Segoe UI", 8))
        using (var foreground = new SolidBrush(Twilight.Text))
        using (var muted = new SolidBrush(Color.FromArgb(199, 170, 229)))
        {
            e.Graphics.DrawString("RobloxAltsWindows", title, foreground, 20, 8);
            e.Graphics.DrawString("TWILIGHT  /  ACCOUNTS & AUTOMATION", subtitle, muted, 23, 43);
            string hint = "F8   STOP ALL CLICKS";
            SizeF size = e.Graphics.MeasureString(hint, subtitle);
            if (Width >= 560)
                e.Graphics.DrawString(hint, subtitle, foreground, Width - size.Width - 20, 28);
        }
    }
}

public class QuietTestForm : Form
{
    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }
}

public class Account
{
    public long Id;
    public string Name, Cookie;
    public long Place;
    public decimal Interval = 1000;
    public int X = 100, Y = 100, Repeat = 0, Button = 0;
    public bool Double = true, Current = false, Foreground = false, Rejoin = false;
    public int ClickOptionsVersion;
    public bool IncludeInOverview = true, OverlayEnabled = true;
    public bool LightGame = true;
    public int GamePresetVersion;
    public bool TakeTurns;
    public int LinkedProcessId;
    public long LinkedProcessStartedUtcTicks;
    [ScriptIgnore]
    public Process Process;
    [ScriptIgnore]
    public bool GraphicsRestoredAfterExit;
    [ScriptIgnore]
    public int ClickRevision, SkippedClicks;
    [ScriptIgnore]
    public string DeliveryStatus = "Stopped";
    [ScriptIgnore]
    public bool Clicking, WantRun, Launching, PreparingRejoin;
    [ScriptIgnore]
    public int Count, Failures;
    [ScriptIgnore]
    public DateTime NextClick, NextLaunch, Started;
    [ScriptIgnore]
    public string LaunchStatus = "Saved";
    public override string ToString()
    {
        return Name;
    }
}

public static class Store
{
    public static string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RobloxAltsWindows");
    public static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    public static byte[] Seal(byte[] data)
    {
        return ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
    }

    public static byte[] Open(byte[] data)
    {
        return ProtectedData.Unprotect(data, null, DataProtectionScope.CurrentUser);
    }

    public static List<Account> Load()
    {
        string p = Path.Combine(Root, "accounts.dat");
        if (!File.Exists(p)) return new List<Account>();
        var accounts = Json.Deserialize<List<Account>>(Encoding.UTF8.GetString(Open(File.ReadAllBytes(p))));
        if (accounts == null) throw new InvalidDataException("Saved accounts could not be read.");
        foreach (var account in accounts)
        {
            if (account.GamePresetVersion < 1)
            {
                account.LightGame = true;
                account.GamePresetVersion = 1;
            }
            if (account.ClickOptionsVersion < 1)
            {
                account.Double = true;
                account.ClickOptionsVersion = 1;
            }
        }
        return accounts;
    }

    public static void Save(List<Account> accounts)
    {
        foreach (var account in accounts)
        {
            if (account.ClickOptionsVersion < 1) account.ClickOptionsVersion = 1;
            if (account.GamePresetVersion < 1) account.GamePresetVersion = 1;
        }
        Directory.CreateDirectory(Root);
        string p = Path.Combine(Root, "accounts.dat"), t = p + ".tmp";
        File.WriteAllBytes(t, Seal(Encoding.UTF8.GetBytes(Json.Serialize(accounts))));
        if (File.Exists(p))
            File.Replace(t, p, null);
        else
            File.Move(t, p);
    }
}

public static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct MouseInput
    {
        public int X, Y;
        public uint Data, Flags, Time;
        public UIntPtr Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct MouseInputEvent
    {
        public uint Type;
        public MouseInput Mouse;
    }
    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint count, MouseInputEvent[] events, int size);
    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int key);
    public static bool SendMouseButton(uint flags)
    {
        return SendInput(1, new[] { new MouseInputEvent { Mouse = new MouseInput { Flags = flags } } }, Marshal.SizeOf(typeof(MouseInputEvent))) == 1;
    }
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")]
    public static extern bool ShowWindowAsync(IntPtr window, int command);
    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    delegate bool WindowCallback(IntPtr window, IntPtr parameter);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(WindowCallback callback, IntPtr parameter);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr window);
    public static bool HasVisibleWindow(int id)
    {
        bool found = false;
        EnumWindows((window, parameter) =>
        {
            uint owner;
            GetWindowThreadProcessId(window, out owner);
            if (owner == (uint)id && IsWindowVisible(window))
            {
                found = true;
                return false;
            }

            return true;
        }, IntPtr.Zero);
        return found;
    }

    [StructLayout(LayoutKind.Sequential)]
    class MemoryStatus
    {
        public uint Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)), Load;
        public ulong TotalPhysical, AvailablePhysical, TotalPage, AvailablePage, TotalVirtual, AvailableVirtual, AvailableExtended;
    }

    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx([In, Out] MemoryStatus status);
    public static long AvailableMemoryMB()
    {
        var status = new MemoryStatus();
        return GlobalMemoryStatusEx(status) ? (long)(status.AvailablePhysical / 1048576) : 0;
    }

    public static long AvailableCommitMB()
    {
        var status = new MemoryStatus();
        return GlobalMemoryStatusEx(status) ? (long)(status.AvailablePage / 1048576) : 0;
    }

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    public static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")]
    public static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll")]
    public static extern bool ClientToScreen(IntPtr h, ref Point p);
    [DllImport("user32.dll")]
    public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
    [DllImport("user32.dll")]
    public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    public static extern bool GetClientRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")]
    public static extern bool ScreenToClient(IntPtr h, ref Point p);
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")]
    public static extern bool GetWindowPlacement(IntPtr window, ref WindowPlacement placement);
    [DllImport("user32.dll")]
    public static extern bool SetWindowPlacement(IntPtr window, ref WindowPlacement placement);
    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")]
    public static extern bool IsHungAppWindow(IntPtr window);
    [DllImport("user32.dll")]
    public static extern bool PostThreadMessage(uint threadId, uint message, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")]
    public static extern uint GetCurrentThreadId();
    [StructLayout(LayoutKind.Sequential)]
    public struct WindowPlacement
    {
        public uint Length, Flags, ShowCommand;
        public Point MinPosition, MaxPosition;
        public Rect NormalPosition;
    }

    public static bool PlaceWindowAsync(IntPtr window, Rectangle bounds)
    {
        // Avoid the standard WM_GETMINMAXINFO clamp on compact placement.
        // Keep WM_WINDOWPOSCHANGED / WM_SIZE so the game can resize its renderer.
        const uint asyncNoActivateNoZOrder = 0x4000 | 0x10 | 0x4;
        const uint noSendChanging = 0x0400;
        if (bounds.Width < 160 || bounds.Height < 120) return false;
        return SetWindowPos(window, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height,
            asyncNoActivateNoZOrder | noSendChanging);
    }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint key);
    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr h, int id);
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    public static IntPtr Window(Account a)
    {
        try
        {
            if (a.Process == null || a.Process.HasExited)
                return IntPtr.Zero;
            a.Process.Refresh();
            return a.Process.MainWindowHandle;
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    public static bool RealClick(IntPtr h, int x, int y, int button, bool twice)
    {
        Rect r;
        if (h == IntPtr.Zero || IsIconic(h) || !GetClientRect(h, out r) || x < 0 || y < 0 || x >= r.Right || y >= r.Bottom)
            return false;
        if (GetForegroundWindow() != h)
            return false;
        Point p = new Point(x, y);
        if (!ClientToScreen(h, ref p))
            return false;
        if (!IsTargetAtPoint(h, p))
            return false;
        Cursor.Position = p;
        for (int i = 0; i < (twice ? 2 : 1); i++)
        {
            if (GetForegroundWindow() != h || !IsTargetAtPoint(h, p))
                return false;
            mouse_event(button == 1 ? 8u : 2u, 0, 0, 0, UIntPtr.Zero);
            mouse_event(button == 1 ? 16u : 4u, 0, 0, 0, UIntPtr.Zero);
        }

        return true;
    }

    public static bool IsTargetAtPoint(IntPtr target, Point screenPoint)
    {
        if (target == IntPtr.Zero)
            return false;
        IntPtr actual = WindowFromPoint(screenPoint);
        return actual != IntPtr.Zero && GetAncestor(actual, 2) == target;
    }

    public static bool Click(IntPtr h, int x, int y, int button, bool twice)
    {
        Rect r;
        if (h == IntPtr.Zero || IsIconic(h) || !GetClientRect(h, out r) || x < 0 || y < 0 || x >= r.Right || y >= r.Bottom)
            return false;
        IntPtr pos = new IntPtr((y << 16) | (x & 65535));
        uint down = button == 1 ? 0x204u : 0x201u, up = button == 1 ? 0x205u : 0x202u;
        int flag = button == 1 ? 2 : 1;
        bool ok = PostMessage(h, down, new IntPtr(flag), pos) && PostMessage(h, up, IntPtr.Zero, pos);
        if (twice)
            ok = PostMessage(h, button == 1 ? 0x206u : 0x203u, new IntPtr(flag), pos) && PostMessage(h, up, IntPtr.Zero, pos) && ok;
        return ok;
    }
}

public sealed class RobloxClientInfo
{
    public int Id;
    public long Started;
    public string Path;
    public bool Visible, IdleTray;
}

public static class RobloxSession
{
    public const string LockName = "ROBLOX_singletonEvent";
    public static bool TryReserve(string name, out Mutex lease, out string error)
    {
        lease = null;
        error = null;
        try
        {
            bool created;
            var candidate = new Mutex(false, name, out created);
            if (!created)
            {
                candidate.Dispose();
                error = "Another launcher already owns the multi-window lock.";
                return false;
            }

            lease = candidate;
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            error = "Windows denied access to the Roblox launch lock.";
        }
        catch
        {
            error = "Roblox's launch lock is still in use.";
        }

        return false;
    }

    internal static bool IdleEligible(bool sameSession, bool verified, bool visible, bool trayArgument, bool playArgument, double ageSeconds, long memoryMB)
    {
        return sameSession && verified && !visible && trayArgument && !playArgument && ageSeconds >= 5 && memoryMB > 0 && memoryMB <= 320;
    }

    public static List<RobloxClientInfo> Inspect()
    {
        var result = new List<RobloxClientInfo>();
        int session;
        using (var current = Process.GetCurrentProcess())
            session = current.SessionId;
        string ownerSid;
        using (var identity = System.Security.Principal.WindowsIdentity.GetCurrent())
            ownerSid = identity.User.Value;
        foreach (var process in Process.GetProcessesByName("RobloxPlayerBeta"))
        {
            using (process)
            {
                try
                {
                    if (process.SessionId != session || process.HasExited)
                        continue;
                    using (var record = new ManagementObject("Win32_Process.Handle='" + process.Id + "'"))
                    {
                        record.Options.Timeout = TimeSpan.FromSeconds(2);
                        record.Get();
                        using (var owner = record.InvokeMethod("GetOwnerSid", null, null))
                        {
                            if (owner == null || Convert.ToUInt32(owner["ReturnValue"]) != 0 || Convert.ToString(owner["Sid"]) != ownerSid)
                                continue;
                        }

                        string path = Convert.ToString(record["ExecutablePath"]), arguments = Convert.ToString(record["CommandLine"]);
                        bool verified = !string.IsNullOrEmpty(path) && Trust.Roblox(path);
                        if (!verified)
                            continue;
                        bool visible = Native.HasVisibleWindow(process.Id);
                        bool tray = arguments.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Any(a => a.Trim('"').Equals("--launch-to-tray", StringComparison.OrdinalIgnoreCase));
                        bool play = arguments.IndexOf("launchmode:play", StringComparison.OrdinalIgnoreCase) >= 0 || arguments.IndexOf("gameinfo:", StringComparison.OrdinalIgnoreCase) >= 0;
                        long started = process.StartTime.ToUniversalTime().Ticks;
                        result.Add(new RobloxClientInfo { Id = process.Id, Started = started, Path = path, Visible = visible, IdleTray = IdleEligible(true, verified, visible, tray, play, (DateTime.UtcNow - process.StartTime.ToUniversalTime()).TotalSeconds, process.WorkingSet64 / 1048576) });
                    }
                }
                catch
                {
                }
            }
        }

        return result;
    }

    public static bool SameProcess(RobloxClientInfo client, Process process)
    {
        try
        {
            return process.Id == client.Id && !process.HasExited && process.ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) && process.StartTime.ToUniversalTime().Ticks == client.Started;
        }
        catch
        {
            return false;
        }
    }

    public static int CloseIdle(IEnumerable<RobloxClientInfo> candidates)
    {
        int closed = 0;
        foreach (var client in candidates.Where(c => c.IdleTray && !c.Visible))
        {
            try
            {
                using (var process = Process.GetProcessById(client.Id))
                {
                    process.Refresh();
                    if (!SameProcess(client, process) || Native.HasVisibleWindow(client.Id) || process.WorkingSet64 > 320L * 1048576)
                        continue;
                    process.Kill();
                    closed++;
                }
            }
            catch
            {
            }
        }

        return closed;
    }
}

public static class Api
{
    public static long Place(string text)
    {
        long id;
        Uri u;
        if (long.TryParse(text, out id) && id > 0)
            return id;
        if (Uri.TryCreate(text, UriKind.Absolute, out u) && u.Scheme == "https" && u.IsDefaultPort && u.UserInfo.Length == 0 && (u.Host == "roblox.com" || u.Host == "www.roblox.com"))
        {
            Match m = Regex.Match(u.AbsolutePath, @"^/games/(\d+)(/|$)");
            if (m.Success && long.TryParse(m.Groups[1].Value, out id) && id > 0)
                return id;
        }

        throw new Exception("Enter a positive place ID or a full https://www.roblox.com/games/... link. Share and private-server links are not supported yet.");
    }

    static HttpClient Client(string cookie)
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        };
        var c = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(25)
        };
        c.DefaultRequestHeaders.Add("Cookie", ".ROBLOSECURITY=" + cookie);
        c.DefaultRequestHeaders.Add("User-Agent", "RobloxAltsWindows/0.1");
        return c;
    }

    public static async Task<Account> Identify(string cookie)
    {
        using (var c = Client(cookie))
        using (var r = await c.GetAsync("https://users.roblox.com/v1/users/authenticated"))
        {
            if (!r.IsSuccessStatusCode)
                throw new Exception("Roblox did not accept this sign-in. Sign in again.");
            var d = Store.Json.Deserialize<Dictionary<string, object>>(await r.Content.ReadAsStringAsync());
            return new Account
            {
                Id = Convert.ToInt64(d["id"]),
                Name = Convert.ToString(d["name"]),
                Cookie = cookie
            };
        }
    }

    public static async Task<string> Ticket(Account a)
    {
        return await Ticket(a, CancellationToken.None);
    }

    public static async Task<string> Ticket(Account a, CancellationToken cancellation)
    {
        using (var c = Client(a.Cookie))
        {
            c.DefaultRequestHeaders.Referrer = new Uri("https://www.roblox.com/");
            c.DefaultRequestHeaders.Add("Origin", "https://www.roblox.com");
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using (var body = new StringContent("{}", Encoding.UTF8, "application/json"))
                using (var r = await c.PostAsync("https://auth.roblox.com/v1/authentication-ticket/", body, cancellation))
                {
                    IEnumerable<string> values;
                    if (r.StatusCode == HttpStatusCode.Forbidden && attempt == 0 && r.Headers.TryGetValues("x-csrf-token", out values))
                    {
                        c.DefaultRequestHeaders.Remove("x-csrf-token");
                        c.DefaultRequestHeaders.Add("x-csrf-token", values.First());
                        continue;
                    }

                    if (r.IsSuccessStatusCode && r.Headers.TryGetValues("rbx-authentication-ticket", out values))
                        return values.First();
                    throw new Exception("Roblox refused the launch ticket (HTTP " + (int)r.StatusCode + "). Sign in again or launch from Roblox if verification is required.");
                }
            }
        }

        throw new Exception("Could not request a launch ticket.");
    }

    public static string LaunchUri(string ticket, long place)
    {
        return "roblox-player:1+launchmode:play+gameinfo:" + Uri.EscapeDataString(ticket) + "+launchtime:" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "+placelauncherurl:" + Uri.EscapeDataString("https://www.roblox.com/Game/PlaceLauncher.ashx?request=RequestGame&placeId=" + place + "&isPlayTogetherGame=false") + "+robloxLocale:en_us+gameLocale:en_us+channel:+LaunchExp:InApp";
    }

    public static long PlaceFromPlayerLink(string text)
    {
        if (text == null || !text.StartsWith("roblox-player:", StringComparison.OrdinalIgnoreCase))
            return 0;
        string part = text.Split('+').FirstOrDefault(p => p.StartsWith("placelauncherurl:", StringComparison.OrdinalIgnoreCase));
        if (part == null)
            return 0;
        Uri url;
        if (!Uri.TryCreate(Uri.UnescapeDataString(part.Substring("placelauncherurl:".Length)), UriKind.Absolute, out url) || url.Scheme != "https" || !url.IsDefaultPort || url.UserInfo.Length != 0 || url.Host != "www.roblox.com" || !url.AbsolutePath.Equals("/Game/PlaceLauncher.ashx", StringComparison.OrdinalIgnoreCase))
            return 0;
        Match match = Regex.Match(url.Query, @"(?:^|[?&])placeId=(\d+)(?:&|$)");
        long place;
        return match.Success && long.TryParse(match.Groups[1].Value, out place) && place > 0 ? place : 0;
    }

    public static string Player()
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Classes\roblox-player\shell\open\command"))
        {
            if (k != null)
            {
                var m = Regex.Match(Convert.ToString(k.GetValue("")), "^\"([^\"]+RobloxPlayerBeta\\.exe)\"", RegexOptions.IgnoreCase);
                if (m.Success && File.Exists(m.Groups[1].Value))
                    return m.Groups[1].Value;
            }
        }

        throw new Exception("Roblox Player was not found. Install and launch Roblox normally once, then reopen RobloxAltsWindows.");
    }
}

public class Login : Form
{
    WebView2 web = new WebView2();
    Button done = new TwilightButton
    {
        Text = "Save signed-in account",
        Dock = DockStyle.Bottom,
        Height = 44
    };
    string profile;
    public Account Account;
    public Login()
    {
        Text = "Sign in on Roblox — RobloxAltsWindows";
        Width = 1020;
        Height = 760;
        web.Dock = DockStyle.Fill;
        Controls.Add(web);
        Controls.Add(done);
        Twilight.Apply(this);
        done.Enabled = false;
        Shown += async delegate
        {
            Twilight.DarkTitleBar(this);
            try
            {
                profile = Path.Combine(Store.Root, "login-" + Guid.NewGuid().ToString("N"));
                var env = await CoreWebView2Environment.CreateAsync(null, profile);
                await web.EnsureCoreWebView2Async(env);
                Configure(web.CoreWebView2);
                web.Source = new Uri("https://www.roblox.com/login");
                done.Enabled = true;
            }
            catch
            {
                MessageBox.Show("Could not open sign-in. Microsoft Edge WebView2 Runtime must be installed.");
                Close();
            }
        };
        done.Click += async delegate
        {
            done.Enabled = false;
            try
            {
                var cookies = await web.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com/");
                var cookie = cookies.FirstOrDefault(x => x.Name == ".ROBLOSECURITY");
                if (cookie == null)
                    throw new Exception("Finish signing in on Roblox first, then click Save.");
                Account = await Api.Identify(cookie.Value);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                done.Enabled = true;
            }
        };
    }

    public static bool Allowed(string text)
    {
        Uri u;
        return Uri.TryCreate(text, UriKind.Absolute, out u) && u.Scheme == "https" && u.IsDefaultPort && u.UserInfo.Length == 0 && (u.Host == "roblox.com" || u.Host.EndsWith(".roblox.com", StringComparison.OrdinalIgnoreCase) || u.Host == "accounts.google.com" || u.Host == "appleid.apple.com");
    }

    public static void Configure(CoreWebView2 browser)
    {
        browser.Settings.AreDevToolsEnabled = false;
        browser.Settings.IsPasswordAutosaveEnabled = false;
        browser.Settings.IsGeneralAutofillEnabled = false;
        browser.NewWindowRequested += (s, e) =>
        {
            e.Handled = true;
        };
        browser.DownloadStarting += (s, e) =>
        {
            e.Cancel = true;
        };
        browser.LaunchingExternalUriScheme += (s, e) =>
        {
            e.Cancel = true;
        };
        browser.PermissionRequested += (s, e) =>
        {
            e.State = CoreWebView2PermissionState.Deny;
            e.Handled = true;
        };
        browser.NavigationStarting += (s, e) =>
        {
            if (!Allowed(e.Uri))
                e.Cancel = true;
        };
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        try
        {
            if (web.CoreWebView2 != null)
                web.CoreWebView2.CookieManager.DeleteAllCookies();
        }
        catch
        { /* Disposal and scoped profile cleanup still run if the browser has exited. */
        }

        web.Dispose();
        if (profile != null)
        {
            string p = profile;
            Task.Run(async delegate
            {
                for (int i = 0; i < 8; i++)
                {
                    try
                    {
                        Directory.Delete(p, true);
                        break;
                    }
                    catch
                    {
                    }

                    await Task.Delay(500);
                }
            });
        }

        base.OnFormClosed(e);
    }
}

public static class BrowserPlayBridge
{
    public const string Script = @"(function () {
        if (window !== window.top || location.protocol !== 'https:' || !/^(www\.)?roblox\.com$/i.test(location.hostname)) return;
        document.addEventListener('click', function (event) {
            if (!event.isTrusted) return;
            var match = location.pathname.match(/^\/games\/(\d+)(?:\/|$)/);
            if (!match || !(event.target instanceof Element)) return;
            var button = event.target.closest('button, a');
            if (!button) return;
            if (!button.matches('.game-play-button, .btn-common-play-game-lg, .btn-common-play-game, button[data-testid=""play-button""], button[aria-label=""Play""], button[aria-label=""Play Game""]') && !button.closest('#game-details-play-button-container')) return;
            event.preventDefault(); event.stopPropagation(); event.stopImmediatePropagation();
            window.chrome.webview.postMessage('play:' + match[1]);
        }, true);
    })();";
    public static bool TryRead(string source, string message, out long place)
    {
        place = 0;
        long requested;
        if (message == null || !message.StartsWith("play:", StringComparison.Ordinal) || !long.TryParse(message.Substring(5), out requested) || requested <= 0)
            return false;
        try
        {
            if (Api.Place(source) != requested)
                return false;
        }
        catch
        {
            return false;
        }

        place = requested;
        return true;
    }

    public static async Task Install(CoreWebView2 browser, Action<long> launch)
    {
        browser.WebMessageReceived += delegate (object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                long place;
                if (TryRead(e.Source, e.TryGetWebMessageAsString(), out place))
                    launch(place);
            }
            catch
            {
            }
        };
        await browser.AddScriptToExecuteOnDocumentCreatedAsync(Script);
    }
}

public class AccountBrowser : Form
{
    Account account;
    Func<Account, long, CancellationToken, Task> launch;
    readonly CancellationTokenSource lifetime = new CancellationTokenSource();
    CoreWebView2Environment browserEnvironment;
    readonly TaskCompletionSource<bool> browserExited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    bool browserClosed;
    internal bool DiagnosticMode;
    internal Func<CoreWebView2, Task> InitializeOverride;
    internal Task Initialization = Task.FromResult(true);
    internal bool InitializationStarted;
    internal Task ProfileCleanup = Task.FromResult(true);
    protected override bool ShowWithoutActivation { get { return DiagnosticMode; } }
    WebView2 web = new WebView2
    {
        Dock = DockStyle.Fill
    };
    Label message = new Label
    {
        Dock = DockStyle.Bottom,
        Height = 48,
        Padding = new Padding(10),
        Text = "Choose a game, then use the purple Play button below. Roblox is already installed."
    };
    Button play = new TwilightButton
    {
        Text = "Play this game as this account",
        Dock = DockStyle.Bottom,
        Height = 42
    };
    string profile;
    bool busy;
    public AccountBrowser(Account saved, Func<Account, long, CancellationToken, Task> onLaunch)
    {
        account = saved;
        launch = onLaunch;
        Text = account.Name + " — choose a Roblox game";
        Size = new Size(960, 720);
        MinimumSize = new Size(600, 460);
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        message.Dock = DockStyle.Fill;
        web.Dock = DockStyle.Fill;
        play.Dock = DockStyle.Fill;
        layout.Controls.Add(message, 0, 0);
        layout.Controls.Add(web, 0, 1);
        layout.Controls.Add(play, 0, 2);
        Controls.Add(layout);
        Twilight.Apply(this);
        play.Enabled = false;
        Shown += delegate { InitializationStarted = true; Initialization = InitializeBrowser(); };
        play.Click += delegate
        {
            try
            {
                LaunchGame(Api.Place(web.Source == null ? "" : web.Source.AbsoluteUri));
            }
            catch
            {
                message.Text = "Open a game's details page on Roblox first, then click Play this game.";
            }
        };
        Activated += delegate { SetMemoryTarget(false); };
        Deactivate += delegate { SetMemoryTarget(true); };
        Resize += delegate { UpdateBrowserVisibility(); };
    }

    async Task InitializeBrowser()
    {
        if (browserClosed) return;
        Twilight.DarkTitleBar(this);
        try
        {
            profile = Path.Combine(Store.Root, "browser-" + Guid.NewGuid().ToString("N"));
            var environment = await CoreWebView2Environment.CreateAsync(null, profile);
            browserEnvironment = environment;
            environment.BrowserProcessExited += BrowserProcessExited;
            if (browserClosed) return;
            await web.EnsureCoreWebView2Async(environment);
            if (browserClosed) return;
            Login.Configure(web.CoreWebView2);
            await BrowserPlayBridge.Install(web.CoreWebView2, LaunchGame);
            if (browserClosed) return;
            web.CoreWebView2.DownloadStarting += delegate (object sender, CoreWebView2DownloadStartingEventArgs e)
            {
                e.Cancel = true;
                if (!busy)
                    message.Text = "Roblox is installed. Close the website's download popup and use the purple Play button below.";
            };
            if (InitializeOverride == null)
                SetSession(web.CoreWebView2, account);
            web.NavigationStarting += delegate (object sender, CoreWebView2NavigationStartingEventArgs e)
            {
                long place = Api.PlaceFromPlayerLink(e.Uri);
                if (place > 0)
                {
                    e.Cancel = true;
                    LaunchGame(place);
                }
            };
            web.CoreWebView2.LaunchingExternalUriScheme += delegate (object sender, CoreWebView2LaunchingExternalUriSchemeEventArgs e)
            {
                e.Cancel = true;
                long place = Api.PlaceFromPlayerLink(e.Uri);
                if (place > 0)
                    LaunchGame(place);
            };
            if (InitializeOverride != null)
                await InitializeOverride(web.CoreWebView2);
            else
                web.Source = new Uri(account.Place > 0 ? "https://www.roblox.com/games/" + account.Place + "/" : "https://www.roblox.com/home");
            if (browserClosed) return;
            play.Enabled = true;
            UpdateBrowserVisibility();
        }
        catch
        {
            if (!browserClosed)
                message.Text = "Could not open this account's browser. Check WebView2 and sign in to this account again.";
        }
    }

    bool suspendPending;
    internal async void UpdateBrowserVisibility()
    {
        if (browserClosed || IsDisposed || web.IsDisposed) return;
        bool minimized = WindowState == FormWindowState.Minimized;
        SetMemoryTarget(minimized || !ContainsFocus);
        try
        {
            var core = web.CoreWebView2;
            if (core == null) return;
            web.Visible = !minimized;
            if (!minimized)
            {
                if (core.IsSuspended) core.Resume();
                return;
            }
            if (suspendPending || core.IsSuspended) return;
            suspendPending = true;
            try
            {
                await core.TrySuspendAsync();
                if (!browserClosed && !IsDisposed && WindowState != FormWindowState.Minimized && core.IsSuspended)
                    core.Resume();
            }
            finally { suspendPending = false; }
        }
        catch { /* Suspension is optional and may race browser disposal. */ }
    }

    internal void SetMemoryTarget(bool inactive)
    {
        try
        {
            if (!browserClosed && web.CoreWebView2 != null)
                web.CoreWebView2.MemoryUsageTargetLevel = inactive ? CoreWebView2MemoryUsageTargetLevel.Low : CoreWebView2MemoryUsageTargetLevel.Normal;
        }
        catch { /* Older runtimes can continue without this optional hint. */ }
    }

    async void LaunchGame(long place)
    {
        if (busy || browserClosed || IsDisposed)
            return;
        busy = true;
        play.Enabled = false;
        message.BackColor = Twilight.Surface;
        message.Text = "Checking this account and requesting its game launch...";
        try
        {
            var cookies = await web.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com/");
            var cookie = cookies.FirstOrDefault(c => c.Name == ".ROBLOSECURITY");
            if (cookie == null)
                throw new InvalidOperationException("Sign in to the expected account on Roblox first.");
            var identified = await Api.Identify(cookie.Value);
            if (browserClosed || IsDisposed || Disposing)
                return;
            if (identified.Id != account.Id)
                throw new InvalidOperationException("This browser is signed into another account. Sign in as " + account.Name + " before launching.");
            account.Cookie = cookie.Value;
            await launch(account, place, lifetime.Token);
            if (!IsDisposed && account.Process != null)
            {
                message.Text = "Starting Roblox. This game-selection browser will close when its game window is ready.";
                for (int attempt = 0; attempt < 40 && !IsDisposed; attempt++)
                {
                    if (Native.Window(account) != IntPtr.Zero)
                    {
                        Close();
                        return;
                    }

                    await Task.Delay(250);
                }

                if (!IsDisposed)
                    message.Text = "Launch requested; the game window is not ready yet. Check the launcher status.";
            }
            else if (!IsDisposed)
                message.Text = "The game did not start. Check the launcher's status message.";
        }
        catch (InvalidOperationException ex)
        {
            if (!IsDisposed)
            {
                message.BackColor = Color.FromArgb(69, 29, 52);
                message.Text = ex.Message;
            }
        }
        catch
        {
            if (!browserClosed)
                message.Text = "Could not launch. Check your connection and account sign-in, then try again.";
        }
        finally
        {
            busy = false;
            if (!play.IsDisposed)
                play.Enabled = true;
        }
    }

    public static void SetSession(CoreWebView2 browser, Account saved)
    {
        var cookie = browser.CookieManager.CreateCookie(".ROBLOSECURITY", saved.Cookie, ".roblox.com", "/");
        cookie.IsSecure = true;
        cookie.IsHttpOnly = true;
        browser.CookieManager.AddOrUpdateCookie(cookie);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !browserClosed)
        {
            browserClosed = true;
            lifetime.Cancel();
            try
            {
                if (web.CoreWebView2 != null)
                    web.CoreWebView2.CookieManager.DeleteAllCookies();
            }
            catch { }
            base.Dispose(disposing);
            ProfileCleanup = CleanupProfile();
            return;
        }
        base.Dispose(disposing);
    }

    async Task CleanupProfile()
    {
        // Environment creation can finish after Close. Wait before removing our own profile.
        await Initialization;
        lifetime.Dispose();
        if (browserEnvironment != null)
        {
            await Task.WhenAny(browserExited.Task, Task.Delay(5000));
            browserEnvironment.BrowserProcessExited -= BrowserProcessExited;
            browserEnvironment = null;
        }
        if (profile != null)
        {
            string path = profile;
            await Task.Run(async delegate
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    try
                    {
                        if (Directory.Exists(path))
                            Directory.Delete(path, true);
                        break;
                    }
                    catch
                    {
                    }

                    await Task.Delay(400);
                }
            });
        }

    }

    void BrowserProcessExited(object sender, CoreWebView2BrowserProcessExitedEventArgs e)
    {
        browserExited.TrySetResult(true);
    }
}

public class ClickerOverlay : Form
{
    Account account;
    Action save, toggle;
    FlowLayoutPanel settings = new FlowLayoutPanel
    {
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        Dock = DockStyle.Fill,
        AutoScroll = true,
        Padding = new Padding(8)
    };
    Label state = new Label
    {
        Text = "Stopped · F8 stops all clickers",
        Width = 310,
        Height = 24,
        AutoEllipsis = true
    };
    Button start = new TwilightButton
    {
        Text = "Start clicks",
        Width = 110,
        Height = 30
    };
    Button expand = new TwilightButton
    {
        Text = "Settings",
        Width = 100,
        Height = 30
    };
    NumericUpDown hours, minutes, seconds, milliseconds, repeat, xpos, ypos;
    ComboBox button = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 100
    };
    ComboBox kind = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 100
    };
    ComboBox delivery = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 300
    };
    CheckBox current = new CheckBox
    {
        Text = "Use current cursor position",
        Width = 310
    };
    bool expanded, loading;
    bool picking;
    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    static NumericUpDown Number(decimal max, decimal value, int width)
    {
        return new NumericUpDown
        {
            Minimum = 0,
            Maximum = max,
            Value = Math.Min(max, Math.Max(0, value)),
            Width = width
        };
    }

    public ClickerOverlay(Account saved, Action onSave, Action onToggle)
    {
        account = saved;
        save = onSave;
        toggle = onToggle;
        Text = account.Name + " · autoclicker";
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Font = new Font("Segoe UI", 9);
        ClientSize = new Size(320, 70);
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 70,
            Padding = new Padding(8, 2, 8, 0),
            WrapContents = true
        };
        bar.Controls.Add(state);
        bar.Controls.Add(start);
        bar.Controls.Add(expand);
        Controls.Add(settings);
        Controls.Add(bar);
        ClientSizeChanged += delegate
        {
            state.Width = Math.Max(160, ClientSize.Width - 24);
        };
        long interval = (long)account.Interval;
        hours = Number(23, interval / 3600000, 55);
        minutes = Number(59, interval / 60000 % 60, 55);
        seconds = Number(59, interval / 1000 % 60, 55);
        milliseconds = Number(999, interval % 1000, 65);
        repeat = Number(1000000, account.Repeat, 100);
        xpos = Number(32000, account.X, 78);
        ypos = Number(32000, account.Y, 78);
        button.Items.AddRange(new object[] { "Left", "Right" });
        kind.Items.AddRange(new object[] { "Single", "Double" });
        button.SelectedIndex = account.Button;
        kind.SelectedIndex = account.Double ? 1 : 0;
        delivery.Items.AddRange(new object[] { "Background messages (may be ignored)", "Active game only (moves mouse)", "Take turns (switches focus + mouse)" });
        delivery.SelectedIndex = account.TakeTurns ? 2 : account.Foreground ? 1 : 0;
        current.Checked = account.Current;
        AddRow(new Label { Text = "Interval: h / m / s / ms", Width = 300 });
        AddRow(hours, minutes, seconds, milliseconds);
        AddRow(new Label { Text = "Mouse", Width = 64 }, button, kind);
        AddRow(new Label { Text = "Repeats", Width = 64 }, repeat, new Label { Text = "0 = until stopped", Width = 115 });
        AddRow(new Label { Text = "X / Y", Width = 40 }, xpos, ypos);
        var pick = new TwilightButton
        {
            Text = "Pick position in 3 seconds",
            Width = 275,
            Height = 30
        };
        AddRow(pick);
        AddRow(current);
        AddRow(delivery);
        AddRow(new Label { Text = "Each account has its own settings. Editing pauses it. F8 stops all clickers. Panels hide while clicking so they cannot cover the target.", Width = 305, Height = 64 });
        Twilight.Apply(this);
        settings.Visible = false;
        start.Click += delegate
        {
            toggle();
            FollowWindow();
        };
        expand.Click += delegate
        {
            expanded = !expanded;
            ApplyExpansion();
            FollowWindow();
        };
        foreach (var number in new[]
        {
            hours,
            minutes,
            seconds,
            milliseconds,
            repeat,
            xpos,
            ypos
        }

        )
            number.ValueChanged += delegate
            {
                SaveValues();
            };
        button.SelectedIndexChanged += delegate
        {
            SaveValues();
        };
        kind.SelectedIndexChanged += delegate
        {
            SaveValues();
        };
        current.CheckedChanged += delegate
        {
            SaveValues();
        };
        delivery.SelectedIndexChanged += delegate
        {
            SaveValues();
        };
        pick.Click += async delegate
        {
            picking = true;
            account.Clicking = false;
            state.Text = "Move the cursor into this game...";
            Hide();
            await Task.Delay(3000);
            if (!IsDisposed)
            {
                IntPtr window = Native.Window(account);
                Point point = Cursor.Position;
                Native.Rect bounds;
                if (window != IntPtr.Zero && Native.ScreenToClient(window, ref point) && Native.GetClientRect(window, out bounds) && point.X >= 0 && point.Y >= 0 && point.X < bounds.Right && point.Y < bounds.Bottom)
                {
                    loading = true;
                    xpos.Value = Math.Min(32000, point.X);
                    ypos.Value = Math.Min(32000, point.Y);
                    current.Checked = false;
                    loading = false;
                    SaveValues();
                }
            }

            picking = false;
            if (!IsDisposed)
                FollowWindow();
        };
        FormClosing += delegate (object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                account.OverlayEnabled = false;
                save();
            }
        };
        Shown += delegate
        {
            Twilight.DarkTitleBar(this);
        };
    }

    void AddRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            Width = 312,
            Height = controls.Select(c => c.Height).DefaultIfEmpty(24).Max() + 6,
            WrapContents = false,
            Margin = Padding.Empty
        };
        foreach (var control in controls)
            row.Controls.Add(control);
        settings.Controls.Add(row);
    }

    void SaveValues()
    {
        if (loading || IsDisposed)
            return;
        account.Clicking = false;
        account.ClickRevision++;
        account.DeliveryStatus = "Stopped: settings changed";
        account.Interval = hours.Value * 3600000 + minutes.Value * 60000 + seconds.Value * 1000 + milliseconds.Value;
        account.Button = button.SelectedIndex;
        account.Double = kind.SelectedIndex == 1;
        account.Repeat = (int)repeat.Value;
        account.X = (int)xpos.Value;
        account.Y = (int)ypos.Value;
        account.Current = current.Checked;
        account.Foreground = delivery.SelectedIndex == 1;
        account.TakeTurns = delivery.SelectedIndex == 2;
        save();
    }

    void ApplyExpansion()
    {
        settings.Visible = expanded;
        ClientSize = new Size(336, expanded ? 420 : 70);
        expand.Text = expanded ? "Collapse" : "Settings";
    }

    public void ExpandSettings()
    {
        expanded = true;
        ApplyExpansion();
        FollowWindow();
    }

    public void FollowWindow()
    {
        if (IsDisposed || picking)
            return;
        if (account.Clicking)
        {
            Hide(); // Never cover a configured target with the clicker panel itself.
            return;
        }
        IntPtr window = Native.Window(account);
        Native.Rect client;
        if (window == IntPtr.Zero || Native.IsIconic(window) || !Native.GetClientRect(window, out client))
        {
            Hide();
            return;
        }

        IntPtr front = Native.GetForegroundWindow();
        if (front != window && (!IsHandleCreated || front != Handle))
        {
            Hide();
            return;
        }

        // Keep small standalone game clients playable after Keep layout, too.
        if (client.Right < 420 || client.Bottom < 260)
        {
            Hide();
            return;
        }

        int width = expanded ? 336 : Math.Min(336, Math.Max(260, client.Right - 16));
        if (ClientSize.Width != width)
            ClientSize = new Size(width, ClientSize.Height);
        Point point = new Point(Math.Max(8, client.Right - Width - 8), 8);
        Native.ClientToScreen(window, ref point);
        Rectangle work = Screen.FromHandle(window).WorkingArea;
        point.X = Math.Max(work.Left, Math.Min(point.X, work.Right - Width));
        point.Y = Math.Max(work.Top, Math.Min(point.Y, work.Bottom - Height));
        Location = point;
        state.Text = account.Interval < 100 ? "Set an interval of at least 100 ms" : (account.Clicking ? "ON" : "Stopped") + " · " + account.Count + " sent · " + account.DeliveryStatus;
        start.Text = account.Clicking ? "Stop" : "Start clicks";
        start.Enabled = account.Clicking || account.Interval >= 100;
        start.BackColor = account.Clicking ? Color.FromArgb(91, 30, 74) : Color.FromArgb(109, 48, 195);
        if (!Visible)
            Show();
    }
}

public class MainForm : Form
{
    internal List<Account> accounts;
    internal Func<Account, Task<string>> RequestTicket;
    internal Func<string> FindPlayer = Api.Player;
    internal Func<string, bool> VerifyPlayer = Trust.Roblox;
    internal Func<string, string, Process> StartPlayer = (path, uri) => Process.Start(new ProcessStartInfo(path, uri) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path) });
    ListBox list = new ListBox();
    Label accountSummary = new Label();
    FlowLayoutPanel launchPage, clickPage;
    Button launchTab, clickTab;
    OverviewForm overview;
    InteractiveLayoutForm interactiveLayout;
    bool overviewCheckedOnly;
    Dictionary<Account, Form> browsers = new Dictionary<Account, Form>();
    internal Func<Account, Func<Account, long, CancellationToken, Task>, Form> CreateAccountBrowser = (account, launch) => new AccountBrowser(account, launch);
    Dictionary<Account, ClickerOverlay> overlays = new Dictionary<Account, ClickerOverlay>();
    System.Windows.Forms.Timer overlayTimer = new System.Windows.Forms.Timer
    {
        Interval = 1000
    };
    CheckBox overlayEnabled = new CheckBox();
    Label memoryInfo = new Label { Text = "Checking available memory...", Width = 700, Height = 48 };
    DateTime nextMemoryRead;
    CheckBox lowMemory = new CheckBox { Text = "Low-memory mode: open account browsers one at a time", Checked = true, Width = 700 };
    CheckBox lightGame = new CheckBox { Text = "Light game preset: low graphics, 10 FPS target, tiny playable window (next launch)", Width = 700 };
    bool openingBrowsers;
    int browserGeneration;
    TaskCompletionSource<bool> browserQueueCancelled;
    Label status = new Label();
    TextBox game = new TextBox();
    CheckBox rejoin = new CheckBox();
    NumericUpDown hours = Num(0, 23, 0), minutes = Num(0, 59, 0), seconds = Num(0, 59, 1), millis = Num(0, 999, 0), xpos = Num(0, 32000, 100), ypos = Num(0, 32000, 100), repeat = Num(0, 1000000, 0);
    ComboBox button = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList
    }, kind = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList
    };
    CheckBox current = new CheckBox();
    ComboBox clickMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
    Label clickStatus = new Label();
    System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    Mutex multi;
    SemaphoreSlim preparation = new SemaphoreSlim(1, 1);
    CancellationTokenSource launchRequests = new CancellationTokenSource();
    bool batchBusy, resetting;
    internal Func<Task<bool>> PrepareLaunchOverride;
    internal Func<long> AvailableMemory = Native.AvailableMemoryMB;
    internal Func<long> AvailableCommit = Native.AvailableCommitMB;
    internal Func<Account, CancellationToken, Task<LightGameSettings>> PrepareGameSettings = (account, token) => LightGameSettings.Acquire(LightGameSettings.SettingsPath, Path.Combine(Store.Root, "light-game-settings.json"), account.LightGame, token);
    internal AccountClickDelivery ClickDelivery = new AccountClickDelivery();
    internal bool StopHotkeyReady;
    internal Func<Account, IntPtr> ClickWindow = Native.Window;
    CancellationTokenSource clickRequests = new CancellationTokenSource();
    internal Func<Account, Task<bool>> BatchLaunchOverride;
    internal int BatchDelayMilliseconds = 5000;
    bool busy, loading;
    bool closing;
    bool graphicsRecoveryFailed;
    int launchGeneration;
    internal bool DiagnosticMode;
    protected override bool ShowWithoutActivation
    {
        get
        {
            return DiagnosticMode;
        }
    }

    DateTime lastUi;
    static NumericUpDown Num(decimal min, decimal max, decimal val)
    {
        return new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Value = val,
            Width = 86
        };
    }

    Account Selected
    {
        get
        {
            return list.SelectedItem as Account;
        }
    }

    public MainForm()
    {
        graphicsRecoveryFailed = !LightGameSettings.Recover(LightGameSettings.SettingsPath, Path.Combine(Store.Root, "light-game-settings.json"));
        Text = "RobloxAltsWindows — Roblox accounts & per-window clicker";
        Size = new Size(900, 700);
        MinimumSize = new Size(640, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(245, 247, 250);
        accounts = Store.Load();
        foreach (var account in accounts)
            RestoreWindowLink(account);
        var left = new Panel
        {
            Dock = DockStyle.Left,
            Width = 235,
            Padding = new Padding(12)
        };
        Controls.Add(left);
        list.Dock = DockStyle.Fill;
        list.DisplayMember = "Name";
        left.Controls.Add(list);
        var top = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        var accountsHeading = new Label { Text = "YOUR ACCOUNTS", Font = new Font(Font, FontStyle.Bold), Dock = DockStyle.Fill };
        top.Controls.Add(accountsHeading, 0, 0);
        top.SetColumnSpan(accountsHeading, 2);
        var addButton = AsyncBtn("Add account", async delegate
        {
            await Add();
        }, 90);
        var removeButton = Btn("Remove", delegate
        {
            Remove();
        }, 68);
        addButton.Dock = removeButton.Dock = DockStyle.Fill;
        top.Controls.Add(addButton, 0, 1);
        top.Controls.Add(removeButton, 1, 1);
        var openButton = AsyncBtn("Open checked accounts", async delegate
        {
            await OpenCheckedAccounts();
        }, 166);
        openButton.Dock = DockStyle.Fill;
        top.Controls.Add(openButton, 0, 2);
        top.SetColumnSpan(openButton, 2);
        var privacy = new Label { Text = "Saved privately on this PC", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9), TextAlign = ContentAlignment.MiddleLeft };
        top.Controls.Add(privacy, 0, 3);
        top.SetColumnSpan(privacy, 2);
        var resetButton = AsyncBtn("Reset Roblox session", async delegate
        {
            await ResetSession();
        }, 170);
        var sidebar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 148));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        left.Controls.Clear();
        top.Dock = DockStyle.Fill;
        resetButton.Dock = DockStyle.Fill;
        sidebar.Controls.Add(top, 0, 0);
        sidebar.Controls.Add(list, 0, 1);
        sidebar.Controls.Add(resetButton, 0, 2);
        left.Controls.Add(sidebar);
        var content = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(20, 18, 20, 18)
        };
        Controls.Add(content);
        content.BringToFront();
        content.Controls.Add(new Label { Text = "01  /  LAUNCH & REJOIN", Font = new Font("Segoe UI Semibold", 11), Width = 700, Height = 32 });
        content.Controls.Add(memoryInfo);
        game.Width = 510;
        game.AccessibleName = "Roblox place ID or full game link";
        Row(content, new Label { Text = "Game link / place ID", Width = 180 }, game);
        var launch = new FlowLayoutPanel
        {
            Width = 720,
            Height = 44
        };
        launch.Controls.Add(AsyncBtn("Launch selected", async delegate
        {
            await StartSelected();
        }, 145));
        launch.Controls.Add(AsyncBtn("Launch all", async delegate
        {
            await StartAll();
        }, 120));
        launch.Controls.Add(AsyncBtn("Launch checked", async delegate
        {
            await StartAll(true);
        }, 145));
        content.Controls.Add(launch);
        var windowTools = new FlowLayoutPanel { Width = 720, Height = 44 };
        windowTools.Controls.Add(AsyncBtn("Link open window", async delegate
        {
            await LinkOpenWindow();
        }, 145));
        windowTools.Controls.Add(Btn("Stop relaunching", delegate
        {
            StopRelaunching();
        }, 165));
        windowTools.Controls.Add(Btn("Light mode for checked", ApplyLightToChecked, 190));
        content.Controls.Add(windowTools);
        Row(content, lowMemory);
        Row(content, lightGame);
        lowMemory.CheckedChanged += delegate
        {
            CloseAccountBrowsers();
            SetStatus("Browser mode changed. Open checked accounts again to use the new mode. Saved accounts and games were kept.");
        };
        Row(content, Btn("Close account browsers", delegate
        {
            CloseAccountBrowsers();
            SetStatus("Account browsers closed to free memory. Saved accounts and Roblox games stay open.");
        }, 205));
        rejoin.Text = "Relaunch this account if its Roblox process exits";
        rejoin.Width = 690;
        Row(content, rejoin);
        content.Controls.Add(new Label { Text = "Disconnect screens are not detected. Close that Roblox window to trigger rejoin.\nOpen RobloxAltsWindows before Roblox. Keep RobloxAltsWindows open while using multiple windows.", Width = 700, Height = 48, ForeColor = Color.DimGray });
        content.Controls.Add(new Label { Text = "02  /  PER-ACCOUNT AUTOCLICKER", Font = new Font("Segoe UI Semibold", 11), Width = 700, Height = 35 });
        Row(content, new Label { Text = "Click interval", Width = 140 }, hours, new Label { Text = "h", Width = 20 }, minutes, new Label { Text = "m", Width = 20 }, seconds, new Label { Text = "s", Width = 20 }, millis, new Label { Text = "ms", Width = 30 });
        button.Items.AddRange(new object[] { "Left", "Right" });
        kind.Items.AddRange(new object[] { "Single", "Double" });
        button.SelectedIndex = 0;
        kind.SelectedIndex = 1;
        Row(content, new Label { Text = "Mouse button", Width = 140 }, button, new Label { Text = "Click type", Width = 95 }, kind);
        Row(content, new Label { Text = "Repeat count", Width = 140 }, repeat, new Label { Text = "0 = repeat until stopped", Width = 280 });
        current.Text = "Use current cursor position (only when inside this Roblox window)";
        current.Width = 690;
        Row(content, current);
        clickMode.Items.AddRange(new object[] { "Background messages (may be ignored)", "Active game only (moves mouse)", "Take turns (switches focus + mouse)" });
        clickMode.SelectedIndex = 0;
        Row(content, new Label { Text = "Click delivery", Width = 140 }, clickMode);
        Row(content, new Label { Text = "Take turns focuses each due account before clicking. F8 stops all. Panels hide while clicking. Focus/Back pauses clicks for manual play.", Width = 700, Height = 42 });
        overlayEnabled.Text = "Show this account's clicker panel over its Roblox window";
        overlayEnabled.Width = 700;
        Row(content, overlayEnabled);
        Row(content, new Label { Text = "Fixed client position", Width = 140 }, new Label { Text = "X", Width = 20 }, xpos, new Label { Text = "Y", Width = 20 }, ypos, AsyncBtn("Pick in 3 seconds", async delegate
        {
            await Pick();
        }, 165));
        Row(content, Btn("Start clicking", delegate
        {
            StartClick();
        }, 140), Btn("Start checked clickers", StartCheckedClickers, 180), Btn("Stop selected", delegate
        {
            if (Selected != null)
            {
                Selected.Clicking = false;
                Selected.ClickRevision++;
                Selected.DeliveryStatus = "Stopped";
            }
        }, 140), Btn("STOP ALL (F8)", delegate
        {
            StopClicks();
        }, 170));
        clickStatus.Width = 700;
        clickStatus.Height = 45;
        content.Controls.Add(clickStatus);
        content.Controls.Add(new Label { Text = "Background clicks may be ignored by Roblox or a game. Keep windows restored.\nGame rules may prohibit autoclicking or AFK automation. No reward or ban guarantee.", Width = 700, Height = 55, ForeColor = Color.DimGray });
        Twilight.GroupCards(content);
        launchPage = content;
        clickPage = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(12)
        };
        Control clickCard = content.Controls[1];
        content.Controls.Remove(clickCard);
        clickPage.Controls.Add(clickCard);
        clickPage.SizeChanged += delegate
        {
            Twilight.FitPage(clickPage);
        };
        content.Padding = new Padding(12);
        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        workspace.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        accountSummary.Dock = DockStyle.Fill;
        accountSummary.Padding = new Padding(16, 8, 8, 4);
        accountSummary.AutoEllipsis = true;
        var tabs = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = true,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 0, 0, 0),
            Margin = Padding.Empty
        };
        launchTab = Btn("Launch", delegate
        {
            ShowPage(false);
        }, 85);
        clickTab = Btn("Clicker", delegate
        {
            ShowPage(true);
        }, 90);
        tabs.Controls.Add(launchTab);
        tabs.Controls.Add(clickTab);
        tabs.Controls.Add(Btn("Show checked", delegate
        {
            ShowAll(true);
        }, 105));
        tabs.Controls.Add(Btn("Small windows", delegate
        {
            ShowAll(false);
        }, 125));
        tabs.Controls.Add(Btn("Focus", FocusSelectedGame, 90));
        tabs.Controls.Add(Btn("Back to small", BackToSmallWindows, 120));
        var pages = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        pages.Controls.Add(content);
        pages.Controls.Add(clickPage);
        workspace.Controls.Add(accountSummary, 0, 0);
        workspace.Controls.Add(tabs, 0, 1);
        workspace.Controls.Add(pages, 0, 2);
        status.Dock = DockStyle.Bottom;
        status.Height = 62;
        status.Padding = new Padding(12);
        status.BackColor = Color.FromArgb(225, 234, 244);
        Controls.Clear();
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        left.Dock = DockStyle.Fill;
        status.Dock = DockStyle.Fill;
        var banner = new TwilightBanner
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        layout.Controls.Add(banner, 0, 0);
        layout.SetColumnSpan(banner, 2);
        layout.Controls.Add(left, 0, 1);
        layout.Controls.Add(workspace, 1, 1);
        layout.Controls.Add(status, 0, 2);
        layout.SetColumnSpan(status, 2);
        Controls.Add(layout);
        Twilight.Apply(this);
        content.BackColor = Twilight.Background;
        clickPage.BackColor = Twilight.Background;
        layout.BackColor = Twilight.Background;
        status.BackColor = Color.FromArgb(26, 18, 40);
        status.ForeColor = Twilight.Lavender;
        status.TextAlign = ContentAlignment.MiddleLeft;
        list.BorderStyle = BorderStyle.None;
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = 62;
        list.DrawItem += delegate (object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(selected ? Color.FromArgb(61, 34, 94) : Twilight.Surface))
                e.Graphics.FillRectangle(brush, e.Bounds);
            if (selected)
                using (var accent = new SolidBrush(Twilight.Violet))
                    e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top + 8, 3, e.Bounds.Height - 16);
            var account = list.Items[e.Index] as Account;
            var checkbox = new Rectangle(e.Bounds.Left + 9, e.Bounds.Top + 16, 15, 15);
            using (var fill = new SolidBrush(account != null && account.IncludeInOverview ? Twilight.Violet : Twilight.Input))
                e.Graphics.FillRectangle(fill, checkbox);
            using (var pen = new Pen(Twilight.Lavender))
                e.Graphics.DrawRectangle(pen, checkbox);
            if (account != null && account.IncludeInOverview)
                using (var pen = new Pen(Color.White, 2))
                    e.Graphics.DrawLines(pen, new[] { new Point(checkbox.Left + 3, checkbox.Top + 8), new Point(checkbox.Left + 6, checkbox.Top + 11), new Point(checkbox.Left + 12, checkbox.Top + 4) });
            using (var font = new Font("Segoe UI Semibold", 10))
                TextRenderer.DrawText(e.Graphics, account == null ? "" : account.Name, font, new Rectangle(e.Bounds.Left + 33, e.Bounds.Top + 7, e.Bounds.Width - 38, 25), Twilight.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            using (var font = new Font("Segoe UI", 8))
                TextRenderer.DrawText(e.Graphics, account != null && Native.Window(account) != IntPtr.Zero ? "RUNNING · select to edit" : account != null && account.LaunchStatus != "Saved" ? account.LaunchStatus : "SAVED · ready to launch", font, new Rectangle(e.Bounds.Left + 33, e.Bounds.Top + 33, e.Bounds.Width - 38, 20), Twilight.Lavender, TextFormatFlags.EndEllipsis);
        };
        list.SelectedIndexChanged += delegate
        {
            LoadSelected();
        };
        list.MouseClick += delegate (object sender, MouseEventArgs e)
        {
            int index = list.IndexFromPoint(e.Location);
            if (e.Button == MouseButtons.Left && index >= 0)
            {
                var account = list.Items[index] as Account;
                if (e.X < 31)
                {
                    account.IncludeInOverview = !account.IncludeInOverview;
                    SaveAccountSettings(account);
                    list.Invalidate();
                }
            }
        };
        list.MouseDoubleClick += delegate (object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.X >= 31 && list.IndexFromPoint(e.Location) >= 0)
                FocusSelectedGame();
        };
        list.KeyDown += delegate (object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space && Selected != null)
            {
                Selected.IncludeInOverview = !Selected.IncludeInOverview;
                SaveAccountSettings(Selected);
                list.Invalidate();
                e.SuppressKeyPress = true;
            }
        };
        ShowPage(false);
        foreach (Control c in new Control[]
        {
            game,
            rejoin,
            hours,
            minutes,
            seconds,
            millis,
            xpos,
            ypos,
            repeat,
            button,
            kind,
            current,
            clickMode,
            overlayEnabled,
            lightGame
        }

        )
        {
            if (c is TextBox)
                ((TextBox)c).TextChanged += delegate
                {
                    SaveSelected();
                };
            else if (c is CheckBox)
                ((CheckBox)c).CheckedChanged += delegate
                {
                    SaveSelected();
                };
            else if (c is NumericUpDown)
                ((NumericUpDown)c).ValueChanged += delegate
                {
                    SaveSelected();
                };
            else
                ((ComboBox)c).SelectedIndexChanged += delegate
                {
                    SaveSelected();
                };
        }

        RefreshList(null);
        tick.Interval = 1000;
        tick.Tick += async delegate
        {
            try
            {
                await Tick();
            }
            catch
            {
                StopClicks();
                StopRelaunching();
                SetStatus("Automation stopped after an unexpected error. Restart the app before continuing.");
            }
        };
        tick.Start();
        overlayTimer.Tick += delegate
        {
            UpdateOverlays();
        };
        overlayTimer.Start();
        Shown += delegate
        {
            Twilight.DarkTitleBar(this);
            StopHotkeyReady = Native.RegisterHotKey(Handle, 1, 0x4000, 0x77);
            if (!StopHotkeyReady)
                SetStatus("F8 is already in use by another app. Use STOP ALL here.");
            else
                SetStatus(Selected == null ? "Ready. Add an account to begin. F8 stops all clicks." : "Your account is saved. Choose a game under Launch & rejoin, then click Launch selected.");
            UpdateAccountSummary();
            if (graphicsRecoveryFailed)
                SetStatus("Previous light-preset preferences could not be restored. Recovery data was preserved; check your Roblox graphics settings before launching.");
        };
        FormClosing += delegate (object sender, FormClosingEventArgs e)
        {
            if (accounts.Any(a => a.Process != null && !SafeExited(a.Process)) && MessageBox.Show("Closing RobloxAltsWindows stops clicking and rejoining and releases the multi-window lock. Keep it open while Roblox windows are running. Close anyway?", "Close RobloxAltsWindows", MessageBoxButtons.YesNo) != DialogResult.Yes)
                e.Cancel = true;
            if (!e.Cancel)
            {
                closing = true;
                if (overview != null && !overview.IsDisposed)
                    overview.Close();
                if (interactiveLayout != null && !interactiveLayout.IsDisposed)
                    interactiveLayout.Close();
                overlayTimer.Stop();
                CloseAccountBrowsers();
                foreach (var overlay in overlays.Values.ToArray())
                    overlay.Dispose();
                overlays.Clear();
                launchGeneration++;
                foreach (var a in accounts)
                    a.WantRun = false;
                StopClicks();
                tick.Stop();
                LightGameSettings.Recover(LightGameSettings.SettingsPath, Path.Combine(Store.Root, "light-game-settings.json"));
                Native.UnregisterHotKey(Handle, 1);
                if (multi != null)
                    multi.Dispose();
                try
                {
                    Store.Save(accounts);
                }
                catch
                {
                    MessageBox.Show("Your latest settings could not be saved. Existing saved data was preserved.");
                }
            }
        };
    }

    Button AsyncBtn(string name, Func<Task> action, int width)
    {
        var b = new TwilightButton
        {
            Text = name,
            Width = width,
            Height = 34
        };
        b.Click += async delegate
        {
            b.Enabled = false;
            try
            {
                await action();
            }
            catch
            {
                SetStatus("The operation failed. Check your network connection and try again.");
            }
            finally
            {
                if (!b.IsDisposed)
                    b.Enabled = true;
            }
        };
        return b;
    }

    Button Btn(string name, Action action, int width)
    {
        var b = new TwilightButton
        {
            Text = name,
            Width = width,
            Height = 34,
            FlatStyle = FlatStyle.Flat
        };
        b.Click += delegate
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message);
            }
        };
        return b;
    }

    void Row(Control c, params Control[] children)
    {
        var p = new FlowLayoutPanel
        {
            Width = 740,
            Height = 40,
            WrapContents = false
        };
        foreach (var child in children)
            p.Controls.Add(child);
        c.Controls.Add(p);
    }

    void SetStatus(string s)
    {
        if (!IsDisposed && !status.IsDisposed)
            status.Text = s;
    }

    internal string AccountSummaryText
    {
        get
        {
            return accountSummary.Text;
        }
    }

    internal void ShowPage(bool clicks)
    {
        if (launchPage == null || clickPage == null)
            return;
        launchPage.Visible = !clicks;
        clickPage.Visible = clicks;
        var page = clicks ? clickPage : launchPage;
        page.BringToFront();
        if (!clicks && Visible && DateTime.UtcNow >= nextMemoryRead) RefreshMemoryInfo();
        page.AutoScrollPosition = Point.Empty;
        Twilight.FitPage(page);
        launchTab.BackColor = clicks ? Color.FromArgb(43, 29, 63) : Color.FromArgb(109, 48, 195);
        clickTab.BackColor = clicks ? Color.FromArgb(109, 48, 195) : Color.FromArgb(43, 29, 63);
        launchTab.Invalidate();
        clickTab.Invalidate();
    }

    void UpdateAccountSummary()
    {
        var account = Selected;
        bool running = account != null && Native.Window(account) != IntPtr.Zero;
        string summary = account == null ? "No account selected\nAdd an account on the left to begin." : account.Name + (running ? "  ·  Game running\nClicker edits this account. Focus enlarges its game." : "  ·  Sign-in saved\nChoose a game, then click Launch selected.");
        if (account != null && !running && account.LaunchStatus != "Saved")
            summary = account.Name + " · " + account.LaunchStatus + "\nSee the launch results below; Reset session clears runtime blockers.";
        if (accountSummary.Text != summary)
            accountSummary.Text = summary;
    }

    void FocusAccount(Account account)
    {
        if (account == null)
            return;
        IntPtr window = Native.Window(account);
        if (window == IntPtr.Zero)
        {
            SetStatus(account.Name + " is saved. Launch a game, or use Link open window if its game is already running.");
            return;
        }

        if (Native.IsIconic(window))
            Native.ShowWindowAsync(window, 9);
        if (!Native.SetForegroundWindow(window))
            SetStatus("Windows did not switch focus. Select the Roblox window from the taskbar.");
    }

    void FocusSelectedGame()
    {
        StopClicks();
        if (Selected == null || Native.Window(Selected) == IntPtr.Zero)
        {
            SetStatus("Select a running or linked account first.");
            return;
        }
        var selected = Selected;
        if (interactiveLayout == null || interactiveLayout.IsDisposed) ShowAll(false);
        if (interactiveLayout != null && !interactiveLayout.IsDisposed)
            interactiveLayout.FocusWindow(Native.Window(selected));
    }

    void BackToSmallWindows()
    {
        StopClicks();
        if (interactiveLayout == null || interactiveLayout.IsDisposed) ShowAll(false);
        else interactiveLayout.BackToSmall();
    }

    void ShowAll(bool checkedOnly = false)
    {
        overviewCheckedOnly = checkedOnly;
        StopClicks();
        if (overview != null && !overview.IsDisposed)
            overview.Close();
        if (interactiveLayout != null && !interactiveLayout.IsDisposed)
        {
            interactiveLayout.Close();
        }

        var sources = CollectPreviews();
        if (sources.Length == 0)
        {
            SetStatus("No running windows match this selection. Launch or link a game first.");
            return;
        }

        interactiveLayout = new InteractiveLayoutForm(CollectPreviews, StopClicks, () =>
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        });
        interactiveLayout.Show();
        UpdateOverlays();
        SetStatus("Choose a game and Play small to give it mouse and keyboard focus in the grid.");
        WindowState = FormWindowState.Minimized;
    }

    void ShowPreview(bool checkedOnly)
    {
        if (interactiveLayout != null && !interactiveLayout.IsDisposed)
            interactiveLayout.Close();
        overviewCheckedOnly = checkedOnly;
        if (overview != null && !overview.IsDisposed)
        {
            overview.ScopeLabel = checkedOnly ? "Checked windows" : "All windows";
            overview.RefreshSources();
            overview.Activate();
            return;
        }

        StopClicks();
        overview = new OverviewForm(CollectPreviews);
        overview.ScopeLabel = checkedOnly ? "Checked windows" : "All windows";
        overview.Show();
        overview.Activate();
    }

    PreviewSource[] CollectPreviews()
    {
        var result = accounts.Where(a => !overviewCheckedOnly || a.IncludeInOverview).Select(a => new PreviewSource { Name = a.Name, Window = Native.Window(a), Account = a, ToggleClick = () => ToggleAccountClick(a), OpenSettings = () => ShowAccountOverlay(a) }).Where(s => s.Window != IntPtr.Zero).ToList();
        if (!overviewCheckedOnly)
        {
            int session = Process.GetCurrentProcess().SessionId;
            foreach (var process in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                using (process)
                {
                    try
                    {
                        IntPtr window = process.MainWindowHandle;
                        if (process.SessionId == session && window != IntPtr.Zero && !result.Any(s => s.Window == window))
                            result.Add(new PreviewSource { Name = "Roblox · not linked", Window = window });
                    }
                    catch
                    {
                    }
                }
            }
        }

        return result.ToArray();
    }

    static void RememberWindowLink(Account account)
    {
        try
        {
            if (account.Process != null && !account.Process.HasExited)
            {
                account.LinkedProcessId = account.Process.Id;
                account.LinkedProcessStartedUtcTicks = account.Process.StartTime.ToUniversalTime().Ticks;
                return;
            }
        }
        catch
        {
        }

        account.LinkedProcessId = 0;
        account.LinkedProcessStartedUtcTicks = 0;
    }

    static void RestoreWindowLink(Account account)
    {
        if (account.LinkedProcessId <= 0 || account.LinkedProcessStartedUtcTicks <= 0)
            return;
        Process process = null;
        try
        {
            process = Process.GetProcessById(account.LinkedProcessId);
            if (!process.HasExited && process.ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) && process.SessionId == Process.GetCurrentProcess().SessionId && process.StartTime.ToUniversalTime().Ticks == account.LinkedProcessStartedUtcTicks && Trust.Roblox(process.MainModule.FileName))
            {
                account.Process = process;
                return;
            }
        }
        catch
        {
        }

        if (process != null)
            process.Dispose();
    }

    async Task LinkOpenWindow()
    {
        var account = Selected;
        if (account == null)
        {
            SetStatus("Select a saved account first.");
            return;
        }

        SetStatus("Move your cursor over the Roblox window signed in as " + account.Name + ". Linking in 3 seconds...");
        await Task.Delay(3000);
        if (closing || !accounts.Contains(account))
            return;
        IntPtr window = Native.GetAncestor(Native.WindowFromPoint(Cursor.Position), 2);
        uint id;
        Native.GetWindowThreadProcessId(window, out id);
        Process process = null;
        try
        {
            process = Process.GetProcessById((int)id);
            if (!process.ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) || process.SessionId != Process.GetCurrentProcess().SessionId || !Trust.Roblox(process.MainModule.FileName))
                throw new InvalidOperationException();
            if (accounts.Any(a => a != account && a.Process != null && !SafeExited(a.Process) && a.Process.Id == process.Id))
            {
                process.Dispose();
                SetStatus("That window is already linked to another saved account.");
                return;
            }

            account.Clicking = false;
            account.WantRun = false;
            if (account.Process != null)
                account.Process.Dispose();
            account.Process = process;
            account.Started = DateTime.UtcNow;
            RememberWindowLink(account);
            SaveAccountSettings(account);
            UpdateOverlays();
            SetStatus("Window linked to " + account.Name + ". Confirm the in-game account matches; this association was selected manually.");
        }
        catch
        {
            if (process != null)
                process.Dispose();
            SetStatus("No verified Roblox window was under the cursor. Try Link open window again.");
        }
    }

    internal bool CompactLayoutFits()
    {
        return new[]
        {
            launchPage,
            clickPage
        }.Where(page => page.Visible).All(page => page.Controls.OfType<TwilightCard>().All(card => card.Width <= page.ClientSize.Width - page.Padding.Horizontal));
    }

    void SaveAccountSettings(Account account)
    {
        try
        {
            Store.Save(accounts);
        }
        catch
        {
            SetStatus("Could not save the latest account settings.");
        }

        if (Selected == account)
            LoadSelected();
    }

    void ToggleAccountClick(Account account)
    {
        if (account.Clicking)
        {
            account.Clicking = false;
            account.ClickRevision++;
            account.DeliveryStatus = "Stopped";
            return;
        }

        if (Native.Window(account) == IntPtr.Zero)
        {
            SetStatus("Launch " + account.Name + " first.");
            return;
        }

        if (account.Interval < 100)
        {
            SetStatus("Set a click interval of at least 100 ms for " + account.Name + ".");
            return;
        }

        BeginAccountClicks(account);
    }

    void ShowAccountOverlay(Account account)
    {
        list.SelectedItem = account;
        account.OverlayEnabled = true;
        SaveAccountSettings(account);
        FocusAccount(account);
        UpdateOverlays();
        ClickerOverlay overlay;
        if (overlays.TryGetValue(account, out overlay) && !overlay.IsDisposed)
            overlay.ExpandSettings();
    }

    void UpdateOverlays()
    {
        if (closing || IsDisposed)
            return;
        foreach (var pair in overlays.ToArray())
        {
            if (!accounts.Contains(pair.Key) || !pair.Key.OverlayEnabled || Native.Window(pair.Key) == IntPtr.Zero)
            {
                pair.Value.Dispose();
                overlays.Remove(pair.Key);
            }
        }

        foreach (var account in accounts.ToArray())
        {
            if (!account.OverlayEnabled || Native.Window(account) == IntPtr.Zero)
                continue;
            ClickerOverlay overlay;
            if (!overlays.TryGetValue(account, out overlay))
            {
                var captured = account;
                overlay = new ClickerOverlay(account, () => SaveAccountSettings(captured), () => ToggleAccountClick(captured));
                overlays.Add(account, overlay);
            }

            // An always-on-top panel can intercept much of a tiny game's client area.
            if (interactiveLayout != null && !interactiveLayout.IsDisposed &&
                interactiveLayout.ContainsGame(Native.Window(account)))
                overlay.Hide();
            else
                overlay.FollowWindow();
        }
        overlayTimer.Interval = overlays.Values.Any(o => o.Visible) ? 250 : 1000;
    }

    internal async Task OpenCheckedAccounts()
    {
        if (openingBrowsers || batchBusy || resetting || closing)
        {
            SetStatus("Account browsers are already opening. Close account browsers cancels the remaining queue.");
            return;
        }
        var selected = accounts.Where(a => a.IncludeInOverview).ToArray();
        if (selected.Length == 0)
        {
            SetStatus("Check at least one account on the left first.");
            return;
        }

        openingBrowsers = true;
        int generation = browserGeneration;
        bool sequential = lowMemory.Checked;
        var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        browserQueueCancelled = cancelled;
        try
        {
            foreach (var account in selected)
            {
                if (closing || generation != browserGeneration)
                    break;
                if (!accounts.Contains(account) || Running(account))
                    continue;
                Form browser;
                if (!browsers.TryGetValue(account, out browser) || browser.IsDisposed)
                {
                    browser = CreateAccountBrowser(account, async (a, place, cancellation) =>
                    {
                        cancellation.ThrowIfCancellationRequested();
                        if (closing || generation != browserGeneration || !accounts.Contains(a))
                            throw new OperationCanceledException();
                        a.Place = place;
                        SaveAccountSettings(a);
                        if (Running(a))
                            throw new InvalidOperationException("This account already has a linked game. Click its name in the launcher to show it.");
                        if (batchBusy || resetting)
                            throw new InvalidOperationException("A launch batch or session reset is already running. Wait for it to finish.");
                        if (!await EnsureMulti())
                            throw new InvalidOperationException("The launch lock is unavailable. Your saved accounts and games were kept.");
                        cancellation.ThrowIfCancellationRequested();
                        if (closing || generation != browserGeneration || !accounts.Contains(a))
                            throw new OperationCanceledException();
                        if (!HasLaunchHeadroom())
                            throw new InvalidOperationException("Not enough free memory to start another game. Close unused apps and retry.");
                        await Launch(a, true, cancellation);
                    });
                    browsers[account] = browser;
                    var captured = browser;
                    browser.Disposed += delegate
                    {
                        Form currentBrowser;
                        if (browsers.TryGetValue(account, out currentBrowser) && currentBrowser == captured)
                            browsers.Remove(account);
                    };
                }

                var disposed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                EventHandler handler = (s, e) => disposed.TrySetResult(true);
                browser.Disposed += handler;
                try
                {
                    if (browser.IsDisposed) continue;
                    SetStatus(sequential ? "Choose a game for " + account.Name + ". Close this browser or launch its game to continue to the next account." : "Opening browser for " + account.Name + ".");
                    if (!browser.Visible) browser.Show();
                    else browser.Activate();
                    if (sequential)
                    {
                        await Task.WhenAny(disposed.Task, cancelled.Task);
                        var accountBrowser = browser as AccountBrowser;
                        if (accountBrowser != null && browser.IsDisposed)
                            await Task.WhenAny(accountBrowser.ProfileCleanup, cancelled.Task);
                    }
                    else
                        await Task.WhenAny(Task.Delay(200), cancelled.Task);
                }
                finally { browser.Disposed -= handler; }
            }
        }
        finally
        {
            openingBrowsers = false;
            if (browserQueueCancelled == cancelled) browserQueueCancelled = null;
        }
    }

    internal void CloseAccountBrowsers()
    {
        browserGeneration++;
        if (browserQueueCancelled != null) browserQueueCancelled.TrySetResult(true);
        foreach (var browser in browsers.Values.ToArray())
            if (!browser.IsDisposed) browser.Dispose();
        browsers.Clear();
    }

    void RefreshList(Account selected)
    {
        list.Items.Clear();
        foreach (var a in accounts)
            list.Items.Add(a);
        if (selected != null)
            list.SelectedItem = selected;
        else if (list.Items.Count > 0)
            list.SelectedIndex = 0;
    }

    void LoadSelected()
    {
        loading = true;
        var a = Selected;
        if (a != null)
        {
            game.Text = a.Place > 0 ? a.Place.ToString() : "";
            rejoin.Checked = a.Rejoin;
            long ms = (long)a.Interval;
            hours.Value = ms / 3600000;
            minutes.Value = ms / 60000 % 60;
            seconds.Value = ms / 1000 % 60;
            millis.Value = ms % 1000;
            xpos.Value = a.X;
            ypos.Value = a.Y;
            repeat.Value = a.Repeat;
            button.SelectedIndex = a.Button;
            kind.SelectedIndex = a.Double ? 1 : 0;
            current.Checked = a.Current;
            clickMode.SelectedIndex = a.TakeTurns ? 2 : a.Foreground ? 1 : 0;
            overlayEnabled.Checked = a.OverlayEnabled;
            lightGame.Checked = a.LightGame;
        }

        loading = false;
        UpdateAccountSummary();
    }

    void SaveSelected()
    {
        if (loading || Selected == null)
            return;
        var a = Selected;
        a.Clicking = false;
        a.ClickRevision++;
        a.DeliveryStatus = "Stopped: settings changed";
        try
        {
            a.Place = Api.Place(game.Text);
        }
        catch
        {
            a.Place = 0;
        }

        a.Rejoin = rejoin.Checked;
        a.Interval = hours.Value * 3600000 + minutes.Value * 60000 + seconds.Value * 1000 + millis.Value;
        a.X = (int)xpos.Value;
        a.Y = (int)ypos.Value;
        a.Repeat = (int)repeat.Value;
        a.Button = button.SelectedIndex;
        a.Double = kind.SelectedIndex == 1;
        a.Current = current.Checked;
        a.Foreground = clickMode.SelectedIndex == 1;
        a.TakeTurns = clickMode.SelectedIndex == 2;
        a.OverlayEnabled = overlayEnabled.Checked;
        a.LightGame = lightGame.Checked;
        try
        {
            Store.Save(accounts);
        }
        catch
        {
            SetStatus("Could not save settings. Check disk space and permissions.");
        }
    }

    async Task Add()
    {
        using (var login = new Login())
        {
            if (login.ShowDialog(this) != DialogResult.OK)
                return;
            var existing = accounts.FirstOrDefault(a => a.Id == login.Account.Id);
            if (existing != null)
            {
                existing.Cookie = login.Account.Cookie;
                existing.Name = login.Account.Name;
            }
            else
            {
                existing = login.Account;
                accounts.Add(existing);
            }

            Store.Save(accounts);
            RefreshList(existing);
            SetStatus("Saved " + existing.Name + ". Sign-in is encrypted for this Windows account.");
        }

        await Task.CompletedTask;
    }

    void Remove()
    {
        var a = Selected;
        if (a == null)
            return;
        if (a.WantRun || a.Clicking)
        {
            SetStatus("Stop clicking and relaunching before removing this account.");
            return;
        }

        if (MessageBox.Show("Remove the saved sign-in for " + a.Name + "?", "Remove account", MessageBoxButtons.YesNo) == DialogResult.Yes)
        {
            Form browser;
            if (browsers.TryGetValue(a, out browser))
            {
                if (!browser.IsDisposed)
                    browser.Close();
                browsers.Remove(a);
            }

            ClickerOverlay overlay;
            if (overlays.TryGetValue(a, out overlay))
            {
                overlay.Dispose();
                overlays.Remove(a);
            }

            accounts.Remove(a);
            Store.Save(accounts);
            RefreshList(null);
            SetStatus("Local sign-in removed. To revoke it on Roblox, use Roblox Settings > Security > Where you're logged in.");
        }
    }

    async Task<bool> EnsureMulti()
    {
        if (PrepareLaunchOverride != null)
            return await PrepareLaunchOverride();
        if (closing || resetting)
            return false;
        int generation = launchGeneration;
        await preparation.WaitAsync();
        try
        {
            if (closing || resetting || generation != launchGeneration)
                return false;
            string error = null;
            if (multi == null)
                RobloxSession.TryReserve(RobloxSession.LockName, out multi, out error);
            SetStatus("Checking the Roblox launch lock and idle tray helpers...");
            var clients = await Task.Run(() => RobloxSession.Inspect());
            if (closing || resetting || generation != launchGeneration)
                return false;
            if (clients.Any(c => c.IdleTray))
            {
                SetStatus("Closing verified idle Roblox tray helpers. No game windows are being closed.");
                await Task.Run(() => RobloxSession.CloseIdle(clients));
                for (int wait = 0; wait < 8 && !closing && !resetting && generation == launchGeneration; wait++)
                {
                    bool pending = clients.Where(c => c.IdleTray).Any(c =>
                    {
                        try
                        {
                            using (var process = Process.GetProcessById(c.Id))
                                return RobloxSession.SameProcess(c, process);
                        }
                        catch
                        {
                            return false;
                        }
                    });
                    if (!pending)
                        break;
                    await Task.Delay(250);
                }

                for (int retry = 0; retry < 12 && !closing && !resetting && generation == launchGeneration; retry++)
                {
                    if (multi != null)
                        return true;
                    if (RobloxSession.TryReserve(RobloxSession.LockName, out multi, out error))
                        return true;
                    await Task.Delay(250);
                }
            }

            if (multi != null && !closing && !resetting && generation == launchGeneration)
                return true;
            if (!closing)
                SetStatus(error + " Use Reset Roblox session. It keeps your saved accounts and asks before closing games.");
            return false;
        }
        finally
        {
            preparation.Release();
        }
    }

    async Task StartSelected()
    {
        var a = Selected;
        if (a == null)
            return;
        SaveSelected();
        if (a.Place <= 0)
        {
            SetStatus("Enter a valid place ID or full Roblox game link.");
            return;
        }

        await RunBatch(new[] { a }, a.Place);
    }

    async Task StartAll(bool checkedOnly = false)
    {
        if (Selected == null)
            return;
        SaveSelected();
        long place;
        try
        {
            place = Api.Place(game.Text);
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message);
            return;
        }

        await RunBatch(accounts.Where(a => !checkedOnly || a.IncludeInOverview).ToArray(), place);
    }

    void LaunchControls(bool enabled)
    {
        Action<Control> visit = null;
        visit = root =>
        {
            foreach (Control control in root.Controls)
            {
                var button = control as Button;
                if (button != null && (button.Text.StartsWith("Launch ") || button.Text == "Open checked accounts"))
                    button.Enabled = enabled;
                visit(control);
            }
        };
        visit(this);
    }

    bool Running(Account account)
    {
        return account.Process != null && !SafeExited(account.Process);
    }

    internal void ApplyLightToChecked()
    {
        if (batchBusy || resetting || closing) return;
        var targets = accounts.Where(a => a.IncludeInOverview).ToArray();
        if (targets.Length == 0) { SetStatus("Check accounts on the left first."); return; }
        var changed = targets.Where(a => !a.LightGame).ToArray();
        if (changed.Length != 0)
        {
            foreach (var a in changed) a.LightGame = true;
            try { Store.Save(accounts); }
            catch
            {
                foreach (var a in changed) a.LightGame = false;
                SetStatus("Could not save light mode. Check disk space and permissions.");
                return;
            }
            if (changed.Contains(Selected))
            {
                loading = true;
                try { lightGame.Checked = true; }
                finally { loading = false; }
            }
        }
        SetStatus("Light mode enabled for " + targets.Length + " checked accounts on next launch. Running games stay unchanged.");
    }

    void RefreshMemoryInfo()
    {
        nextMemoryRead = DateTime.UtcNow.AddSeconds(5);
        long largest = LargestClientPrivateMB(), ram = AvailableMemory(), commit = AvailableCommit();
        bool enough = GameMemoryBudget.CanLaunch(ram, commit, largest);
        string message = GameMemoryBudget.Describe(ram, commit, largest);
        if (memoryInfo.Text == message) return;
        int oldHeight = memoryInfo.Height;
        memoryInfo.Text = message;
        memoryInfo.ForeColor = enough ? Twilight.Lavender : Color.FromArgb(255, 191, 120);
        int height = TextRenderer.MeasureText(message, memoryInfo.Font, new Size(Math.Max(80, memoryInfo.Width), 0), TextFormatFlags.WordBreak).Height + 8;
        if (oldHeight != height) Twilight.FitPage(launchPage);
    }

    long LargestClientPrivateMB()
    {
        long estimate = 1400;
        foreach (var account in accounts)
        {
            try
            {
                if (Running(account))
                {
                    account.Process.Refresh();
                    estimate = Math.Max(estimate, account.Process.PrivateMemorySize64 / 1048576);
                }
            }
            catch
            {
            }
        }

        // Include unlinked clients too; their memory still contributes to pressure.
        foreach (var process in Process.GetProcessesByName("RobloxPlayerBeta"))
            using (process)
                try { estimate = Math.Max(estimate, process.PrivateMemorySize64 / 1048576); }
                catch { }

        return estimate;
    }

    bool HasLaunchHeadroom()
    {
        foreach (var account in accounts)
        {
            var window = Native.Window(account);
            if (window != IntPtr.Zero && Native.IsHungAppWindow(window)) return false;
        }
        return GameMemoryBudget.CanLaunch(AvailableMemory(), AvailableCommit(), LargestClientPrivateMB());
    }

    internal async Task RunBatch(Account[] targets, long place)
    {
        if (batchBusy || resetting)
        {
            SetStatus("Wait for the current launch/reset, or stop relaunching to cancel its queue.");
            return;
        }

        if (targets.Length == 0)
        {
            SetStatus("No accounts are selected.");
            return;
        }

        batchBusy = true;
        var releasing = browsers.Where(pair => lowMemory.Checked || targets.Contains(pair.Key))
            .Select(pair => pair.Value).OfType<AccountBrowser>().ToArray();
        if (lowMemory.Checked)
            CloseAccountBrowsers();
        LaunchControls(false);
        int generation = launchGeneration, started = 0, failed = 0, existing = 0, paused = 0;
        bool prepared = false;
        foreach (var account in targets)
            if (!Running(account))
                account.LaunchStatus = "Queued";
        list.Invalidate();
        try
        {
            if (!await EnsureMulti())
            {
                foreach (var account in targets)
                    if (!Running(account))
                        account.LaunchStatus = "Blocked — reset session";
                return;
            }

            prepared = true;
            foreach (var account in targets)
            {
                Form browser;
                if (browsers.TryGetValue(account, out browser))
                {
                    if (!browser.IsDisposed)
                        browser.Close();
                    browsers.Remove(account);
                }
            }

            // Give WebView2 time to release memory before checking launch headroom.
            if (releasing.Length != 0)
            {
                SetStatus("Waiting for account browsers to release memory...");
                await Task.WhenAny(Task.WhenAll(releasing.Select(b => b.ProfileCleanup)), Task.Delay(3000));
            }
            await Task.Delay(Math.Min(300, BatchDelayMilliseconds));
            for (int index = 0; index < targets.Length; index++)
            {
                if (closing || generation != launchGeneration)
                    break;
                var account = targets[index];
                if (Running(account))
                {
                    existing++;
                    account.LaunchStatus = "Already running";
                    continue;
                }

                if (!HasLaunchHeadroom())
                {
                    for (int next = index; next < targets.Length; next++)
                        if (!Running(targets[next]))
                        {
                            targets[next].LaunchStatus = "Paused — low memory";
                            targets[next].WantRun = false;
                            paused++;
                        }

                    break;
                }

                account.Place = place;
                account.LaunchStatus = "Starting...";
                SetStatus("Starting " + (index + 1) + "/" + targets.Length + ": " + account.Name);
                list.Invalidate();
                bool ready;
                if (BatchLaunchOverride != null)
                    ready = await BatchLaunchOverride(account);
                else
                {
                    await Launch(account, true);
                    if (account.LaunchStatus.StartsWith("Paused", StringComparison.Ordinal))
                    {
                        for (int next = index; next < targets.Length; next++)
                            if (!Running(targets[next]))
                            {
                                targets[next].WantRun = false;
                                targets[next].LaunchStatus = "Paused — resource headroom";
                                paused++;
                            }
                        break;
                    }
                    ready = false;
                    for (int wait = 0; wait < 48 && !closing && generation == launchGeneration; wait++)
                    {
                        if (Native.Window(account) != IntPtr.Zero)
                        {
                            ready = true;
                            break;
                        }

                        if (!Running(account))
                            break;
                        await Task.Delay(250);
                    }
                }

                if (generation != launchGeneration || closing)
                    break;
                if (ready)
                {
                    started++;
                    account.LaunchStatus = "Running";
                }
                else
                {
                    failed++;
                    if (!account.LaunchStatus.StartsWith("Failed"))
                        account.LaunchStatus = "Failed — no game window";
                }

                list.Invalidate();
                UpdateAccountSummary();
                if (index + 1 < targets.Length)
                    await Task.Delay(BatchDelayMilliseconds);
            }

            if (!closing)
            {
                foreach (var account in targets)
                    if ((generation != launchGeneration && !Running(account)) || account.LaunchStatus == "Queued")
                        account.LaunchStatus = "Cancelled";
                Store.Save(accounts);
                SetStatus(generation != launchGeneration ? "Launch queue stopped. Any games already started were left open." : "Launch results: " + started + " started, " + existing + " already running, " + failed + " failed" + (paused > 0 ? ", " + paused + " paused for memory. Close unused apps, then retry those accounts." : ". See each account's status on the left."));
            }
        }
        finally
        {
            batchBusy = false;
            if (!closing)
            {
                LaunchControls(!resetting);
                list.Invalidate();
                if (prepared)
                    UpdateAccountSummary();
            }
        }
    }

    internal static void ClearRuntime(Account account)
    {
        account.Clicking = account.WantRun = account.Launching = account.PreparingRejoin = false;
        account.Failures = account.Count = 0;
        account.NextClick = account.NextLaunch = account.Started = DateTime.MinValue;
        account.LinkedProcessId = 0;
        account.LinkedProcessStartedUtcTicks = 0;
        if (account.Process != null)
        {
            account.Process.Dispose();
            account.Process = null;
        }

        account.LaunchStatus = "Saved";
    }

    async Task ResetSession()
    {
        if (resetting)
            return;
        resetting = true;
        LaunchControls(false);
        StopClicks();
        StopRelaunching();
        List<RobloxClientInfo> clients;
        try
        {
            clients = await Task.Run(() => RobloxSession.Inspect());
        }
        catch
        {
            resetting = false;
            LaunchControls(!batchBusy);
            SetStatus("Could not inspect Roblox clients; saved accounts were kept.");
            return;
        }

        if (closing || IsDisposed)
            return;
        int games = clients.Count(c => c.Visible);
        if (games > 0 && MessageBox.Show("Reset will close " + games + " Roblox game window(s), ending clients that do not close normally. Unsaved game progress may be lost. Saved accounts and clicker settings stay. Continue?", "Reset Roblox session", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            resetting = false;
            LaunchControls(!batchBusy);
            return;
        }

        await preparation.WaitAsync();
        try
        {
            SetStatus("Resetting Roblox session...");
            if (overview != null && !overview.IsDisposed)
                overview.Close();
            if (interactiveLayout != null && !interactiveLayout.IsDisposed)
                interactiveLayout.Close();
            CloseAccountBrowsers();
            foreach (var overlay in overlays.Values.ToArray())
                overlay.Dispose();
            overlays.Clear();
            foreach (var client in clients.Where(c => c.Visible))
                try
                {
                    using (var process = Process.GetProcessById(client.Id))
                        if (RobloxSession.SameProcess(client, process))
                            process.CloseMainWindow();
                }
                catch
                {
                }

            if (games > 0)
                await Task.Delay(2500);
            foreach (var client in clients.Where(c => c.Visible))
                try
                {
                    using (var process = Process.GetProcessById(client.Id))
                        if (RobloxSession.SameProcess(client, process))
                            process.Kill();
                }
                catch
                {
                }

            for (int attempt = 0; attempt < 9; attempt++)
            {
                var remaining = await Task.Run(() => RobloxSession.Inspect());
                if (!remaining.Any(c => c.Visible))
                    await Task.Run(() => RobloxSession.CloseIdle(remaining));
                if (remaining.Count == 0)
                    break;
                await Task.Delay(750);
            }

            foreach (var account in accounts)
                ClearRuntime(account);
            if (multi != null)
            {
                multi.Dispose();
                multi = null;
            }

            string error;
            bool ready = RobloxSession.TryReserve(RobloxSession.LockName, out multi, out error);
            Store.Save(accounts);
            RefreshList(Selected);
            SetStatus(ready ? "Reset complete. " + accounts.Count + " saved accounts kept. The launch lock is ready—choose Launch all or Launch checked." : "Reset kept your accounts, but " + error + " Close other Roblox launchers and reset again.");
        }
        catch
        {
            SetStatus("Reset could not finish. Saved accounts were kept. Close remaining Roblox clients and try Reset session again.");
        }
        finally
        {
            preparation.Release();
            resetting = false;
            LaunchControls(!batchBusy);
        }
    }

    internal void StopRelaunching()
    {
        launchGeneration++;
        if (closing || IsDisposed)
            return;
        launchRequests.Cancel();
        launchRequests.Dispose();
        launchRequests = new CancellationTokenSource();
        foreach (var a in accounts)
            a.WantRun = false;
        SetStatus("Automatic relaunch stopped. Existing Roblox windows stay open.");
    }

    internal async Task Launch(Account a, bool manual, CancellationToken cancellation = default(CancellationToken))
    {
        if (closing || a.Launching)
            return;
        if (a.Process != null && !SafeExited(a.Process))
        {
            SetStatus(a.Name + " already has a running window.");
            return;
        }

        a.Launching = true;
        a.LaunchStatus = "Requesting launch...";
        int generation = launchGeneration;
        long place = a.Place;
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (manual)
                a.Failures = 0;
            a.WantRun = true;
            string player = FindPlayer();
            if (!VerifyPlayer(player))
                throw new Exception("Roblox executable signature could not be verified. Reinstall Roblox from its official website.");
            string ticket;
            if (RequestTicket != null)
                ticket = await RequestTicket(a);
            else
                using (var request = CancellationTokenSource.CreateLinkedTokenSource(launchRequests.Token, cancellation))
                    ticket = await Api.Ticket(a, request.Token);
            cancellation.ThrowIfCancellationRequested();
            if (closing || generation != launchGeneration || !a.WantRun || !accounts.Contains(a))
                return;
            if (place <= 0)
                throw new Exception("Select a valid game before launching.");
            if (!HasLaunchHeadroom())
            {
                a.WantRun = false;
                a.LaunchStatus = "Paused — memory headroom";
                SetStatus("Launch paused: low RAM/commit headroom or an existing game is unresponsive. Let games settle or free memory before retrying.");
                return;
            }
            LightGameSettings settings;
            using (var request = CancellationTokenSource.CreateLinkedTokenSource(launchRequests.Token, cancellation))
            using (settings = await PrepareGameSettings(a, request.Token))
            {
                if (closing || generation != launchGeneration || !a.WantRun || !accounts.Contains(a)) return;
                request.Token.ThrowIfCancellationRequested();
                if (a.Process != null) a.Process.Dispose();
                a.Process = StartPlayer(player, Api.LaunchUri(ticket, place));
                a.GraphicsRestoredAfterExit = false;
                a.Started = DateTime.UtcNow;
                a.NextLaunch = DateTime.UtcNow.AddSeconds(30);
                RememberWindowLink(a);
                // Roblox reads its preferences during startup. Keep the scoped values
                // until the real window appears; never resize or close another client.
                if (settings != null && a.Process != null)
                {
                    for (int attempt = 0; attempt < 80 && !SafeExited(a.Process); attempt++)
                    {
                        var window = Native.Window(a);
                        if (window != IntPtr.Zero)
                        {
                            await Task.Delay(750, request.Token);
                            if (a.LightGame && !closing)
                            {
                                Rectangle area = Screen.FromHandle(window).WorkingArea;
                                var size = new Size(Math.Min(400, area.Width), Math.Min(260, area.Height));
                                Native.PlaceWindowAsync(window, new Rectangle(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2, size.Width, size.Height));
                            }
                            break;
                        }
                        await Task.Delay(250, request.Token);
                    }
                }
            }
            try
            {
                Store.Save(accounts);
            }
            catch
            {
            }

            a.LaunchStatus = "Starting game...";
            SetStatus(settings != null && settings.RestoreFailed ? "Game launch requested; Roblox preferences could not be restored yet. Recovery data was kept. Restart the launcher before another launch." : "Launch requested for " + a.Name + (a.LightGame ? " with the light preset. Use Focus selected for a larger view, or Back to small." : " with your normal Roblox preferences."));
        }
        catch (OperationCanceledException)
        {
            a.WantRun = false;
            a.LaunchStatus = a.Process != null && !SafeExited(a.Process) ? "Game running — automation stopped" : "Cancelled";
        }
        catch (Exception ex)
        {
            if (closing || generation != launchGeneration)
                return;
            a.Failures++;
            a.LaunchStatus = "Failed: " + ex.Message;
            a.NextLaunch = DateTime.UtcNow.AddSeconds(Math.Min(300, 15 * Math.Pow(2, Math.Min(5, a.Failures))));
            if (a.Failures >= 5)
            {
                a.WantRun = false;
                a.Clicking = false;
            }

            SetStatus(a.Name + ": " + ex.Message + (a.Failures >= 5 ? " Automatic retries stopped after 5 failures." : ""));
        }
        finally
        {
            a.Launching = false;
        }
    }

    static bool SafeExited(Process p)
    {
        try
        {
            return p.HasExited;
        }
        catch
        {
            return true;
        }
    }

    void StartClick()
    {
        var a = Selected;
        if (a == null)
            return;
        SaveSelected();
        if (Native.Window(a) == IntPtr.Zero)
        {
            SetStatus("Launch this account's Roblox window first.");
            return;
        }

        if (a.Interval < 100)
        {
            SetStatus("Set an interval of at least 100 milliseconds.");
            return;
        }

        BeginAccountClicks(a);
    }

    internal void BeginAccountClicks(Account account)
    {
        if (account.TakeTurns && !StopHotkeyReady)
        {
            account.Clicking = false;
            account.DeliveryStatus = "Blocked: F8 stop shortcut is unavailable";
            SetStatus("Take turns requires the F8 stop shortcut. Close the other app that has F8 registered and reopen this launcher, or choose a mode that does not switch focus.");
            return;
        }
        account.ClickRevision++;
        account.Count = account.SkippedClicks = 0;
        account.NextClick = DateTime.UtcNow;
        account.DeliveryStatus = account.TakeTurns ? "Waiting for focus turn" : account.Foreground ? "Waiting for active game" : "Background mode; verify in-game";
        account.Clicking = true;
        tick.Interval = 50;
        SetStatus(account.TakeTurns ? "Take turns enabled for " + account.Name + ": mouse and focus will switch. F8 or Focus/Back stops all clicks." : "Autoclicker enabled for " + account.Name + ". Background messages may be ignored; choose Take turns if needed. F8 stops all.");
    }

    internal void StartCheckedClickers()
    {
        int started = 0, skipped = 0;
        foreach (var account in accounts.Where(a => a.IncludeInOverview))
        {
            if (ClickWindow(account) == IntPtr.Zero || account.Interval < 100)
            {
                account.DeliveryStatus = "Not started: launch/link game and set interval >= 100 ms";
                skipped++;
                continue;
            }
            BeginAccountClicks(account);
            if (account.Clicking) started++; else skipped++;
        }
        SetStatus(started + " account clicker(s) started; " + skipped + " skipped. Each uses its own saved settings. F8 stops all; Focus/Back pauses for manual play.");
    }

    void StopClicks()
    {
        ClickDelivery.ReleaseHeldInput();
        foreach (var a in accounts)
        {
            a.Clicking = false;
            a.ClickRevision++;
            a.DeliveryStatus = "Stopped";
        }
        clickRequests.Cancel();
        if (!closing && !IsDisposed)
        {
            clickRequests.Dispose();
            clickRequests = new CancellationTokenSource();
        }
        if (!closing && !IsDisposed) tick.Interval = 1000;
        SetStatus("All autoclickers stopped.");
    }

    async Task Pick()
    {
        var a = Selected;
        if (a == null || Native.Window(a) == IntPtr.Zero)
        {
            SetStatus("Launch the selected account first.");
            return;
        }

        SetStatus("Move the cursor over the target inside " + a.Name + "'s window. Picking in 3 seconds...");
        await Task.Delay(3000);
        if (IsDisposed || Selected != a)
            return;
        var h = Native.Window(a);
        var p = Cursor.Position;
        Native.Rect r;
        if (h == IntPtr.Zero || !Native.ScreenToClient(h, ref p) || !Native.GetClientRect(h, out r) || p.X < 0 || p.Y < 0 || p.X >= r.Right || p.Y >= r.Bottom)
        {
            SetStatus("Cursor was outside the target window. Try Pick again.");
            return;
        }

        xpos.Value = p.X;
        ypos.Value = p.Y;
        current.Checked = false;
        SetStatus("Picked client position " + p.X + ", " + p.Y + " for " + a.Name + ".");
    }

    internal async Task Tick()
    {
        if (busy || closing || IsDisposed)
            return;
        busy = true;
        try
        {
            DateTime now = DateTime.UtcNow;
            foreach (var a in accounts.ToArray())
            {
                if (a.Process != null && SafeExited(a.Process) && !a.GraphicsRestoredAfterExit)
                {
                    a.GraphicsRestoredAfterExit = LightGameSettings.Recover(LightGameSettings.SettingsPath, Path.Combine(Store.Root, "light-game-settings.json"));
                }
                IntPtr h = a.Clicking ? ClickWindow(a) : IntPtr.Zero;
                if (a.Clicking && h == IntPtr.Zero) a.DeliveryStatus = "Waiting for game window";
                if (a.Clicking && h != IntPtr.Zero && now >= a.NextClick)
                {
                    int x = a.X, y = a.Y;
                    if (a.Current)
                    {
                        var p = Cursor.Position;
                        if (Native.ScreenToClient(h, ref p))
                        {
                            x = p.X;
                            y = p.Y;
                        }
                    }

                    int revision = a.ClickRevision;
                    Func<bool> enabled = () => !closing && !IsDisposed && a.Clicking && a.ClickRevision == revision && accounts.Contains(a) && ClickWindow(a) == h;
                    var outcome = await ClickDelivery.Deliver(h, x, y, a.Button, a.Double, a.TakeTurns ? 2 : a.Foreground ? 1 : 0, clickRequests.Token, enabled);
                    if (!enabled()) continue;
                    a.DeliveryStatus = outcome.Status;
                    if (outcome.Sent)
                    {
                        a.Count++;
                        if (a.Repeat > 0 && a.Count >= a.Repeat)
                        {
                            a.Clicking = false;
                            a.DeliveryStatus = "Repeat count complete";
                        }
                    }
                    else a.SkippedClicks++;

                    a.NextClick = DateTime.UtcNow.AddMilliseconds((double)Math.Max(100, a.Interval));
                }

                if (!batchBusy && !resetting && a.WantRun && a.Rejoin && !a.Launching && !a.PreparingRejoin && now >= a.NextLaunch && (a.Process == null || SafeExited(a.Process)))
                {
                    if (a.Process != null)
                    {
                        if ((now - a.Started).TotalSeconds < 120)
                            a.Failures++;
                        else
                            a.Failures = 0;
                        a.Process.Dispose();
                        a.Process = null;
                    }

                    if (a.Failures >= 5)
                    {
                        a.WantRun = false;
                        a.Clicking = false;
                        SetStatus(a.Name + ": repeated early exits; automatic relaunch stopped.");
                    }
                    else if (!HasLaunchHeadroom())
                    {
                        a.LaunchStatus = "Paused — low memory"; a.NextLaunch = DateTime.UtcNow.AddSeconds(15);
                    }
                    else BeginRelaunch(a);
                }
            }

            if ((now - lastUi).TotalMilliseconds > 500)
            {
                lastUi = now;
                if (now >= nextMemoryRead && WindowState != FormWindowState.Minimized && launchPage.Visible)
                    RefreshMemoryInfo();
                if (WindowState != FormWindowState.Minimized)
                    list.Invalidate();
                var a = Selected;
                UpdateAccountSummary();
                string nextStatus = a == null ? "Select or add an account." : a.Name + " — " + (a.Clicking ? "ON" : "stopped") + " | " + a.Count + " sent | " + a.SkippedClicks + " skipped\n" + a.DeliveryStatus + ". Sending is not proof the game accepted it.";
                if (clickStatus.Text != nextStatus)
                {
                    clickStatus.Text = nextStatus;
                    if (clickPage.Visible && WindowState != FormWindowState.Minimized)
                        Twilight.FitPage(clickPage);
                }
            }
        }
        finally
        {
            busy = false;
            if (!closing && !IsDisposed)
                tick.Interval = accounts.Any(a => a.Clicking) ? 50 : 1000;
        }
    }

    void Tile()
    {
        ShowAll(false);
    }

    async void BeginRelaunch(Account account)
    {
        account.PreparingRejoin = true;
        account.NextLaunch = DateTime.UtcNow.AddSeconds(15);
        int generation = launchGeneration;
        try
        {
            if (await EnsureMulti())
                if (!closing && generation == launchGeneration && account.WantRun && accounts.Contains(account))
                    await Launch(account, false);
        }
        catch { account.WantRun = false; SetStatus("Automatic relaunch stopped after an error. Other accounts' clickers were kept independent."); }
        finally { account.PreparingRejoin = false; }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && m.WParam == new IntPtr(1))
            StopClicks();
        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            closing = true;
            launchGeneration++;
            launchRequests.Cancel();
            launchRequests.Dispose();
            clickRequests.Cancel();
            ClickDelivery.ReleaseHeldInput();
            clickRequests.Dispose();
            CloseAccountBrowsers();
            tick.Dispose();
            overlayTimer.Dispose();
            foreach (var overlay in overlays.Values.ToArray())
                overlay.Dispose();
            if (overview != null)
                overview.Dispose();
            if (interactiveLayout != null)
                interactiveLayout.Dispose();
            if (multi != null)
            {
                multi.Dispose();
                multi = null;
            }

            if (IsHandleCreated)
                Native.UnregisterHotKey(Handle, 1);
        }

        base.Dispose(disposing);
    }
}

public static class Trust
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileInfo
    {
        public uint Size;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string Path;
        public IntPtr Handle, Subject;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Data
    {
        public uint Size;
        public IntPtr Policy, Sip;
        public uint UI, Revocation, Choice;
        public IntPtr File;
        public uint StateAction;
        public IntPtr State;
        public IntPtr URL;
        public uint Flags, Context;
    }

    [DllImport("wintrust.dll", ExactSpelling = true, PreserveSig = true)]
    static extern int WinVerifyTrust(IntPtr hwnd, [In] ref Guid action, ref Data data);
    public static bool Roblox(string path)
    {
        IntPtr p = IntPtr.Zero;
        try
        {
            var f = new FileInfo
            {
                Size = (uint)Marshal.SizeOf(typeof(FileInfo)),
                Path = path
            };
            p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(FileInfo)));
            Marshal.StructureToPtr(f, p, false);
            var d = new Data
            {
                Size = (uint)Marshal.SizeOf(typeof(Data)),
                UI = 2,
                Choice = 1,
                File = p,
                Flags = 0x1000
            };
            var guid = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            if (WinVerifyTrust(new IntPtr(-1), ref guid, ref d) != 0)
                return false;
            using (var cert = new System.Security.Cryptography.X509Certificates.X509Certificate2(System.Security.Cryptography.X509Certificates.X509Certificate.CreateFromSignedFile(path)))
            {
                return cert.GetNameInfo(System.Security.Cryptography.X509Certificates.X509NameType.SimpleName, false) == "Roblox Corporation";
            }
        }
        catch
        {
            return false;
        }
        finally
        {
            if (p != IntPtr.Zero)
            {
                Marshal.DestroyStructure(p, typeof(FileInfo));
                Marshal.FreeHGlobal(p);
            }
        }
    }
}

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Contains("--self-test"))
            return Tests.WithMessageLoop(Tests.Run);
        if (args.Contains("--browser-test"))
            return BrowserTest.Run();
        if (args.Contains("--play-button-test"))
            return BrowserPlayTest.Run();
        if (args.Contains("--memory-browser-test"))
            return Tests.WithMessageLoop(Tests.RunBrowserMemoryChecks);
        if (args.Contains("--account-test"))
            return AccountDiagnostics.Run();
        if (args.Contains("--ticket-test"))
            return AccountDiagnostics.Run(true);
        if (args.Contains("--account-browser-test"))
            return BrowserTest.Run(true);
        bool created;
        using (var one = new Mutex(false, "Local\\RobloxAltsWindows.App", out created))
        {
            if (!created)
            {
                MessageBox.Show("RobloxAltsWindows is already running.");
                return 1;
            }

            try
            {
                Application.Run(new MainForm());
                return 0;
            }
            catch
            {
                MessageBox.Show("RobloxAltsWindows could not open its saved data. Your existing data was preserved. Check the README recovery instructions.");
                return 1;
            }
        }
    }
}

public static class Tests
{
    public static int WithMessageLoop(Func<int> test)
    {
        int result = 1;
        using (var host = new QuietTestForm { ShowInTaskbar = false, Opacity = 0, StartPosition = FormStartPosition.Manual, Location = new Point(-8000, -8000) })
        {
            host.Shown += delegate
            {
                try { result = test(); }
                finally { host.Close(); }
            };
            Application.Run(host);
        }
        return result;
    }

    static void Check(bool ok, string name)
    {
        if (!ok)
            throw new Exception(name);
    }

    public static int Run()
    {
        var results = new List<string>();
        string originalRoot = Store.Root;
        Store.Root = Path.Combine(Path.GetTempPath(), "RobloxAltsWindows-suite-" + Guid.NewGuid().ToString("N"));
        try
        {
            Check(Api.Place("123") == 123, "place number");
            Check(Api.Place("https://www.roblox.com/games/123/test") == 123, "place link");
            foreach (string s in new[]
            {
                "0",
                "-1",
                "https://www.roblox.com.evil.test/games/123",
                "https://evil.test/games/1",
                "http://www.roblox.com/games/1",
                "https://user@www.roblox.com/games/1",
                "https://www.roblox.com:444/games/1",
                "123+gameinfo:bad"
            }

            )
            {
                bool rejected = false;
                try
                {
                    Api.Place(s);
                }
                catch
                {
                    rejected = true;
                }

                Check(rejected, "invalid place");
            }

            results.Add("PASS: place inputs and hostile links");
            Check(Login.Allowed("https://www.roblox.com/login") && !Login.Allowed("https://roblox.com.evil.test/") && !Login.Allowed("file:///C:/"), "login allowlist");
            Check(!Login.Allowed("https://user@www.roblox.com/login") && !Login.Allowed("https://www.roblox.com:444/login"), "login URL credentials and ports");
            results.Add("PASS: sign-in navigation allowlist");
            byte[] raw = Encoding.UTF8.GetBytes("test-session"), sealedData = Store.Seal(raw);
            Check(Store.Open(sealedData).SequenceEqual(raw), "DPAPI roundtrip");
            sealedData[sealedData.Length - 1] ^= 1;
            bool failed = false;
            try
            {
                Store.Open(sealedData);
            }
            catch (CryptographicException)
            {
                failed = true;
            }

            Check(failed, "corrupt vault rejection");
            results.Add("PASS: Windows DPAPI storage and corruption rejection");
            string old = Store.Root;
            Store.Root = Path.Combine(Path.GetTempPath(), "RobloxAltsWindows-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var a = new Account
                {
                    Id = 1,
                    Name = "test",
                    Cookie = "sensitive-test-cookie",
                    Clicking = true,
                    WantRun = true,
                    Rejoin = true
                };
                Store.Save(new List<Account> { a });
                Store.Save(new List<Account> { a });
                var b = Store.Load().Single();
                Check(b.Cookie == a.Cookie && !b.Clicking && !b.WantRun && b.Rejoin, "storage reset");
                Check(!Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(Store.Root, "accounts.dat"))).Contains(a.Cookie), "no plaintext storage");
            }
            finally
            {
                Directory.Delete(Store.Root, true);
                Store.Root = old;
            }

            results.Add("PASS: atomic save, encrypted cookie, automation off after restart");
            Check(Api.LaunchUri("a+b", 123).Contains("gameinfo:a%2Bb"), "ticket encoding");
            Check(Api.PlaceFromPlayerLink(Api.LaunchUri("unused-ticket", 123)) == 123, "place-only player-link extraction");
            Check(Api.PlaceFromPlayerLink("roblox-player:1+placelauncherurl:" + Uri.EscapeDataString("https://evil.test/Game/PlaceLauncher.ashx?placeId=123")) == 0, "player-link host rejection");
            long bridged;
            Check(BrowserPlayBridge.TryRead("https://www.roblox.com/games/123/Test", "play:123", out bridged) && bridged == 123, "browser play bridge");
            Check(!BrowserPlayBridge.TryRead("https://evil.test/games/123/Test", "play:123", out bridged) && !BrowserPlayBridge.TryRead("https://www.roblox.com/games/123/Test", "play:999", out bridged), "browser play source and place matching");
            Check(Store.Json.Deserialize<Account>("{\"Id\":1}").IncludeInOverview, "old accounts default to checked");
            Check(!Native.Click(IntPtr.Zero, 0, 0, 0, false), "invalid click target");
            results.Add("PASS: launch encoding and invalid click target");
            using (var target = new ClickProbe())
            using (var other = new ClickProbe())
            {
                var handle = target.Handle;
                var otherHandle = other.Handle;
                Check(!Native.Click(handle, -1, 4, 0, false), "out of bounds");
                Check(Native.Click(handle, 10, 10, 0, true), "post click");
                Application.DoEvents();
                Check(target.Down == 2 && target.Up == 2, "targeted double click");
                Check(other.Down == 0 && other.Up == 0, "second window untouched");
                Check(Native.Click(handle, 10, 10, 1, true), "right double click");
                Application.DoEvents();
                Check(target.RightDown == 2 && target.RightUp == 2, "targeted right double click");
                Check(!Native.IsTargetAtPoint(IntPtr.Zero, new Point(0, 0)), "missing foreground target rejection");
            }

            results.Add("PASS: click bounds and target-only double-click delivery");
            VerifyAutomation(results);
            Check(Trust.Roblox(Api.Player()), "installed Roblox signature");
            results.Add("PASS: installed Roblox publisher and Windows trust validation");
            VerifyOverviewAndOverlay(results);
            VerifyNonBlockingLayout(results);
            VerifySessionResetAndBatch(results);
            VerifyMemoryMode(results);
            VerifyIndependentClickers(results);
            LightGameSettingsTests.Verify(results, task => Finish(task));
            VerifyFocusAndSmallWindows(results);
            Store.Save(new List<Account> { new Account { Id = 99, Name = "DemoAccount", Cookie = "test-only-session" } });
            using (var f = new MainForm())
            {
                Check(f.Text.StartsWith("RobloxAltsWindows"), "UI smoke");
                Check(Twilight.AppIcon != null && f.Icon == Twilight.AppIcon, "manager uses the embedded application icon");
                f.ShowInTaskbar = false;
                f.DiagnosticMode = true;
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-4000, -4000);
                f.Show();
                Application.DoEvents();
                Check(f.AccountSummaryText.Contains("DemoAccount") && f.AccountSummaryText.Contains("saved"), "saved account visible in summary");
                f.Size = new Size(1536, 820);
                Application.DoEvents();
                f.Size = new Size(1000, 700);
                Application.DoEvents();
                f.Size = new Size(1536, 820);
                Application.DoEvents();
                using (var wide = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(wide, new Rectangle(Point.Empty, wide.Size));
                    wide.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview-wide.png"));
                }
                f.Size = new Size(900, 700);
                Application.DoEvents();
                using (var bitmap = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bitmap, new Rectangle(0, 0, f.Width, f.Height));
                    bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview.png"));
                }

                f.Size = new Size(640, 480);
                f.PerformLayout();
                Application.DoEvents();
                f.ShowPage(false);
                Application.DoEvents();
                Check(f.CompactLayoutFits(), "compact launch page fits");
                using (var bitmap = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview-compact.png"));
                }

                f.ShowPage(true);
                Application.DoEvents();
                Check(f.CompactLayoutFits(), "compact clicker page fits");
                using (var bitmap = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview-compact-clicker.png"));
                }
            }

            results.Add("PASS: saved-account summary and both pages fit a 640x480 window");
            File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test-results.txt"), results);
            return 0;
        }
        catch (Exception ex)
        {
            results.Add("FAIL: " + ex.Message);
            File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test-results.txt"), results);
            return 1;
        }
        finally
        {
            string testRoot = Store.Root;
            Store.Root = originalRoot;
            try
            {
                if (Directory.Exists(testRoot))
                    Directory.Delete(testRoot, true);
            }
            catch
            {
            }
        }
    }

    static void Finish(Task task, int milliseconds = 3000, string name = "test timed out")
    {
        var timeout = Stopwatch.StartNew();
        while (!task.IsCompleted && timeout.ElapsedMilliseconds < milliseconds)
        {
            Application.DoEvents();
            Thread.Sleep(5);
        }

        Check(task.IsCompleted, name);
        task.GetAwaiter().GetResult();
    }

    static T Field<T>(object instance, string name)
    {
        return (T)instance.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(instance);
    }

    static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (Control descendant in Descendants(child)) yield return descendant;
        }
    }

    static void Until(Func<bool> condition, string name)
    {
        var timeout = Stopwatch.StartNew();
        while (!condition() && timeout.ElapsedMilliseconds < 3000)
        {
            Application.DoEvents();
            Thread.Sleep(5);
        }
        Check(condition(), name);
    }

    static void VerifyMemoryMode(List<string> results)
    {
        Store.Save(new List<Account>());
        using (var form = new MainForm())
        using (var running = Process.GetCurrentProcess())
        {
            // Keep the UI synchronization context alive as individual test browsers close.
            IntPtr managerHandle = form.Handle;
            form.DiagnosticMode = true;
            form.ShowInTaskbar = false;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-4000, -4000);
            form.Show();
            Application.DoEvents();
            form.accounts.AddRange(new[]
            {
                new Account { Id = 11, Name = "Memory one", Cookie = "dummy-one" },
                new Account { Id = 12, Name = "Memory two", Cookie = "dummy-two" },
                new Account { Id = 13, Name = "Unchecked", IncludeInOverview = false },
                new Account { Id = 14, Name = "Running", Process = running }
            });
            Store.Save(form.accounts);
            byte[] saved = File.ReadAllBytes(Path.Combine(Store.Root, "accounts.dat"));
            var created = new List<Form>();
            form.CreateAccountBrowser = (account, launch) =>
            {
                var browser = new QuietTestForm { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000) };
                created.Add(browser);
                return browser;
            };
            var mode = Field<CheckBox>(form, "lowMemory");
            Check(mode.Checked, "low-memory mode defaults on");
            Task queue = form.OpenCheckedAccounts();
            Check(created.Count == 1 && !queue.IsCompleted, "only the first checked account browser opens");
            Finish(form.OpenCheckedAccounts());
            Check(created.Count == 1, "duplicate browser queue is rejected");
            created[0].Close();
            Until(() => created.Count == 2, "closing the first browser opens the next account");
            Check(created[0].IsDisposed && !created[1].IsDisposed, "sequential browsers never overlap");
            created[1].Dispose();
            Finish(queue, 3000, "sequential queue completion timed out");
            Check(created.Count == 2, "unchecked and running accounts are skipped");

            created.Clear();
            queue = form.OpenCheckedAccounts();
            Descendants(form).OfType<Button>().Single(b => b.Text == "Close account browsers").PerformClick();
            Finish(queue, 3000, "close-browser cancellation timed out");
            Check(created.Count == 1 && created.All(b => b.IsDisposed), "close browsers cancels the queued accounts");
            Check(!running.HasExited && form.accounts[3].Process == running && saved.SequenceEqual(File.ReadAllBytes(Path.Combine(Store.Root, "accounts.dat"))), "closing browsers leaves games and stored accounts unchanged");

            created.Clear();
            mode.Checked = false;
            Finish(form.OpenCheckedAccounts(), 3000, "parallel queue timed out");
            Check(created.Count == 2 && created.All(b => !b.IsDisposed), "parallel mode opens both checked idle accounts");
            mode.Checked = true;
            Check(created.All(b => b.IsDisposed), "enabling low-memory mode closes existing browsers");
            created.Clear();
            queue = form.OpenCheckedAccounts();
            mode.Checked = false;
            Finish(queue, 3000, "mode-change cancellation timed out");
            Check(created.Count == 1 && created[0].IsDisposed, "changing mode cancels a sequential queue");

            var timer = Field<System.Windows.Forms.Timer>(form, "tick");
            Check(timer.Interval == 1000, "idle automation polls once a second");
            form.accounts[0].Clicking = true;
            Finish(form.Tick());
            Check(timer.Interval == 50, "active clicker switches to fast polling");
            Native.PostMessage(form.Handle, 0x312, new IntPtr(1), IntPtr.Zero);
            Application.DoEvents();
            Check(timer.Interval == 1000 && !form.accounts[0].Clicking, "F8 immediately restores idle polling");
            Check(Field<System.Windows.Forms.Timer>(form, "overlayTimer").Interval == 1000, "no visible overlay uses slower polling");

            form.FindPlayer = () => "test-player";
            form.VerifyPlayer = p => true;
            int starts = 0;
            form.StartPlayer = (p, uri) => { starts++; return null; };
            form.PrepareGameSettings = (a, c) => Task.FromResult<LightGameSettings>(null);
            form.AvailableMemory = form.AvailableCommit = () => long.MaxValue;
            var ticket = new TaskCompletionSource<string>();
            form.RequestTicket = a => ticket.Task;
            using (var cancellation = new CancellationTokenSource())
            {
                form.accounts[0].Place = 123;
                Task launch = form.Launch(form.accounts[0], true, cancellation.Token);
                cancellation.Cancel();
                ticket.SetResult("dummy-ticket");
                Finish(launch);
                Check(starts == 0 && !form.accounts[0].WantRun && form.accounts[0].LaunchStatus == "Cancelled", "closing browser cancels pending launch without enabling retries");
            }

            created.Clear();
            mode.Checked = true;
            queue = form.OpenCheckedAccounts();
            form.Dispose();
            Finish(queue, 3000, "manager disposal cancellation timed out");
            Check(created.Count == 1 && created[0].IsDisposed && !running.HasExited, "manager disposal cancels browsers and leaves game processes alive");
        }
        results.Add("PASS: sequential/parallel browser modes; checked/running filters; duplicate and cancelled queues; close/mode-change/dispose preserve accounts and processes; pending browser launch cancellation; idle/active/F8 polling");
    }

    public static int RunBrowserMemoryChecks()
    {
        string originalRoot = Store.Root;
        Store.Root = Path.Combine(Path.GetTempPath(), "RobloxAltsWindows-memory-" + Guid.NewGuid().ToString("N"));
        string result;
        int code = 1;
        try
        {
            var account = new Account { Id = 1, Name = "Synthetic browser" };
            Func<AccountBrowser> create = () => new AccountBrowser(account, (a, p, c) => Task.FromResult(true))
            {
                DiagnosticMode = true, ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual, Location = new Point(-4000, -4000)
            };
            using (var browser = create())
            {
                browser.InitializeOverride = core =>
                {
                    core.NavigateToString("<html><body>Isolated memory-mode check</body></html>");
                    return Task.FromResult(true);
                };
                browser.Show();
                Until(() => browser.InitializationStarted, "account browser initialization begins");
                Finish(browser.Initialization, 30000);
                var web = Field<WebView2>(browser, "web");
                Check(web.CoreWebView2 != null, "real account browser initialized without credentials");
                browser.SetMemoryTarget(true);
                Check(web.CoreWebView2.MemoryUsageTargetLevel == CoreWebView2MemoryUsageTargetLevel.Low, "inactive browser requests lower memory");
                browser.SetMemoryTarget(false);
                Check(web.CoreWebView2.MemoryUsageTargetLevel == CoreWebView2MemoryUsageTargetLevel.Normal, "reactivated browser restores normal memory target");
                browser.WindowState = FormWindowState.Minimized;
                Until(() => web.CoreWebView2.IsSuspended, "minimized browser suspends");
                browser.WindowState = FormWindowState.Normal;
                Until(() => web.Visible && !web.CoreWebView2.IsSuspended, "restoring resumes WebView2");
                browser.Close();
                Finish(browser.ProfileCleanup, 30000);
                Check(web.IsDisposed, "closing account browser disposes WebView2");
            }
            using (var early = create())
            {
                bool configured = false;
                early.InitializeOverride = core => { configured = true; return Task.FromResult(true); };
                early.Show();
                Until(() => early.InitializationStarted, "early-close browser initialization begins");
                early.Close();
                Finish(early.Initialization, 30000);
                Finish(early.ProfileCleanup, 30000);
                Check(!configured && early.IsDisposed, "closing during initialization never configures or navigates a late browser");
            }
            Check(!Directory.Exists(Store.Root) || Directory.GetDirectories(Store.Root).Length == 0, "both temporary browser profiles were removed");
            result = "PASS: actual WebView2 initializes with synthetic content and no saved accounts; memory targets and minimize/suspend/restore apply; Close disposes WebView2 and removes its profile; closing during initialization safely cleans the late environment. No Roblox games were launched or closed.";
            code = 0;
        }
        catch (Exception ex) { result = "FAIL: " + ex.Message; }
        finally
        {
            string testRoot = Store.Root;
            Store.Root = originalRoot;
            if (Directory.Exists(testRoot) && Directory.GetFileSystemEntries(testRoot).Length == 0)
                Directory.Delete(testRoot);
        }
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "memory-browser-test-results.txt"), result);
        return code;
    }

    static void VerifyAutomation(List<string> results)
    {
        using (var form = new MainForm())
        {
            var a = new Account
            {
                Name = "test",
                Place = 123,
                Rejoin = true
            };
            form.accounts.Add(a);
            form.FindPlayer = () => "test-player";
            form.VerifyPlayer = p => true;
            form.PrepareLaunchOverride = () => Task.FromResult(true); form.AvailableMemory = form.AvailableCommit = () => long.MaxValue;
            form.PrepareGameSettings = (account, c) => Task.FromResult<LightGameSettings>(null);
            int starts = 0;
            form.StartPlayer = (p, u) =>
            {
                starts++;
                return null;
            };
            var pending = new TaskCompletionSource<string>();
            form.RequestTicket = account => pending.Task;
            Task launch = form.Launch(a, true);
            Check(a.Launching && !launch.IsCompleted, "launch waiting for ticket");
            form.StopRelaunching();
            pending.SetResult("test-ticket");
            Finish(launch);
            Check(starts == 0 && !a.WantRun && !a.Launching, "pending launch cancelled by stop");
            a.Clicking = true;
            var b = new Account
            {
                Name = "second-test",
                Clicking = true
            };
            form.accounts.Add(b);
            Native.PostMessage(form.Handle, 0x312, new IntPtr(1), IntPtr.Zero);
            Application.DoEvents();
            Check(!a.Clicking && !b.Clicking, "F8 message stops every clicker");
            form.RequestTicket = account =>
            {
                throw new HttpRequestException("Simulated offline connection");
            };
            Finish(form.Launch(a, true));
            Check(a.Failures == 1 && a.Process == null, "initial launch failure tracked");
            for (int retry = 0; retry < 4; retry++)
            {
                a.NextLaunch = DateTime.UtcNow.AddSeconds(-1);
                Finish(form.Tick());
            }

            Check(a.Failures == 5 && !a.WantRun && starts == 0, "initial-failure retry limit");
        }

        results.Add("PASS: stop cancels pending launch; F8 stops both accounts; failed first launch retries and stops after five failures");
    }

    static void VerifyOverviewAndOverlay(List<string> results)
    {
        foreach (int count in new[]
        {
            0,
            1,
            2,
            3,
            6,
            12
        }

        )
        {
            var area = new Rectangle(0, 0, 1280, 720);
            Rectangle[] grid = OverviewForm.Grid(count, area);
            Check(grid.Length == count && grid.All(r => area.Contains(r)), "overview grid bounds");
            for (int i = 0; i < grid.Length; i++)
                for (int j = i + 1; j < grid.Length; j++)
                    Check(!grid[i].IntersectsWith(grid[j]), "overview tiles do not overlap");
        }

        using (var first = new ClickProbe())
        using (var second = new ClickProbe())
        {
            first.ShowInTaskbar = second.ShowInTaskbar = false;
            first.StartPosition = second.StartPosition = FormStartPosition.Manual;
            first.Location = new Point(-3500, -3500);
            second.Location = new Point(-3300, -3500);
            first.Show();
            second.Show();
            Application.DoEvents();
            PreviewSource[] sources =
            {
                new PreviewSource
                {
                    Name = "Test one",
                    Window = first.Handle
                },
                new PreviewSource
                {
                    Name = "Test two",
                    Window = second.Handle
                }
            };
            using (var overview = new OverviewForm(() => sources))
            {
                overview.DiagnosticMode = true;
                overview.WindowState = FormWindowState.Normal;
                overview.Bounds = new Rectangle(-4000, -4000, 800, 600);
                overview.Show();
                Application.DoEvents();
                overview.RefreshSources();
                Check(overview.TileCount == 2 && overview.RegisteredPreviewCount == 2, "two real DWM thumbnail registrations");
                sources = sources.Take(1).ToArray();
                overview.RefreshSources();
                Check(overview.TileCount == 1 && overview.RegisteredPreviewCount == 1, "overview follows running count");
                overview.Close();
                Check(!first.IsDisposed && !second.IsDisposed, "closing overview preserves source windows");
            }
        }

        var account = new Account
        {
            Name = "Overlay test",
            Interval = 1000,
            Clicking = true
        };
        var other = new Account
        {
            Name = "Other account",
            Interval = 2000
        };
        int saves = 0;
        using (var overlay = new ClickerOverlay(account, () => saves++, () => account.Clicking = !account.Clicking))
        {
            var field = typeof(ClickerOverlay).GetField("milliseconds", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            ((NumericUpDown)field.GetValue(overlay)).Value = 250;
            Check(account.Interval == 1250 && !account.Clicking && other.Interval == 2000 && saves == 1, "overlay settings stay per-account and pause during edits");
            overlay.ExpandSettings();
            overlay.Location = new Point(-4000, -4000);
            overlay.Show();
            Application.DoEvents();
            using (var bitmap = new Bitmap(overlay.Width, overlay.Height))
            {
                overlay.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview-overlay.png"));
            }
        }

        results.Add("PASS: grid layouts for 0–12 windows; real DWM previews; dynamic window count; overview close preserves windows; independent overlay settings");
    }

    static void VerifySessionResetAndBatch(List<string> results)
    {
        string name = "Local\\RobloxAltsWindows-Test-" + Guid.NewGuid().ToString("N");
        Mutex lease, other;
        string error;
        using (var occupied = new EventWaitHandle(false, EventResetMode.ManualReset, name))
        {
            Check(!RobloxSession.TryReserve(name, out lease, out error) && lease == null && !occupied.SafeWaitHandle.IsClosed, "existing event is never taken over");
        }

        Check(RobloxSession.TryReserve(name, out lease, out error), "released event allows fresh reservation");
        using (lease)
            Check(!RobloxSession.TryReserve(name, out other, out error) && other == null, "another launch lock is not stolen");
        Check(RobloxSession.IdleEligible(true, true, false, true, false, 10, 150), "verified idle tray accepted");
        Check(!RobloxSession.IdleEligible(true, true, true, true, false, 10, 150), "visible game rejected from idle cleanup");
        Check(!RobloxSession.IdleEligible(true, false, false, true, false, 10, 150) && !RobloxSession.IdleEligible(false, true, false, true, false, 10, 150), "unverified or other-user process rejected");
        Check(!RobloxSession.IdleEligible(true, true, false, true, true, 10, 150) && !RobloxSession.IdleEligible(true, true, false, false, false, 10, 150) && !RobloxSession.IdleEligible(true, true, false, true, false, 1, 150) && !RobloxSession.IdleEligible(true, true, false, true, false, 10, 500), "active, young, non-tray, and heavy processes rejected");
        var kept = new Account
        {
            Id = 101,
            Name = "Reset test",
            Cookie = "test-cookie",
            Interval = 2400,
            X = 34,
            IncludeInOverview = false,
            Clicking = true,
            WantRun = true,
            Launching = true,
            LinkedProcessId = 123,
            LinkedProcessStartedUtcTicks = 456,
            Count = 99,
            Failures = 4
        };
        MainForm.ClearRuntime(kept);
        Check(kept.Id == 101 && kept.Cookie == "test-cookie" && kept.Interval == 2400 && kept.X == 34 && !kept.IncludeInOverview && !kept.Clicking && !kept.WantRun && !kept.Launching && kept.LinkedProcessId == 0 && kept.LinkedProcessStartedUtcTicks == 0 && kept.Count == 0, "reset clears only runtime state and preserves accounts/settings");
        using (var form = new MainForm())
        {
            form.accounts.Clear();
            var targets = new[]
            {
                new Account
                {
                    Id = 1,
                    Name = "Batch one"
                },
                new Account
                {
                    Id = 2,
                    Name = "Batch two"
                },
                new Account
                {
                    Id = 3,
                    Name = "Batch three"
                }
            };
            form.accounts.AddRange(targets);
            foreach (var a in targets) a.LightGame = false;
            targets[0].IncludeInOverview = true;
            targets[1].IncludeInOverview = false;
            targets[2].IncludeInOverview = true;
            form.ApplyLightToChecked();
            Check(targets[0].LightGame && !targets[1].LightGame && targets[2].LightGame, "bulk light preset affects only checked accounts");
            form.PrepareLaunchOverride = () => Task.FromResult(true);
            form.AvailableMemory = form.AvailableCommit = () => long.MaxValue;
            form.BatchDelayMilliseconds = 0;
            var order = new List<long>();
            form.BatchLaunchOverride = account =>
            {
                order.Add(account.Id);
                return Task.FromResult(account.Id != 2);
            };
            Finish(form.RunBatch(targets, 123));
            Check(order.SequenceEqual(new long[] { 1, 2, 3 }) && targets[0].LaunchStatus == "Running" && targets[1].LaunchStatus.StartsWith("Failed") && targets[2].LaunchStatus == "Running", "batch continues after an individual failure and records results");
            var pending = new TaskCompletionSource<bool>();
            order.Clear();
            form.BatchLaunchOverride = account =>
            {
                order.Add(account.Id);
                return pending.Task;
            };
            Task first = form.RunBatch(targets, 123);
            Finish(form.RunBatch(targets, 123));
            Check(order.Count == 1, "concurrent batch is rejected");
            form.StopRelaunching();
            pending.SetResult(true);
            Finish(first);
            Check(order.Count == 1 && targets[1].LaunchStatus == "Cancelled", "stop cancels remaining queued accounts");
            form.AvailableMemory = () => 0;
            order.Clear();
            Finish(form.RunBatch(targets, 123));
            Check(order.Count == 0 && targets.All(a => a.LaunchStatus.Contains("low memory")), "low-memory batch pause is explicit");
        }

        results.Add("PASS: real lock collisions recover without taking over another handle; idle cleanup guards; reset preserves account settings; sequential batches report failures, reject overlap, cancel, and pause for memory");
    }

    static void VerifyIndependentClickers(List<string> results)
    {
        Check(new Account().Double, "new accounts default to double-click");
        string legacy = "[{\"LightGame\":false,\"Id\":7,\"Name\":\"Legacy demo\",\"Cookie\":\"dummy-legacy\",\"Double\":false,\"Interval\":750,\"Button\":1,\"Repeat\":9}]";
        Directory.CreateDirectory(Store.Root);
        File.WriteAllBytes(Path.Combine(Store.Root, "accounts.dat"), Store.Seal(Encoding.UTF8.GetBytes(legacy)));
        var upgraded = Store.Load().Single();
        Check(upgraded.Double && upgraded.ClickOptionsVersion == 1 && upgraded.Id == 7 && upgraded.Cookie == "dummy-legacy" && upgraded.Interval == 750 && upgraded.Button == 1 && upgraded.Repeat == 9, "legacy accounts adopt double-click without changing credentials or other click settings");
        Check(upgraded.LightGame && new Account().LightGame, "existing and new accounts default to light games");
        upgraded.LightGame = false;
        upgraded.Double = false;
        Store.Save(new List<Account> { upgraded });
        Check(!Store.Load().Single().Double && !Store.Load().Single().LightGame, "later explicit Single and normal graphics choices survive reload");
        using (var form = new MainForm())
        {
            form.StopHotkeyReady = true; // Test adapters never move the system mouse.
            Field<System.Windows.Forms.Timer>(form, "tick").Stop();
            Field<System.Windows.Forms.Timer>(form, "overlayTimer").Stop();
            form.accounts.Clear();
            var first = new Account { Id = 1, Name = "Click one", TakeTurns = true, Double = false, Interval = 1000, Repeat = 3, X = 33, Y = 44 };
            var second = new Account { Id = 2, Name = "Click two", TakeTurns = true, Interval = 5000, Button = 1, Double = true, X = 70, Y = 80 };
            form.accounts.AddRange(new[] { first, second });
            IntPtr one = new IntPtr(101), two = new IntPtr(202), front = IntPtr.Zero;
            var events = new List<string>();
            form.ClickWindow = account => account == first ? one : two;
            var delivery = new AccountClickDelivery
            {
                Foreground = () => front,
                Focus = window => { events.Add("focus:" + window); front = window; return true; },
                Valid = (window, x, y) => window == one || window == two,
                Uncovered = (window, x, y) => true,
                PointerAtTarget = (window, x, y) => true,
                MovePointer = (window, x, y) => events.Add("move:" + window + ":" + x + ":" + y),
                MouseButton = flags => { events.Add("button:" + front + ":" + flags); return true; },
                UserHoldingButton = button => false,
                Post = (window, message, w, l) => { events.Add("post:" + window + ":" + message); return true; },
                Wait = (milliseconds, cancellation) => { cancellation.ThrowIfCancellationRequested(); events.Add("wait:" + milliseconds); return Task.FromResult(true); }
            };
            form.ClickDelivery = delivery;
            form.StopHotkeyReady = false;
            form.BeginAccountClicks(first);
            Check(!first.Clicking && first.DeliveryStatus.Contains("F8"), "focus-turn automation requires an available emergency stop");
            form.StopHotkeyReady = true;
            form.StartCheckedClickers();
            var list = Field<ListBox>(form, "list");
            list.Items.Clear(); list.Items.AddRange(new object[] { first, second });
            list.SelectedIndex = 0; list.SelectedIndex = 1;
            Check(first.Clicking && second.Clicking, "selecting another account for editing does not stop other clickers");
            Finish(form.Tick());
            Check(first.Count == 1 && second.Count == 1 && first.Clicking && second.Clicking, "both per-account clickers continue after their first completed click");
            Check(events.IndexOf("focus:101") < events.IndexOf("button:101:2") && events.Contains("wait:300") && events.Contains("wait:130") && events.Contains("wait:120"), "focus and settle occur before a frame-length mouse press");
            Check(events.Contains("move:101:33:44") && events.Contains("move:202:70:80") && events.Count(s => s == "button:202:8") == 2, "different positions, buttons and double-clicks remain account-specific");
            Check(first.NextClick < second.NextClick && second.Repeat == 0, "intervals and unlimited repeat remain independent");
            for (int count = 0; count < 2; count++)
            {
                first.NextClick = DateTime.UtcNow.AddSeconds(-1);
                Finish(form.Tick());
            }
            Check(first.Count == 3 && !first.Clicking && second.Count == 1 && second.Clicking, "one account's repeat limit does not stop another account");
            second.NextClick = DateTime.UtcNow.AddSeconds(-1);
            Finish(form.Tick());
            Check(second.Count == 2 && second.Clicking, "unlimited clicking sends more than one sequence");
            var saved = Store.Json.Deserialize<List<Account>>(Store.Json.Serialize(new[] { first, second }));
            Check(saved[0].TakeTurns && saved[1].Button == 1 && saved[1].Double && saved[0].Interval == 1000 && saved[1].Interval == 5000 && saved.All(a => !a.Clicking && a.Count == 0), "per-account options persist while runtime clicks reset on reload");

            form.accounts.Remove(second);
            first.TakeTurns = false; first.Foreground = true;
            form.BeginAccountClicks(first); front = two; events.Clear();
            Finish(form.Tick());
            Check(first.Count == 0 && first.SkippedClicks == 1 && !events.Any(s => s.StartsWith("focus:") || s.StartsWith("button:")), "active-only mode skips inactive windows without counting focus as a click");
            first.TakeTurns = true;
            delivery.Focus = window => false;
            first.NextClick = DateTime.UtcNow.AddSeconds(-1);
            Finish(form.Tick());
            Check(first.Count == 0 && first.DeliveryStatus.Contains("refused"), "focus refusal is reported and is not counted");
            delivery.Focus = window => { front = window; return true; };
            first.Foreground = false; first.TakeTurns = false;
            form.BeginAccountClicks(first); events.Clear();
            Finish(form.Tick());
            Check(first.Count == 1 && events.Contains("post:101:513") && events.Contains("post:101:514") && !events.Any(s => s.StartsWith("button:")), "background mode posts only to the chosen native window");

            first.TakeTurns = true;
            form.BeginAccountClicks(first); front = one; events.Clear();
            delivery.Wait = (milliseconds, cancellation) => milliseconds == 130 ? Task.Delay(10000, cancellation) : Task.FromResult(true);
            Task pending = form.Tick();
            Check(!pending.IsCompleted && events.Contains("button:101:2"), "a real-length press is pending without blocking the UI thread");
            Native.PostMessage(form.Handle, 0x312, new IntPtr(1), IntPtr.Zero);
            Application.DoEvents(); Finish(pending);
            Check(!first.Clicking && first.Count == 0 && events.Contains("button:101:4"), "F8 cancels and releases an in-flight mouse press without counting it");

            var held = new TaskCompletionSource<bool>();
            delivery.Wait = (milliseconds, cancellation) => milliseconds == 130 ? held.Task : Task.FromResult(true);
            form.BeginAccountClicks(first); events.Clear();
            pending = form.Tick();
            first.Clicking = false;
            form.BeginAccountClicks(first);
            held.SetResult(true); Finish(pending);
            Check(first.Count == 0 && events.Contains("button:101:4"), "a stopped/restarted account cannot inherit a stale in-flight click");
            first.Clicking = false;
            Check(Marshal.SizeOf(typeof(Native.MouseInputEvent)) == 40, "64-bit Windows SendInput structure size");
        }
        using (var left = new ClickProbe())
        using (var right = new ClickProbe())
        using (var form = new MainForm())
        {
            Field<System.Windows.Forms.Timer>(form, "tick").Stop();
            Field<System.Windows.Forms.Timer>(form, "overlayTimer").Stop();
            var a = new Account { Name = "Local left", X = 10, Y = 10, Double = false, Repeat = 2 };
            var b = new Account { Name = "Local right", X = 10, Y = 10, Button = 1, Double = true };
            var leftHandle = left.Handle; var rightHandle = right.Handle;
            form.accounts.Clear(); form.accounts.AddRange(new[] { a, b });
            form.ClickWindow = account => account == a ? leftHandle : rightHandle;
            form.BeginAccountClicks(a); form.BeginAccountClicks(b);
            Finish(form.Tick());
            Application.DoEvents();
            Check(left.Down == 1 && left.Up == 1 && left.RightDown == 0 && right.RightDown == 2 && right.RightUp == 2 && right.Down == 0, "the real scheduler delivers independent native messages to both local test windows");
            a.NextClick = DateTime.UtcNow.AddSeconds(-1);
            Finish(form.Tick()); Application.DoEvents();
            Check(a.Count == 2 && !a.Clicking && b.Count == 1 && b.Clicking && left.Down == 2 && left.Up == 2, "actual local-window input repeats beyond the first sequence without touching the other account");
        }
        results.Add("PASS: independent per-account buttons/positions/intervals/repeats; multiple unlimited clicks; focus-then-held-click sequencing; active-only/background isolation; focus failure; F8 release; stale-click cancellation. Native messages reached two local test windows; physical mouse input used test adapters, not Roblox.");
    }

    static void VerifyFocusAndSmallWindows(List<string> results)
    {
        using (var first = new ClickProbe())
        using (var second = new ClickProbe())
        {
            first.ShowInTaskbar = second.ShowInTaskbar = false;
            first.Opacity = second.Opacity = 0;
            first.StartPosition = second.StartPosition = FormStartPosition.Manual;
            Rectangle desktop = Screen.PrimaryScreen.WorkingArea;
            first.Bounds = new Rectangle(desktop.Left + 40, desktop.Top + 150, Math.Min(900, desktop.Width - 80), Math.Min(650, desktop.Height - 200));
            second.Bounds = new Rectangle(desktop.Left + 60, desktop.Top + 170, Math.Min(880, desktop.Width - 100), Math.Min(620, desktop.Height - 220));
            // Simulate Roblox enforcing a window minimum larger than a grid cell.
            first.MinimumSize = second.MinimumSize = new Size(816, 638);
            first.Show(); second.Show(); Application.DoEvents();
            Rectangle firstOriginal = first.Bounds, secondOriginal = second.Bounds;
            var sources = new[] { new PreviewSource { Name = "Synthetic one", Window = first.Handle }, new PreviewSource { Name = "Synthetic two", Window = second.Handle } };
            int pauses = 0;
            using (var layout = new InteractiveLayoutForm(() => sources, () => pauses++, () => { }))
            {
                layout.DiagnosticMode = true;
                layout.Opacity = 0;
                layout.ShowInTaskbar = false;
                layout.Show(); Application.DoEvents();
                layout.RefreshLayout();
                Until(() => first.Width <= 680 && second.Width <= 680, "small layout uses native compact game windows");
                Check(layout.tiny.Checked && layout.minimizeOthers.Checked, "lightest layout is the default");
                Until(() => first.Width <= 400 && second.Height <= 260, "tiny grid reduces native window size");
                using (var third = new ClickProbe { MinimumSize = new Size(816, 638), ShowInTaskbar = false, Opacity = 0 })
                {
                    third.Show();
                    sources = sources.Concat(new[] { new PreviewSource { Name = "Synthetic three", Window = third.Handle } }).ToArray();
                    layout.RefreshLayout();
                    Func<bool> fits = () => new[] { first, second, third }.All(w => desktop.Contains(w.Bounds) && w.Width <= 400 && w.Height <= 260)
                        && !first.Bounds.IntersectsWith(second.Bounds) && !first.Bounds.IntersectsWith(third.Bounds)
                        && !second.Bounds.IntersectsWith(third.Bounds);
                    Until(fits, "three minimum-size windows fit without overlap");
                    third.Size = third.MinimumSize;
                    Check(!fits(), "simulate a client restoring its own minimum size");
                    Until(fits, "delayed size check repairs a client resize");
                    sources = sources.Take(2).ToArray();
                    layout.RefreshLayout();
                }
                IntPtr activated = IntPtr.Zero;
                layout.ActivateGame = h => { activated = h; return true; };
                int beforePlay = pauses;
                Rectangle one = first.Bounds, two = second.Bounds;
                var toolbar = layout.Controls.OfType<FlowLayoutPanel>().Single();
                Check(toolbar.Controls.Cast<Control>().All(c => toolbar.ClientRectangle.Contains(c.Bounds)),
                    "all game toolbar controls fit");
                toolbar.Controls.OfType<ComboBox>().Single().SelectedIndex = 1;
                toolbar.Controls.OfType<Button>().Single(b => b.Text == "Play small").PerformClick();
                Check(activated == second.Handle && pauses > beforePlay && layout.FocusedWindow == IntPtr.Zero &&
                    layout.ContainsGame(second.Handle) && !layout.ContainsGame(layout.Handle) &&
                    first.Bounds == one && second.Bounds == two && !Native.IsIconic(first.Handle) &&
                    first.Down == 0 && second.Down == 0, "Play small activates in place without a synthetic click or overlay");
                var target = new Point(second.ClientSize.Width - 12, second.ClientSize.Height - 12);
                Native.Click(second.Handle, target.X, target.Y, 0, false);
                Application.DoEvents();
                Check(second.Down == 1 && second.Up == 1 && second.LastDown == target && first.Down == 0,
                    "bottom-right tiny client coordinates reach only the selected native window");
                second.Down = second.Up = 0;
                layout.tiny.Checked = false;
                Until(() => first.Width > 400 || first.Height > 260, "normal grid restores compact dimensions");
                Rectangle small = first.Bounds;
                layout.minimizeOthers.Checked = false;
                Check(layout.FormBorderStyle == FormBorderStyle.FixedToolWindow && layout.Height < 200, "layout uses only a small toolbar, not a full-screen cover");
                layout.FocusWindow(first.Handle);
                Until(() => first.Width > small.Width, "Focus enlarges the native client window");
                Check(layout.FocusedWindow == first.Handle && Native.GetAncestor(first.Handle, 2) == first.Handle && second.Width <= 680, "focused and background games remain real independent windows");
                Native.Click(first.Handle, 10, 10, 0, false);
                Application.DoEvents();
                Check(first.Down == 1 && second.Down == 0, "the focused native window remains directly interactive");
                layout.minimizeOthers.Checked = true;
                Until(() => Native.IsIconic(second.Handle) && !Native.IsIconic(first.Handle), "only background games minimize");
                var idle = WindowLayoutState.Capture(second.Handle);
                Check(idle.IsMinimizedBackground(first.Handle) && !idle.IsMinimizedBackground(second.Handle) &&
                    !idle.IsMinimizedBackground(IntPtr.Zero) && !idle.TrimMinimized(first.Handle),
                    "trim excludes focus, no-focus and non-Roblox processes");
                layout.PlaySmall(second.Handle);
                Until(() => !Native.IsIconic(second.Handle) && !Native.IsIconic(first.Handle) &&
                    first.Bounds == small && layout.FocusedWindow == IntPtr.Zero, "Play small exits enlarged focus and restores both windows");
                layout.FocusWindow(second.Handle);
                Until(() => Native.IsIconic(first.Handle) && !Native.IsIconic(second.Handle), "switching restores the new focus");
                layout.BackToSmall();
                Until(() => !Native.IsIconic(second.Handle) && first.Bounds == small, "Back restores the exact compact layout");
                Check(pauses >= 2 && layout.FocusedWindow == IntPtr.Zero, "Focus and Back pause clickers before moving windows");
                layout.FocusWindow(second.Handle);
                sources = sources.Take(1).ToArray();
                layout.RefreshLayout();
                Until(() => second.Bounds == secondOriginal, "a window removed from layout is restored");
                Check(layout.FocusedWindow == IntPtr.Zero, "removed focus returns safely to compact mode");
                layout.Close();
                Until(() => first.Bounds == firstOriginal, "closing the toolbar restores the original window size and position");
                Check(!first.IsDisposed && !second.IsDisposed, "closing focus/layout never closes game windows");
            }
        }
        results.Add("PASS: Play small in-place activation adapter and edge input, tiny grid and compact windows, minimized trim exclusions, direct interaction; Focus enlarges only the selected window; Back restores compact positions; removed focus and toolbar closure restore windows; clickers pause before moves");
    }

    static void VerifyNonBlockingLayout(List<string> results)
    {
        using (var probe = new ClickProbe())
        {
            probe.StartPosition = FormStartPosition.Manual;
            probe.Bounds = new Rectangle(200, 200, 240, 160);
            IntPtr handle = probe.Handle;
            var before = new Native.WindowPlacement
            {
                Length = (uint)Marshal.SizeOf(typeof(Native.WindowPlacement))
            };
            Check(Native.GetWindowPlacement(handle, ref before), "read original window placement");
            var state = WindowLayoutState.Capture(handle);
            Check(state != null && state.MoveTo(new Rectangle(300, 240, 280, 190)), "queue direct window layout");
            state.Restore();
            Application.DoEvents();
            var after = new Native.WindowPlacement
            {
                Length = (uint)Marshal.SizeOf(typeof(Native.WindowPlacement))
            };
            Check(Native.GetWindowPlacement(handle, ref after) && before.NormalPosition.Left == after.NormalPosition.Left && before.NormalPosition.Top == after.NormalPosition.Top && before.NormalPosition.Right == after.NormalPosition.Right && before.NormalPosition.Bottom == after.NormalPosition.Bottom, "restore original position and size");
            IntPtr focused = Native.GetForegroundWindow();
            if (focused != handle)
                Check(!Native.RealClick(handle, 10, 10, 0, false) && Native.GetForegroundWindow() == focused, "automatic foreground click never steals focus");
        }

        using (var ready = new ManualResetEvent(false))
        using (var entered = new ManualResetEvent(false))
        using (var release = new ManualResetEvent(false))
        {
            IntPtr handle = IntPtr.Zero;
            uint threadId = 0;
            var thread = new Thread(() =>
            {
                using (var probe = new BusyWindowProbe(entered, release))
                {
                    threadId = Native.GetCurrentThreadId();
                    handle = probe.Handle;
                    ready.Set();
                    Application.Run();
                }
            });
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            try
            {
                Check(ready.WaitOne(3000), "busy window initialized");
                Native.PostMessage(handle, 0x8001, IntPtr.Zero, IntPtr.Zero);
                Check(entered.WaitOne(1000), "busy window reached blocked handler");
                var timer = Stopwatch.StartNew();
                Check(Native.PlaceWindowAsync(handle, new Rectangle(250, 220, 240, 170)), "async layout request queued");
                Check(timer.ElapsedMilliseconds < 500, "layout does not wait for a blocked game-like window");
            }
            finally
            {
                release.Set();
                if (threadId != 0)
                    Native.PostThreadMessage(threadId, 0x12, IntPtr.Zero, IntPtr.Zero);
                thread.Join(3000);
            }
        }

        results.Add("PASS: window layout restores size/position; blocked-window resizing stays responsive; inactive-game clicks never switch focus");
    }
}

public class BusyWindowProbe : QuietTestForm
{
    ManualResetEvent entered, release;
    public BusyWindowProbe(ManualResetEvent started, ManualResetEvent finish)
    {
        entered = started;
        release = finish;
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x8001)
        {
            entered.Set();
            release.WaitOne(2000);
            return;
        }

        base.WndProc(ref message);
    }
}

public class ClickProbe : QuietTestForm
{
    public int Down, Up, RightDown, RightUp;
    public Point LastDown;
    public ClickProbe()
    {
        ClientSize = new Size(100, 100);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x201 || m.Msg == 0x203)
        {
            Down++;
            LastDown = new Point(unchecked((int)m.LParam.ToInt64()));
        }
        if (m.Msg == 0x202)
            Up++;
        if (m.Msg == 0x204 || m.Msg == 0x206)
            RightDown++;
        if (m.Msg == 0x205)
            RightUp++;
        base.WndProc(ref m);
    }
}

public sealed class WindowLayoutState
{
    public IntPtr Window;
    Native.WindowPlacement original;
    uint processId;
    long started;
    bool restored;
    public static WindowLayoutState Capture(IntPtr window)
    {
        var placement = new Native.WindowPlacement
        {
            Length = (uint)Marshal.SizeOf(typeof(Native.WindowPlacement))
        };
        if (!Native.GetWindowPlacement(window, ref placement))
            return null;
        uint id;
        Native.GetWindowThreadProcessId(window, out id);
        try
        {
            using (var process = Process.GetProcessById((int)id))
                return new WindowLayoutState
                {
                    Window = window,
                    original = placement,
                    processId = id,
                    started = process.StartTime.ToUniversalTime().Ticks
                };
        }
        catch
        {
            return null;
        }
    }

    public bool IsCurrent()
    {
        if (!Native.IsWindow(Window)) return false;
        uint id;
        Native.GetWindowThreadProcessId(Window, out id);
        if (id != processId) return false;
        try
        {
            using (var process = Process.GetProcessById((int)id))
                return !process.HasExited && process.StartTime.ToUniversalTime().Ticks == started;
        }
        catch { return false; }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern Microsoft.Win32.SafeHandles.SafeProcessHandle OpenProcess(uint access, bool inherit, uint id);

    [DllImport("psapi.dll", SetLastError = true)]
    static extern bool EmptyWorkingSet(Microsoft.Win32.SafeHandles.SafeProcessHandle process);

    internal bool IsMinimizedBackground(IntPtr focus)
    {
        return focus != IntPtr.Zero && Window != focus && !restored && IsCurrent() &&
            Native.IsIconic(Window) && Native.GetForegroundWindow() != Window && !Native.IsHungAppWindow(Window);
    }

    internal bool TrimMinimized(IntPtr focus)
    {
        if (!IsMinimizedBackground(focus)) return false;
        try
        {
            // Hold a handle across identity checks so an exiting PID cannot be reused.
            using (var handle = OpenProcess(0x1000 | 0x100, false, processId)) // QUERY_LIMITED_INFORMATION | SET_QUOTA
            {
                if (handle.IsInvalid) return false;
                using (var game = Process.GetProcessById((int)processId))
                using (var self = Process.GetCurrentProcess())
                {
                    if (game.SessionId != self.SessionId ||
                        !game.ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) ||
                        game.StartTime.ToUniversalTime().Ticks != started || !Trust.Roblox(game.MainModule.FileName))
                        return false;
                    return IsMinimizedBackground(focus) && EmptyWorkingSet(handle);
                }
            }
        }
        catch { return false; } // Protected or closed clients are left alone.
    }

    public bool MoveTo(Rectangle bounds, bool allowLarger = false)
    {
        if (!IsCurrent()) return false;
        int originalWidth = original.NormalPosition.Right - original.NormalPosition.Left;
        int originalHeight = original.NormalPosition.Bottom - original.NormalPosition.Top;
        if (!allowLarger && originalWidth > 0 && originalHeight > 0)
        {
            int width = Math.Min(bounds.Width, originalWidth), height = Math.Min(bounds.Height, originalHeight);
            bounds = new Rectangle(bounds.Left + (bounds.Width - width) / 2, bounds.Top + (bounds.Height - height) / 2, width, height);
        }

        if (Native.IsIconic(Window) || Native.IsZoomed(Window))
            Native.ShowWindowAsync(Window, 4); // Restore without stealing focus.
        return Native.PlaceWindowAsync(Window, bounds);
    }

    public void Restore()
    {
        if (restored)
            return;
        restored = true;
        uint id;
        Native.GetWindowThreadProcessId(Window, out id);
        if (id != processId)
            return;
        try
        {
            using (var process = Process.GetProcessById((int)id))
                if (process.HasExited || process.StartTime.ToUniversalTime().Ticks != started)
                    return;
        }
        catch
        {
            return;
        }

        var placement = original;
        placement.Length = (uint)Marshal.SizeOf(typeof(Native.WindowPlacement));
        placement.Flags |= 4;
        Native.SetWindowPlacement(Window, ref placement);
    }
}

public class InteractiveLayoutForm : Form
{
    internal bool DiagnosticMode;
    protected override bool ShowWithoutActivation { get { return DiagnosticMode; } }
    Func<PreviewSource[]> provider;
    Action pauseClicks;
    Dictionary<IntPtr, WindowLayoutState> saved = new Dictionary<IntPtr, WindowLayoutState>();
    IntPtr[] current = new IntPtr[0];
    Rectangle previousArea;
    bool keep;
    int restoreRetries;
    int sizeChecks;
    bool sizeMismatch;
    internal CheckBox tiny = new CheckBox { Checked = true, Text = "Tiny grid", Width = 92, Height = 31 };
    DateTime showLayoutMessageUntil;
    bool trimming;
    internal CheckBox minimizeOthers = new CheckBox { Checked = true, Text = "Minimize others on Focus", Width = 196, Height = 31 };
    IntPtr focused;
    ComboBox choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    PreviewSource[] choices = new PreviewSource[0];
    Label information = new Label
    {
        Dock = DockStyle.Top,
        Height = 30,
        Padding = new Padding(8, 5, 0, 0)
    };
    System.Windows.Forms.Timer refresh = new System.Windows.Forms.Timer
    {
        Interval = 1000
    };
    public InteractiveLayoutForm(Func<PreviewSource[]> sources, Action stopClicks, Action openLauncher)
    {
        provider = sources;
        pauseClicks = stopClicks;
        Text = "Game layout — close this toolbar to restore windows";
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        MaximizeBox = false;
        MinimizeBox = false;
        TopMost = true;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.Manual;
        Font = new Font("Segoe UI", 9);
        ClientSize = new Size(Math.Min(740, Screen.FromPoint(Cursor.Position).WorkingArea.Width - 12), 128);
        Rectangle screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(screen.Left + Math.Max(0, (screen.Width - Width) / 2), screen.Top + 4);
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(5, 1, 0, 0),
            WrapContents = true
        };
        Action<string, int, Action> add = (text, width, action) =>
        {
            var button = new TwilightButton
            {
                Text = text,
                Width = width,
                Height = 31
            };
            button.Click += delegate
            {
                action();
            };
            buttons.Controls.Add(button);
        };
        buttons.Controls.Add(choice);
        add("Play small", 98, () =>
        {
            if (choice.SelectedIndex >= 0 && choice.SelectedIndex < choices.Length)
                PlaySmall(choices[choice.SelectedIndex].Window);
        });
        add("Focus", 68, () =>
        {
            if (choice.SelectedIndex >= 0 && choice.SelectedIndex < choices.Length)
                FocusWindow(choices[choice.SelectedIndex].Window);
        });
        add("Back to small", 108, BackToSmall);
        add("Restore && close", 124, () => Close());
        add("Keep layout", 101, () =>
        {
            keep = true;
            Close();
        });
        add("Stop clicks (F8)", 125, stopClicks);
        add("Open launcher", 125, openLauncher);
        buttons.Controls.Add(minimizeOthers);
        buttons.Controls.Add(tiny);
        tiny.CheckedChanged += delegate
        {
            pauseClicks();
            previousArea = Rectangle.Empty;
            RefreshLayout();
        };
        add("Trim idle RAM", 133, TrimIdleGames);
        minimizeOthers.CheckedChanged += delegate
        {
            if (focused != IntPtr.Zero) FocusWindow(focused);
        };
        Controls.Add(buttons);
        Controls.Add(information);
        Twilight.Apply(this);
        KeyPreview = true;
        KeyDown += delegate (object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                if (focused != IntPtr.Zero) BackToSmall();
                else Close();
            }
        };
        Shown += delegate
        {
            Twilight.DarkTitleBar(this);
            RefreshLayout();
            refresh.Start();
        };
        refresh.Tick += delegate
        {
            RefreshLayout();
        };
        FormClosed += delegate
        {
            refresh.Stop();
            RestoreWindows();
        };
    }

    async void TrimIdleGames()
    {
        if (trimming) return;
        var targets = saved.Values.Where(s => s.IsMinimizedBackground(focused)).ToArray();
        if (targets.Length == 0)
        {
            information.Text = "Enable Minimize others on Focus, then focus one game and wait for the others to minimize.";
            showLayoutMessageUntil = DateTime.UtcNow.AddSeconds(6);
            return;
        }
        if (MessageBox.Show(this, "Ask Windows to trim resident RAM once for minimized Roblox games in this layout?\n\nRAM can refill and games may stutter when restored. This does not reduce committed memory.",
            "Trim minimized Roblox games", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        trimming = true;
        try
        {
            int count = 0;
            foreach (var target in targets)
            {
                if (IsDisposed || Disposing || focused == IntPtr.Zero) return;
                var active = focused;
                if (await Task.Run(() => target.TrimMinimized(active))) count++;
            }
            if (IsDisposed || Disposing) return;
            information.Text = "Windows accepted " + count + " of " + targets.Length + " trim requests. RAM can refill. Commit is unchanged.";
            showLayoutMessageUntil = DateTime.UtcNow.AddSeconds(8);
        }
        finally { trimming = false; }
    }

    internal void RefreshLayout()
    {
        if (IsDisposed)
            return;
        var sources = provider().Where(s => s.Window != IntPtr.Zero && Native.IsWindow(s.Window)).GroupBy(s => s.Window).Select(g => g.First()).ToArray();
        var windows = sources.Select(s => s.Window).ToArray();
        Rectangle screen = Screen.FromControl(this).WorkingArea;
        Rectangle area = new Rectangle(screen.Left + 4, screen.Top + Height + 12, Math.Max(1, screen.Width - 8), Math.Max(1, screen.Height - Height - 16));
        if (DateTime.UtcNow >= showLayoutMessageUntil)
            information.Text = sizeMismatch ? "A game did not fit. Use Back to small to retry, or Show checked for fewer windows." :
                focused == IntPtr.Zero ? windows.Length + " games · Play small activates the selected game in place · Focus enlarges it" : "Focused game · Play directly · Back to small returns to the compact layout";
        if (!choices.Select(s => s.Window).SequenceEqual(windows))
        {
            IntPtr selected = choice.SelectedIndex >= 0 && choice.SelectedIndex < choices.Length ? choices[choice.SelectedIndex].Window : IntPtr.Zero;
            choices = sources;
            choice.Items.Clear();
            choice.Items.AddRange(sources.Select(s => (object)s.Name).ToArray());
            choice.SelectedIndex = Array.FindIndex(choices, s => s.Window == selected);
            if (choice.SelectedIndex < 0 && choice.Items.Count > 0) choice.SelectedIndex = 0;
        }
        foreach (var closed in saved.Keys.Where(h => !windows.Contains(h)).ToArray())
        {
            saved[closed].Restore();
            saved.Remove(closed);
        }
        if (focused != IntPtr.Zero && !windows.Contains(focused)) focused = IntPtr.Zero;
        bool changed = !current.SequenceEqual(windows) || previousArea != area;
        if (!changed && restoreRetries == 0 && sizeChecks == 0) return;
        bool verifying = !changed && restoreRetries == 0;
        if (changed)
        {
            restoreRetries = 10;
            sizeChecks = 2;
            sizeMismatch = false;
        }
        else if (verifying) sizeChecks--;
        else restoreRetries--;
        bool restoring = false;
        current = windows;
        previousArea = area;
        Rectangle[] grid = OverviewForm.Grid(windows.Length, area);
        for (int index = 0; index < windows.Length; index++)
        {
            WindowLayoutState state;
            if (!saved.TryGetValue(windows[index], out state))
            {
                state = WindowLayoutState.Capture(windows[index]);
                if (state == null)
                    continue;
                saved.Add(windows[index], state);
            }

            // A client can reset its own size after WM_SIZE. Check twice, then
            // leave manual changes alone until the next layout command.
            if (verifying)
            {
                if (windows[index] == focused || Native.IsIconic(state.Window)) continue;
                Native.Rect actual;
                if (!Native.GetWindowRect(state.Window, out actual)) continue;
                var slot = grid[index];
                if (actual.Right - actual.Left <= Math.Min(tiny.Checked ? 400 : 680, slot.Width) + 2 &&
                    actual.Bottom - actual.Top <= Math.Min(tiny.Checked ? 260 : 420, slot.Height) + 2) continue;
                if (sizeChecks == 0) { sizeMismatch = true; continue; }
            }

            // Windows may apply an asynchronous restore after the first resize.
            bool minimize = focused != IntPtr.Zero && windows[index] != focused && minimizeOthers.Checked;
            if (!minimize && (Native.IsIconic(state.Window) || Native.IsZoomed(state.Window)))
                restoring = true;
            if (windows[index] == focused)
                state.MoveTo(area, true);
            else if (minimize)
            {
                if (state.IsCurrent() && !Native.IsIconic(state.Window))
                    Native.ShowWindowAsync(state.Window, 7); // SW_SHOWMINNOACTIVE
            }
            else
            {
                var cell = grid[index];
                int width = Math.Min(tiny.Checked ? 400 : 680, cell.Width), height = Math.Min(tiny.Checked ? 260 : 420, cell.Height);
                state.MoveTo(new Rectangle(cell.Left + (cell.Width - width) / 2, cell.Top + (cell.Height - height) / 2, width, height));
            }
        }
        if (!restoring) restoreRetries = 0;
        refresh.Interval = restoreRetries > 0 ? 100 : sizeChecks > 0 ? 350 : 1000;
    }

    internal IntPtr FocusedWindow { get { return focused; } }

    internal bool ContainsGame(IntPtr window)
    {
        return window != IntPtr.Zero && current.Contains(window);
    }

    internal Func<IntPtr, bool> ActivateGame = Native.SetForegroundWindow;

    internal void PlaySmall(IntPtr window)
    {
        // Let Roblox receive physical input directly. Never synthesize a focus click.
        pauseClicks();
        RefreshLayout();
        WindowLayoutState state;
        if (!saved.TryGetValue(window, out state) || !state.IsCurrent()) return;
        if (focused != IntPtr.Zero || current.Any(h => Native.IsIconic(h) || Native.IsZoomed(h)))
        {
            focused = IntPtr.Zero;
            previousArea = Rectangle.Empty;
            RefreshLayout();
        }
        int index = Array.FindIndex(choices, s => s.Window == window);
        if (index < 0) return;
        choice.SelectedIndex = index;
        bool activated = state.IsCurrent() && ActivateGame(window) &&
            (DiagnosticMode || Native.GetForegroundWindow() == window);
        information.Text = activated
            ? "Playing small · Clickers stopped · Use the mouse and keyboard directly in " + choices[index].Name
            : "Windows did not switch focus. Click the game's title bar once, then play inside it.";
        showLayoutMessageUntil = DateTime.UtcNow.AddSeconds(5);
    }

    internal void FocusWindow(IntPtr window)
    {
        pauseClicks();
        RefreshLayout();
        WindowLayoutState state;
        if (!saved.TryGetValue(window, out state) || !state.IsCurrent()) return;
        focused = window;
        showLayoutMessageUntil = DateTime.MinValue;
        int index = Array.FindIndex(choices, s => s.Window == window);
        if (index >= 0) choice.SelectedIndex = index;
        previousArea = Rectangle.Empty;
        RefreshLayout();
        if (!DiagnosticMode) Native.SetForegroundWindow(window);
    }

    internal void BackToSmall()
    {
        pauseClicks();
        showLayoutMessageUntil = DateTime.MinValue;
        focused = IntPtr.Zero;
        previousArea = Rectangle.Empty;
        RefreshLayout();
    }

    void RestoreWindows()
    {
        if (!keep)
            foreach (var state in saved.Values)
                state.Restore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            refresh.Dispose();
            RestoreWindows();
        }

        base.Dispose(disposing);
    }
}

public class PreviewSource
{
    public string Name;
    public IntPtr Window;
    public Account Account;
    public Action ToggleClick, OpenSettings;
}

public class OverviewForm : Form
{
    internal bool DiagnosticMode;
    protected override bool ShowWithoutActivation
    {
        get
        {
            return DiagnosticMode;
        }
    }

    public string ScopeLabel = "All windows";
    [StructLayout(LayoutKind.Sequential)]
    struct ThumbnailProperties
    {
        public uint Flags;
        public Native.Rect Destination, Source;
        public byte Opacity;
        [MarshalAs(UnmanagedType.Bool)]
        public bool Visible;
        [MarshalAs(UnmanagedType.Bool)]
        public bool ClientOnly;
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmRegisterThumbnail(IntPtr destination, IntPtr source, out IntPtr thumbnail);
    [DllImport("dwmapi.dll")]
    static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail, ref ThumbnailProperties properties);
    [DllImport("dwmapi.dll")]
    static extern int DwmUnregisterThumbnail(IntPtr thumbnail);
    Func<PreviewSource[]> provider;
    PreviewSource[] sources = new PreviewSource[0];
    List<IntPtr> thumbnails = new List<IntPtr>();
    List<Rectangle> tiles = new List<Rectangle>();
    System.Windows.Forms.Timer refresh = new System.Windows.Forms.Timer
    {
        Interval = 700
    };
    Button exit = new TwilightButton
    {
        Text = "Close overview (Esc)",
        Width = 185,
        Height = 36,
        Anchor = AnchorStyles.Top | AnchorStyles.Right
    };
    internal int RegisteredPreviewCount
    {
        get
        {
            return thumbnails.Count(t => t != IntPtr.Zero);
        }
    }

    internal int TileCount
    {
        get
        {
            return tiles.Count;
        }
    }

    public OverviewForm(Func<PreviewSource[]> getSources)
    {
        provider = getSources;
        Icon = Twilight.AppIcon;
        Text = "Preview only — click a tile to switch to its game";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.FromPoint(Cursor.Position).Bounds;
        WindowState = FormWindowState.Maximized;
        BackColor = Twilight.Background;
        ForeColor = Twilight.Text;
        Font = new Font("Segoe UI", 10);
        DoubleBuffered = true;
        KeyPreview = true;
        Controls.Add(exit);
        Twilight.Apply(exit);
        exit.Click += delegate
        {
            Close();
        };
        KeyDown += delegate (object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                Close();
            }
        };
        Resize += delegate
        {
            PositionTiles();
        };
        Shown += delegate
        {
            RefreshSources();
            refresh.Start();
        };
        refresh.Tick += delegate
        {
            RefreshSources();
        };
        FormClosed += delegate
        {
            refresh.Stop();
            ReleaseThumbnails();
        };
    }

    internal static Rectangle[] Grid(int count, Rectangle area)
    {
        if (count <= 0 || area.Width <= 0 || area.Height <= 0)
            return new Rectangle[0];
        int columns = Math.Min(count, Math.Max(1, (int)Math.Ceiling(Math.Sqrt(count * (double)area.Width / area.Height / 1.6))));
        int rows = (int)Math.Ceiling((double)count / columns);
        const int gap = 12;
        var result = new Rectangle[count];
        for (int i = 0; i < count; i++)
        {
            int left = area.Left + i % columns * area.Width / columns;
            int top = area.Top + i / columns * area.Height / rows;
            result[i] = new Rectangle(left, top, Math.Max(1, area.Width / columns - gap), Math.Max(1, area.Height / rows - gap));
        }

        return result;
    }

    internal void RefreshSources()
    {
        if (IsDisposed)
            return;
        var next = provider().Where(s => s.Window != IntPtr.Zero).ToArray();
        if (!next.Select(s => s.Window).SequenceEqual(sources.Select(s => s.Window)))
        {
            ReleaseThumbnails();
            sources = next;
            foreach (var source in sources)
            {
                IntPtr thumbnail = IntPtr.Zero;
                try
                {
                    if (DwmRegisterThumbnail(Handle, source.Window, out thumbnail) != 0)
                        thumbnail = IntPtr.Zero;
                }
                catch
                {
                    thumbnail = IntPtr.Zero;
                }

                thumbnails.Add(thumbnail);
            }
        }
        else
            sources = next;
        PositionTiles();
    }

    void PositionTiles()
    {
        exit.Location = new Point(Math.Max(10, ClientSize.Width - exit.Width - 20), 20);
        tiles = Grid(sources.Length, new Rectangle(20, 94, Math.Max(1, ClientSize.Width - 28), Math.Max(1, ClientSize.Height - 126))).ToList();
        for (int i = 0; i < tiles.Count && i < thumbnails.Count; i++)
        {
            if (thumbnails[i] == IntPtr.Zero)
                continue;
            Rectangle target = Rectangle.Inflate(tiles[i], -6, -6);
            target.Y += 29;
            target.Height = Math.Max(1, target.Height - 29);
            Native.Rect source;
            if (Native.GetClientRect(sources[i].Window, out source) && source.Right > 0 && source.Bottom > 0)
            {
                double ratio = Math.Min((double)target.Width / source.Right, (double)target.Height / source.Bottom);
                int width = Math.Max(1, (int)(source.Right * ratio)), height = Math.Max(1, (int)(source.Bottom * ratio));
                target = new Rectangle(target.Left + (target.Width - width) / 2, target.Top + (target.Height - height) / 2, width, height);
            }

            var properties = new ThumbnailProperties
            {
                Flags = 1 | 4 | 8 | 16,
                Opacity = 255,
                Visible = true,
                ClientOnly = true,
                Destination = new Native.Rect
                {
                    Left = target.Left,
                    Top = target.Top,
                    Right = target.Right,
                    Bottom = target.Bottom
                }
            };
            try
            {
                DwmUpdateThumbnailProperties(thumbnails[i], ref properties);
            }
            catch
            {
            }
        }

        Invalidate();
    }

    void ReleaseThumbnails()
    {
        foreach (IntPtr thumbnail in thumbnails)
            if (thumbnail != IntPtr.Zero)
                try
                {
                    DwmUnregisterThumbnail(thumbnail);
                }
                catch
                {
                }

        thumbnails.Clear();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        for (int i = 0; i < tiles.Count; i++)
            if (tiles[i].Contains(e.Location))
            {
                if (e.Y < tiles[i].Top + 34 && e.X >= tiles[i].Right - 83 && sources[i].ToggleClick != null)
                {
                    var source = sources[i];
                    if (e.X >= tiles[i].Right - 43 && source.OpenSettings != null)
                    {
                        Close();
                        source.OpenSettings();
                    }
                    else
                    {
                        if (source.Account != null && source.Account.Foreground)
                            Close();
                        source.ToggleClick();
                        Invalidate();
                    }

                    return;
                }

                IntPtr window = sources[i].Window;
                Close();
                if (Native.IsIconic(window))
                    Native.ShowWindowAsync(window, 9);
                Native.SetForegroundWindow(window);
                break;
            }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var titleFont = new Font("Segoe UI Semibold", 20))
        using (var brush = new SolidBrush(Twilight.Text))
            e.Graphics.DrawString(ScopeLabel + "  /  " + sources.Length, titleFont, brush, 20, 18);
        TextRenderer.DrawText(e.Graphics, "VIEW ONLY: click a tile to switch to its real game window. Use the title-bar X to close.", Font, new Point(23, 60), Twilight.Lavender);
        if (sources.Length == 0)
            TextRenderer.DrawText(e.Graphics, "No game windows launched through this app yet.\nChoose a saved account, enter a game, and click Launch selected.", Font, ClientRectangle, Twilight.Lavender, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        for (int i = 0; i < tiles.Count; i++)
        {
            Rectangle tile = tiles[i];
            using (var path = Twilight.Round(tile, 8))
            using (var brush = new SolidBrush(Twilight.Surface))
            using (var pen = new Pen(Twilight.Border))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }

            TextRenderer.DrawText(e.Graphics, sources[i].Name, Font, new Rectangle(tile.Left + 10, tile.Top + 5, Math.Max(1, tile.Width - (sources[i].ToggleClick == null ? 20 : 100)), 24), Twilight.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
            if (sources[i].ToggleClick != null)
            {
                using (var small = new Font("Segoe UI", 8))
                {
                    TextRenderer.DrawText(e.Graphics, sources[i].Account != null && sources[i].Account.Clicking ? "Stop" : "Start", small, new Rectangle(tile.Right - 82, tile.Top + 5, 39, 24), Twilight.Lavender, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(e.Graphics, "Edit", small, new Rectangle(tile.Right - 42, tile.Top + 5, 37, 24), Twilight.Lavender, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }

            if (i >= thumbnails.Count || thumbnails[i] == IntPtr.Zero)
                TextRenderer.DrawText(e.Graphics, "Preview unavailable — click to show window", Font, tile, Twilight.Lavender, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        TextRenderer.DrawText(e.Graphics, "Esc closes overview  ·  F8 stops clickers  ·  Restore minimized games if previews pause", Font, new Point(23, Math.Max(0, ClientSize.Height - 27)), Twilight.Lavender);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            refresh.Dispose();
            ReleaseThumbnails();
        }

        base.Dispose(disposing);
    }
}

public static class AccountDiagnostics
{
    public static int Run(bool requestTicket = false)
    {
        int total = 0, accepted = 0;
        string result;
        try
        {
            var saved = Store.Load();
            total = saved.Count;
            foreach (var account in saved)
            {
                try
                {
                    var identified = Api.Identify(account.Cookie).GetAwaiter().GetResult();
                    if (identified.Id == account.Id)
                    {
                        if (requestTicket)
                        {
                            string ticket = Api.Ticket(account).GetAwaiter().GetResult();
                            if (string.IsNullOrEmpty(ticket))
                                continue;
                            ticket = null;
                        }

                        accepted++;
                    }
                }
                catch
                {
                }
            }

            result = total == 0 ? "NOT RUN: no saved account sessions." : "Saved sessions checked: " + total + ". Accepted by Roblox with matching account identity" + (requestTicket ? " and launch-ticket issuance" : "") + ": " + accepted + ". No usernames, passwords, session cookies, or launch tickets were written to this report. No games were launched.";
        }
        catch
        {
            result = "FAIL: saved sessions could not be read. Existing account data was preserved.";
        }

        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, requestTicket ? "ticket-test-results.txt" : "account-test-results.txt"), result);
        return total > 0 && accepted == total ? 0 : 1;
    }
}

public static class BrowserPlayTest
{
    public static int Run()
    {
        string folder = Path.Combine(Path.GetTempPath(), "RobloxAltsWindows-play-test-" + Guid.NewGuid().ToString("N"));
        string result = "FAIL: play-button test did not finish";
        int code = 1;
        var streams = new List<MemoryStream>();
        using (var form = new QuietTestForm
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-4000, -4000),
            Size = new Size(900, 700)
        }

        )
        using (var browser = new WebView2
        {
            Dock = DockStyle.Fill
        }

        )
        using (var timer = new System.Windows.Forms.Timer
        {
            Interval = 20000
        }

        )
        {
            form.Controls.Add(browser);
            timer.Tick += delegate
            {
                result = "FAIL: isolated browser play-button test timed out";
                form.Close();
            };
            form.Shown += async delegate
            {
                timer.Start();
                try
                {
                    const string url = "https://www.roblox.com/games/123/LocalTest";
                    var environment = await CoreWebView2Environment.CreateAsync(null, folder);
                    await browser.EnsureCoreWebView2Async(environment);
                    Login.Configure(browser.CoreWebView2);
                    browser.CoreWebView2.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
                    browser.CoreWebView2.WebResourceRequested += delegate (object sender, CoreWebView2WebResourceRequestedEventArgs e)
                    {
                        bool document = e.Request.Uri == url;
                        string html = document ? "<!doctype html><html><body style='margin:0'><button class='game-play-button' style='margin:20px;width:200px;height:70px'>Play</button><script>window.siteFallbackCalls=0;document.querySelector('button').addEventListener('click',function(){window.siteFallbackCalls++;});</script></body></html>" : "";
                        var stream = new MemoryStream(Encoding.UTF8.GetBytes(html));
                        streams.Add(stream);
                        e.Response = environment.CreateWebResourceResponse(stream, document ? 200 : 404, document ? "OK" : "Not Found", "Content-Type: text/html; charset=utf-8");
                    };
                    var requested = new TaskCompletionSource<long>();
                    await BrowserPlayBridge.Install(browser.CoreWebView2, place => requested.TrySetResult(place));
                    bool handled = false;
                    browser.NavigationCompleted += async delegate (object sender, CoreWebView2NavigationCompletedEventArgs e)
                    {
                        if (handled)
                            return;
                        handled = true;
                        try
                        {
                            if (!e.IsSuccess)
                                throw new InvalidOperationException();
                            await browser.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mousePressed\",\"x\":50,\"y\":50,\"button\":\"left\",\"buttons\":1,\"clickCount\":1}");
                            await browser.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent", "{\"type\":\"mouseReleased\",\"x\":50,\"y\":50,\"button\":\"left\",\"buttons\":0,\"clickCount\":1}");
                            if (await Task.WhenAny(requested.Task, Task.Delay(3000)) != requested.Task || requested.Task.Result != 123)
                                throw new InvalidOperationException();
                            string fallback = await browser.CoreWebView2.ExecuteScriptAsync("window.siteFallbackCalls");
                            if (fallback != "0")
                                throw new InvalidOperationException();
                            result = "PASS: a trusted Play click was routed to the host for the matching game and the page's fallback handler did not run. Used a synthetic local response, no saved account, no game process, and no real network response.";
                            code = 0;
                        }
                        catch
                        {
                            result = "FAIL: play interception or fallback suppression did not pass";
                        }

                        if (!form.IsDisposed)
                            form.Close();
                    };
                    browser.Source = new Uri(url);
                }
                catch (Exception ex)
                {
                    result = "FAIL: isolated play-button test initialization: " + ex.GetType().Name;
                    if (!form.IsDisposed)
                        form.Close();
                }
            };
            Application.Run(form);
            timer.Stop();
        }

        foreach (var stream in streams)
            stream.Dispose();
        for (int attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
                break;
            }
            catch
            {
                Thread.Sleep(200);
            }
        }

        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "browser-play-test-results.txt"), result);
        return code;
    }
}

public static class BrowserTest
{
    public static int Run(bool useSavedAccount = false)
    {
        string folder = Path.Combine(Path.GetTempPath(), "RobloxAltsWindows-browser-" + Guid.NewGuid().ToString("N"));
        string result = "FAIL: browser test did not complete";
        int code = 1;
        using (var form = new QuietTestForm
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-4000, -4000),
            Size = new Size(900, 700)
        }

        )
        using (var browser = new WebView2
        {
            Dock = DockStyle.Fill
        }

        )
        using (var timer = new System.Windows.Forms.Timer
        {
            Interval = 45000
        }

        )
        {
            form.Controls.Add(browser);
            timer.Tick += delegate
            {
                result = "FAIL: WebView2 sign-in page timed out after 45 seconds";
                form.Close();
            };
            form.Shown += async delegate
            {
                timer.Start();
                try
                {
                    Account saved = useSavedAccount ? Store.Load().FirstOrDefault() : null;
                    if (useSavedAccount && saved == null)
                        throw new InvalidOperationException("No saved account");
                    var environment = await CoreWebView2Environment.CreateAsync(null, folder);
                    await browser.EnsureCoreWebView2Async(environment);
                    Login.Configure(browser.CoreWebView2);
                    if (saved != null)
                        AccountBrowser.SetSession(browser.CoreWebView2, saved);
                    bool handled = false;
                    browser.NavigationCompleted += async (sender, args) =>
                    {
                        if (handled)
                            return;
                        handled = true;
                        try
                        {
                            if (args.IsSuccess && args.HttpStatusCode >= 200 && args.HttpStatusCode < 400 && Login.Allowed(browser.Source.AbsoluteUri) && browser.Source.Host.EndsWith("roblox.com"))
                            {
                                if (saved != null)
                                {
                                    var cookies = await browser.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com/");
                                    var cookie = cookies.FirstOrDefault(c => c.Name == ".ROBLOSECURITY");
                                    if (cookie == null || !browser.Source.AbsolutePath.Equals("/home", StringComparison.OrdinalIgnoreCase))
                                        throw new InvalidOperationException("Home session unavailable");
                                    var identified = await Api.Identify(cookie.Value);
                                    if (identified.Id != saved.Id)
                                        throw new InvalidOperationException("Unexpected account identity");
                                    result = "PASS: saved account opened Roblox home in a separate WebView2 profile and its session identity matched. No usernames or session cookies were written to this report. No game was launched.";
                                }
                                else
                                    result = "PASS: WebView2 runtime initialized and Roblox HTTPS sign-in page completed navigation. No account credentials were supplied.";
                                code = 0;
                            }
                            else
                                result = "FAIL: Roblox page navigation error: " + args.WebErrorStatus + ", HTTP " + args.HttpStatusCode;
                        }
                        catch (Exception ex)
                        {
                            result = "FAIL: browser session check: " + ex.GetType().Name;
                        }

                        if (!form.IsDisposed)
                            form.Close();
                    };
                    browser.Source = new Uri(saved == null ? "https://www.roblox.com/login" : "https://www.roblox.com/home");
                }
                catch (Exception ex)
                {
                    result = "FAIL: WebView2 initialization: " + ex.GetType().Name;
                    form.Close();
                }
            };
            Application.Run(form);
            timer.Stop();
        }

        for (int attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
                break;
            }
            catch
            {
                Thread.Sleep(200);
            }
        }

        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, useSavedAccount ? "account-browser-test-results.txt" : "browser-test-results.txt"), result);
        return code;
    }
}
