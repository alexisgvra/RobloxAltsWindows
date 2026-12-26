// RobloxAltsWindows - local Roblox account launcher. See README.md and license notices.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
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
            control.BackColor = Background;
        var label = control as Label;
        if (label != null)
        {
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
            if (button.Text.StartsWith("STOP ALL"))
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
                    Dock = DockStyle.Fill,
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
            foreach (Control c in content.Controls)
                c.Width = Math.Max(760, content.ClientSize.Width - content.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4);
        };
    }
}

public class TwilightButton : Button
{
    bool hover;
    public TwilightButton()
    {
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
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
        using (var title = new Font("Segoe UI Semibold", 21))
        using (var subtitle = new Font("Segoe UI", 9))
        using (var foreground = new SolidBrush(Twilight.Text))
        using (var muted = new SolidBrush(Color.FromArgb(199, 170, 229)))
        {
            e.Graphics.DrawString("RobloxAltsWindows", title, foreground, 25, 14);
            e.Graphics.DrawString("TWILIGHT  /  ACCOUNTS & AUTOMATION", subtitle, muted, 28, 56);
            string hint = "F8   STOP ALL CLICKS";
            SizeF size = e.Graphics.MeasureString(hint, subtitle);
            e.Graphics.DrawString(hint, subtitle, foreground, Width - size.Width - 28, 37);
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
    public bool Double = false, Current = false, Foreground = false, Rejoin = false;
    [ScriptIgnore]
    public Process Process;
    [ScriptIgnore]
    public bool Clicking, WantRun, Launching;
    [ScriptIgnore]
    public int Count, Failures;
    [ScriptIgnore]
    public DateTime NextClick, NextLaunch, Started;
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
        return File.Exists(p) ? Json.Deserialize<List<Account>>(Encoding.UTF8.GetString(Open(File.ReadAllBytes(p)))) : new List<Account>();
    }

    public static void Save(List<Account> accounts)
    {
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
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr h);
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
    [DllImport("user32.dll")]
    public static extern bool MoveWindow(IntPtr h, int x, int y, int w, int z, bool redraw);
    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr h);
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
        if (GetForegroundWindow() != h && !SetForegroundWindow(h))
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
        using (var c = Client(a.Cookie))
        {
            c.DefaultRequestHeaders.Referrer = new Uri("https://www.roblox.com/");
            c.DefaultRequestHeaders.Add("Origin", "https://www.roblox.com");
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using (var body = new StringContent("{}", Encoding.UTF8, "application/json"))
                using (var r = await c.PostAsync("https://auth.roblox.com/v1/authentication-ticket/", body))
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

public class MainForm : Form
{
    internal List<Account> accounts;
    internal Func<Account, Task<string>> RequestTicket = Api.Ticket;
    internal Func<string> FindPlayer = Api.Player;
    internal Func<string, bool> VerifyPlayer = Trust.Roblox;
    internal Func<string, string, Process> StartPlayer = (path, uri) => Process.Start(new ProcessStartInfo(path, uri) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path) });
    ListBox list = new ListBox();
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
    CheckBox current = new CheckBox(), foreground = new CheckBox();
    Label clickStatus = new Label();
    System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    Mutex multi;
    bool busy, loading;
    bool closing;
    int launchGeneration;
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
        Text = "RobloxAltsWindows — Roblox accounts & per-window clicker";
        Size = new Size(1135, 970);
        MinimumSize = new Size(1060, 800);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(245, 247, 250);
        accounts = Store.Load();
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
        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 90
        };
        top.Controls.Add(new Label { Text = "YOUR ACCOUNTS", Font = new Font(Font, FontStyle.Bold), Width = 210, Height = 27 });
        top.Controls.Add(AsyncBtn("Add account", async delegate
        {
            await Add();
        }, 105));
        top.Controls.Add(Btn("Remove", delegate
        {
            Remove();
        }, 85));
        left.Controls.Add(top);
        top.Height = 116;
        top.Controls.Add(new Label { Text = "Saved privately on this PC", Width = 210, Height = 30, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 9) });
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
        launch.Controls.Add(Btn("Tile windows", delegate
        {
            Tile();
        }, 120));
        launch.Controls.Add(Btn("Stop relaunching", delegate
        {
            StopRelaunching();
        }, 165));
        content.Controls.Add(launch);
        rejoin.Text = "Relaunch this account if its Roblox process exits";
        rejoin.Width = 690;
        Row(content, rejoin);
        content.Controls.Add(new Label { Text = "Disconnect screens are not detected. Close that Roblox window to trigger rejoin.\nOpen RobloxAltsWindows before Roblox. Keep RobloxAltsWindows open while using multiple windows.", Width = 700, Height = 48, ForeColor = Color.DimGray });
        content.Controls.Add(new Label { Text = "02  /  PER-ACCOUNT AUTOCLICKER", Font = new Font("Segoe UI Semibold", 11), Width = 700, Height = 35 });
        Row(content, new Label { Text = "Click interval", Width = 140 }, hours, new Label { Text = "h", Width = 20 }, minutes, new Label { Text = "m", Width = 20 }, seconds, new Label { Text = "s", Width = 20 }, millis, new Label { Text = "ms", Width = 30 });
        button.Items.AddRange(new object[] { "Left", "Right" });
        kind.Items.AddRange(new object[] { "Single", "Double" });
        button.SelectedIndex = 0;
        kind.SelectedIndex = 0;
        Row(content, new Label { Text = "Mouse button", Width = 140 }, button, new Label { Text = "Click type", Width = 95 }, kind);
        Row(content, new Label { Text = "Repeat count", Width = 140 }, repeat, new Label { Text = "0 = repeat until stopped", Width = 280 });
        current.Text = "Use current cursor position (only when inside this Roblox window)";
        current.Width = 690;
        Row(content, current);
        foreground.Text = "Foreground clicks — moves your mouse and switches between game windows";
        foreground.Width = 700;
        Row(content, foreground);
        Row(content, new Label { Text = "Fixed client position", Width = 140 }, new Label { Text = "X", Width = 20 }, xpos, new Label { Text = "Y", Width = 20 }, ypos, AsyncBtn("Pick in 3 seconds", async delegate
        {
            await Pick();
        }, 165));
        Row(content, Btn("Start clicking", delegate
        {
            StartClick();
        }, 140), Btn("Stop selected", delegate
        {
            if (Selected != null)
                Selected.Clicking = false;
        }, 140), Btn("STOP ALL (F8)", delegate
        {
            StopClicks();
        }, 170));
        clickStatus.Width = 700;
        clickStatus.Height = 45;
        content.Controls.Add(clickStatus);
        content.Controls.Add(new Label { Text = "Background clicks may be ignored by Roblox or a game. Keep windows restored.\nGame rules may prohibit autoclicking or AFK automation. No reward or ban guarantee.", Width = 700, Height = 55, ForeColor = Color.DimGray });
        Twilight.GroupCards(content);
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
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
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
        layout.Controls.Add(content, 1, 1);
        layout.Controls.Add(status, 0, 2);
        layout.SetColumnSpan(status, 2);
        Controls.Add(layout);
        Twilight.Apply(this);
        content.BackColor = Twilight.Background;
        layout.BackColor = Twilight.Background;
        status.BackColor = Color.FromArgb(26, 18, 40);
        status.ForeColor = Twilight.Lavender;
        status.TextAlign = ContentAlignment.MiddleLeft;
        list.BorderStyle = BorderStyle.None;
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = 48;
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
            using (var font = new Font("Segoe UI Semibold", 10))
                TextRenderer.DrawText(e.Graphics, account == null ? "" : account.Name, font, new Rectangle(e.Bounds.Left + 14, e.Bounds.Top, e.Bounds.Width - 20, e.Bounds.Height), Twilight.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        list.SelectedIndexChanged += delegate
        {
            LoadSelected();
        };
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
            foreground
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
        tick.Interval = 50;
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
        Shown += delegate
        {
            Twilight.DarkTitleBar(this);
            if (!Native.RegisterHotKey(Handle, 1, 0x4000, 0x77))
                SetStatus("F8 is already in use by another app. Use STOP ALL here.");
            else
                SetStatus("Ready. F8 stops all autoclickers. Add an account to begin.");
        };
        FormClosing += delegate (object sender, FormClosingEventArgs e)
        {
            if (accounts.Any(a => a.Process != null && !SafeExited(a.Process)) && MessageBox.Show("Closing RobloxAltsWindows stops clicking and rejoining and releases the multi-window lock. Keep it open while Roblox windows are running. Close anyway?", "Close RobloxAltsWindows", MessageBoxButtons.YesNo) != DialogResult.Yes)
                e.Cancel = true;
            if (!e.Cancel)
            {
                closing = true;
                launchGeneration++;
                foreach (var a in accounts)
                    a.WantRun = false;
                StopClicks();
                tick.Stop();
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
            foreground.Checked = a.Foreground;
        }

        loading = false;
    }

    void SaveSelected()
    {
        if (loading || Selected == null)
            return;
        var a = Selected;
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
        a.Foreground = foreground.Checked;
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
            accounts.Remove(a);
            Store.Save(accounts);
            RefreshList(null);
            SetStatus("Local sign-in removed. To revoke it on Roblox, use Roblox Settings > Security > Where you're logged in.");
        }
    }

    bool HoldMulti()
    {
        if (multi != null)
            return true;
        if (Process.GetProcessesByName("RobloxPlayerBeta").Length > 0)
        {
            SetStatus("Close Roblox yourself, including its tray app, then launch from RobloxAltsWindows. Your running windows were left open.");
            return false;
        }

        try
        {
            bool created;
            multi = new Mutex(false, "ROBLOX_singletonEvent", out created);
            if (!created)
            {
                multi.Dispose();
                multi = null;
                SetStatus("Another launcher holds the Roblox lock. Close it first.");
                return false;
            }

            return true;
        }
        catch
        {
            SetStatus("Could not hold the multi-window lock. Close Roblox and other launchers first.");
            return false;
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

        if (HoldMulti())
            await Launch(a, true);
    }

    async Task StartAll()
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

        if (!HoldMulti())
            return;
        int generation = launchGeneration;
        foreach (var a in accounts.ToArray())
        {
            if (closing || generation != launchGeneration)
                break;
            a.Place = place;
            await Launch(a, true);
            await Task.Delay(2500);
        }

        if (!closing)
            Store.Save(accounts);
    }

    internal void StopRelaunching()
    {
        launchGeneration++;
        foreach (var a in accounts)
            a.WantRun = false;
        SetStatus("Automatic relaunch stopped. Existing Roblox windows stay open.");
    }

    internal async Task Launch(Account a, bool manual)
    {
        if (closing || a.Launching)
            return;
        if (a.Process != null && !SafeExited(a.Process))
        {
            SetStatus(a.Name + " already has a running window.");
            return;
        }

        a.Launching = true;
        int generation = launchGeneration;
        long place = a.Place;
        try
        {
            if (manual)
                a.Failures = 0;
            a.WantRun = true;
            string player = FindPlayer();
            if (!VerifyPlayer(player))
                throw new Exception("Roblox executable signature could not be verified. Reinstall Roblox from its official website.");
            string ticket = await RequestTicket(a);
            if (closing || generation != launchGeneration || !a.WantRun || !accounts.Contains(a))
                return;
            if (place <= 0)
                throw new Exception("Select a valid game before launching.");
            if (a.Process != null)
                a.Process.Dispose();
            a.Process = StartPlayer(player, Api.LaunchUri(ticket, place));
            a.Started = DateTime.UtcNow;
            a.NextLaunch = DateTime.UtcNow.AddSeconds(30);
            SetStatus("Launch requested for " + a.Name + ". Confirm its game window opens.");
        }
        catch (Exception ex)
        {
            if (closing || generation != launchGeneration)
                return;
            a.Failures++;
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

        a.Clicking = true;
        a.Count = 0;
        a.NextClick = DateTime.UtcNow;
        SetStatus("Autoclicker enabled for " + a.Name + ". F8 stops all clicking. Confirm the game accepts them.");
    }

    void StopClicks()
    {
        foreach (var a in accounts)
            a.Clicking = false;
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
        if (busy)
            return;
        busy = true;
        try
        {
            DateTime now = DateTime.UtcNow;
            foreach (var a in accounts.ToArray())
            {
                IntPtr h = Native.Window(a);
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

                    if (a.Foreground ? Native.RealClick(h, x, y, a.Button, a.Double) : Native.Click(h, x, y, a.Button, a.Double))
                    {
                        a.Count++;
                        if (a.Repeat > 0 && a.Count >= a.Repeat)
                            a.Clicking = false;
                    }

                    a.NextClick = now.AddMilliseconds((double)Math.Max(100, a.Interval));
                }

                if (a.WantRun && a.Rejoin && !a.Launching && now >= a.NextLaunch && (a.Process == null || SafeExited(a.Process)))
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
                    else
                        await Launch(a, false);
                }
            }

            if ((now - lastUi).TotalMilliseconds > 500)
            {
                lastUi = now;
                var a = Selected;
                clickStatus.Text = a == null ? "Select or add an account." : a.Name + " — " + (a.Clicking ? "CLICKING" : "stopped") + " | click sequences sent: " + a.Count + " | " + (Native.Window(a) != IntPtr.Zero ? "window detected" : "no game window") + "\nSent clicks do not confirm that the game accepted input.";
            }
        }
        finally
        {
            busy = false;
        }
    }

    void Tile()
    {
        var windows = accounts.Select(Native.Window).Where(h => h != IntPtr.Zero).ToArray();
        if (windows.Length == 0)
            return;
        Rectangle r = Screen.PrimaryScreen.WorkingArea;
        int cols = (int)Math.Ceiling(Math.Sqrt(windows.Length)), rows = (int)Math.Ceiling((double)windows.Length / cols);
        for (int i = 0; i < windows.Length; i++)
            Native.MoveWindow(windows[i], r.Left + i % cols * r.Width / cols, r.Top + i / cols * r.Height / rows, r.Width / cols, r.Height / rows, true);
        SetStatus("Windows tiled. Pick click positions again if their contents moved.");
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && m.WParam == new IntPtr(1))
            StopClicks();
        base.WndProc(ref m);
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
            return Tests.Run();
        if (args.Contains("--browser-test"))
            return BrowserTest.Run();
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
            using (var f = new MainForm())
            {
                Check(f.Text.StartsWith("RobloxAltsWindows"), "UI smoke");
                f.ShowInTaskbar = false;
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-4000, -4000);
                f.Show();
                Application.DoEvents();
                using (var bitmap = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bitmap, new Rectangle(0, 0, f.Width, f.Height));
                    bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview.png"));
                }
            }

            results.Add("PASS: desktop form construction");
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

    static void Finish(Task task)
    {
        var timeout = Stopwatch.StartNew();
        while (!task.IsCompleted && timeout.ElapsedMilliseconds < 3000)
        {
            Application.DoEvents();
            Thread.Sleep(5);
        }

        Check(task.IsCompleted, "test timed out");
        task.GetAwaiter().GetResult();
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
}

