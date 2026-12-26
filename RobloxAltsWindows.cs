// RobloxAltsWindows - local Roblox account launcher. See README.md and THIRD-PARTY.txt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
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
        Cursor.Position = p;
        for (int i = 0; i < (twice ? 2 : 1); i++)
        {
            mouse_event(button == 1 ? 8u : 2u, 0, 0, 0, UIntPtr.Zero);
            mouse_event(button == 1 ? 16u : 4u, 0, 0, 0, UIntPtr.Zero);
        }

        return true;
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
        if (Uri.TryCreate(text, UriKind.Absolute, out u) && u.Scheme == "https" && (u.Host == "roblox.com" || u.Host == "www.roblox.com"))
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
    Button done = new Button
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
        done.Enabled = false;
        Shown += async delegate
        {
            try
            {
                profile = Path.Combine(Store.Root, "login-" + Guid.NewGuid().ToString("N"));
                var env = await CoreWebView2Environment.CreateAsync(null, profile);
                await web.EnsureCoreWebView2Async(env);
                web.CoreWebView2.Settings.AreDevToolsEnabled = false;
                web.CoreWebView2.Settings.IsPasswordAutosaveEnabled = false;
                web.CoreWebView2.Settings.IsGeneralAutofillEnabled = false;
                web.CoreWebView2.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                };
                web.CoreWebView2.DownloadStarting += (s, e) =>
                {
                    e.Cancel = true;
                };
                web.CoreWebView2.NavigationStarting += (s, e) =>
                {
                    if (!Allowed(e.Uri))
                    {
                        e.Cancel = true;
                    }
                };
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
        return Uri.TryCreate(text, UriKind.Absolute, out u) && u.Scheme == "https" && (u.Host == "roblox.com" || u.Host.EndsWith(".roblox.com", StringComparison.OrdinalIgnoreCase) || u.Host == "accounts.google.com" || u.Host == "appleid.apple.com");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (web.CoreWebView2 != null)
            web.CoreWebView2.CookieManager.DeleteAllCookies();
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
    List<Account> accounts;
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
    DateTime lastUi;
    HashSet<Account> active = new HashSet<Account>();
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
        Size = new Size(1050, 875);
        MinimumSize = new Size(1000, 850);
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
        top.Controls.Add(new Label { Text = "SAVED ACCOUNTS", Width = 210, Height = 27 });
        top.Controls.Add(AsyncBtn("Add account", async delegate
        {
            await Add();
        }, 105));
        top.Controls.Add(Btn("Remove", delegate
        {
            Remove();
        }, 85));
        left.Controls.Add(top);
        var content = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(20)
        };
        Controls.Add(content);
        content.BringToFront();
        content.Controls.Add(new Label { Text = "Launch & rejoin", Font = new Font(Font, FontStyle.Bold), Width = 700, Height = 30 });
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
            foreach (var a in accounts)
                a.WantRun = false;
            SetStatus("Automatic relaunch stopped. Existing Roblox windows stay open.");
        }, 165));
        content.Controls.Add(launch);
        rejoin.Text = "Relaunch this account if its Roblox process exits";
        rejoin.Width = 690;
        Row(content, rejoin);
        content.Controls.Add(new Label { Text = "Disconnect screens are not detected. Close that Roblox window to trigger rejoin.\nOpen RobloxAltsWindows before Roblox. Keep RobloxAltsWindows open while using multiple windows.", Width = 700, Height = 48, ForeColor = Color.DimGray });
        content.Controls.Add(new Label { Text = "Autoclicker — selected account", Font = new Font(Font, FontStyle.Bold), Width = 700, Height = 35 });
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
        status.Dock = DockStyle.Bottom;
        status.Height = 62;
        status.Padding = new Padding(12);
        status.BackColor = Color.FromArgb(225, 234, 244);
        Controls.Clear();
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        left.Dock = DockStyle.Fill;
        status.Dock = DockStyle.Fill;
        layout.Controls.Add(left, 0, 0);
        layout.Controls.Add(content, 1, 0);
        layout.Controls.Add(status, 0, 1);
        layout.SetColumnSpan(status, 2);
        Controls.Add(layout);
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
            await Tick();
        };
        tick.Start();
        Shown += delegate
        {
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
                StopClicks();
                tick.Stop();
                Native.UnregisterHotKey(Handle, 1);
                if (multi != null)
                    multi.Dispose();
                Store.Save(accounts);
            }
        };
    }

    Button AsyncBtn(string name, Func<Task> action, int width)
    {
        var b = new Button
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
        var b = new Button
        {
            Text = name,
            Width = width,
            Height = 34,
            FlatStyle = FlatStyle.System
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
            Height = 43,
            WrapContents = false
        };
        foreach (var child in children)
            p.Controls.Add(child);
        c.Controls.Add(p);
    }

    void SetStatus(string s)
    {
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
        foreach (var a in accounts.ToArray())
        {
            a.Place = place;
            await Launch(a, true);
            await Task.Delay(2500);
        }

        Store.Save(accounts);
    }

    async Task Launch(Account a, bool manual)
    {
        if (a.Launching)
            return;
        if (a.Process != null && !SafeExited(a.Process))
        {
            SetStatus(a.Name + " already has a running window.");
            return;
        }

        a.Launching = true;
        try
        {
            if (manual)
                a.Failures = 0;
            a.WantRun = true;
            string player = Api.Player();
            if (!Trust.Roblox(player))
                throw new Exception("Roblox executable signature could not be verified. Reinstall Roblox from its official website.");
            string ticket = await Api.Ticket(a);
            a.Process = Process.Start(new ProcessStartInfo(player, Api.LaunchUri(ticket, a.Place)) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(player) });
            a.Started = DateTime.UtcNow;
            a.NextLaunch = DateTime.UtcNow.AddSeconds(30);
            SetStatus("Launch requested for " + a.Name + ". Confirm its game window opens.");
        }
        catch (Exception ex)
        {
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

    async Task Tick()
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

                if (a.WantRun && a.Rejoin && !a.Launching && now >= a.NextLaunch && a.Process != null && SafeExited(a.Process))
                {
                    if ((now - a.Started).TotalSeconds < 120)
                        a.Failures++;
                    else
                        a.Failures = 0;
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
            {
                var handle = target.Handle;
                Check(!Native.Click(handle, -1, 4, 0, false), "out of bounds");
                Check(Native.Click(handle, 10, 10, 0, true), "post click");
                Application.DoEvents();
                Check(target.Down == 2 && target.Up == 2, "targeted double click");
            }

            results.Add("PASS: click bounds and target-only double-click delivery");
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
    }
}

public class ClickProbe : Form
{
    public int Down, Up;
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
        base.WndProc(ref m);
    }
}