public class ClickProbe : Form
{
    public int Down, Up, RightDown, RightUp;
    public ClickProbe()
    {
        ClientSize = new Size(100, 100);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x201 || m.Msg == 0x203)
            Down++;
        if (m.Msg == 0x202)
            Up++;
        if (m.Msg == 0x204 || m.Msg == 0x206)
            RightDown++;
        if (m.Msg == 0x205)
            RightUp++;
        base.WndProc(ref m);
    }
}

public static class BrowserTest
{
    public static int Run()
    {
        string folder = Path.Combine(Path.GetTempPath(), "RobloxAltsWindows-browser-" + Guid.NewGuid().ToString("N"));
        string result = "FAIL: browser test did not complete";
        int code = 1;
        using (var form = new Form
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
                    var environment = await CoreWebView2Environment.CreateAsync(null, folder);
                    await browser.EnsureCoreWebView2Async(environment);
                    Login.Configure(browser.CoreWebView2);
                    browser.NavigationCompleted += (sender, args) =>
                    {
                        if (args.IsSuccess && Login.Allowed(browser.Source.AbsoluteUri) && browser.Source.Host.EndsWith("roblox.com"))
                        {
                            result = "PASS: WebView2 runtime initialized and Roblox HTTPS sign-in page completed navigation. No account credentials were supplied.";
                            code = 0;
                        }
                        else
                            result = "FAIL: sign-in navigation error: " + args.WebErrorStatus;
                        form.Close();
                    };
                    browser.Source = new Uri("https://www.roblox.com/login");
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

        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "browser-test-results.txt"), result);
        return code;
    }
}
