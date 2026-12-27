// RobloxAltsWindows. See LICENSE and RoALT-LICENSE.txt.
// The use of Roblox's own launch-time graphics settings is informed by RoALT.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Xml;

// Changes three preferences for a serialized launch, then restores only values we own.
// Never writes account data, client binaries, FastFlags, or another process's memory.
public sealed class LightGameSettings : IDisposable
{
    static readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
    static readonly string[] names = { "FramerateCap", "GraphicsQualityLevel", "SavedQualityLevel" };
    static readonly string[] tags = { "int", "int", "token" };
    static readonly string[] lightValues = { "10", "1", "1" };
    readonly string settingsPath;
    readonly Dictionary<string, string> original;
    bool disposed;
    public bool RestoreFailed { get; private set; }
    public static string SettingsPath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "GlobalBasicSettings_13.xml"); }
    }

    LightGameSettings(string settings, Dictionary<string, string> baseline)
    {
        settingsPath = settings;
        original = baseline;
    }

    public static async Task<LightGameSettings> Acquire(string settings, string recovery, bool light, CancellationToken cancellation)
    {
        await gate.WaitAsync(cancellation);
        try
        {
            cancellation.ThrowIfCancellationRequested();
            // An ordinary launch needs no settings access unless there is recovery work.
            if (!light && !File.Exists(recovery))
                return new LightGameSettings(settings, null);
            XmlDocument document = Load(settings);
            XmlElement properties = Properties(document);
            Dictionary<string, string> baseline = Read(properties);
            if (File.Exists(recovery))
            {
                var previous = ReadRecovery(recovery);
                // A client may write the light values back when it exits. Preserve the
                // original values, while learning unrelated changes made by the user.
                for (int i = 0; i < names.Length; i++)
                    if (baseline[names[i]] == PresetValue(previous, i)) baseline[names[i]] = previous[names[i]];
            }
            baseline["AppliedCap"] = lightValues[0];
            AtomicWrite(recovery, new JavaScriptSerializer().Serialize(baseline));
            for (int i = 0; i < names.Length; i++)
                Set(properties, i, light ? lightValues[i] : baseline[names[i]]);
            AtomicWrite(settings, XmlText(document));
            return new LightGameSettings(settings, light ? baseline : null);
        }
        catch
        {
            gate.Release();
            throw;
        }
    }

    public static bool Recover(string settings, string recovery)
    {
        if (!File.Exists(recovery)) return true;
        // Do not race an in-flight launch that still needs to read its settings.
        if (!gate.Wait(0)) return false;
        try { Restore(settings, ReadRecovery(recovery)); return true; }
        catch { return false; }
        finally { gate.Release(); }
    }

    static XmlDocument Load(string path)
    {
        if (!File.Exists(path))
            throw new InvalidOperationException("Open Roblox normally once so it creates its graphics settings, or turn off Light game preset for this account.");
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4194304 }))
            document.Load(reader);
        Properties(document);
        return document;
    }

    static XmlElement Properties(XmlDocument document)
    {
        var matches = document.SelectNodes("/roblox/Item[@class='UserGameSettings']/Properties");
        if (matches == null || matches.Count != 1)
            throw new InvalidOperationException("Roblox's graphics settings format was not recognized. Turn off Light game preset for a normal launch.");
        return (XmlElement)matches[0];
    }

    static XmlElement Find(XmlElement properties, int i)
    {
        var matches = properties.SelectNodes("*[@name='" + names[i] + "']");
        if (matches.Count > 1 || (matches.Count == 1 && matches[0].Name != tags[i]))
            throw new InvalidOperationException("Unexpected or duplicate Roblox graphics setting: " + names[i]);
        return matches.Count == 0 ? null : (XmlElement)matches[0];
    }

    static Dictionary<string, string> Read(XmlElement properties)
    {
        var values = new Dictionary<string, string>();
        for (int i = 0; i < names.Length; i++)
        {
            var element = Find(properties, i);
            string value = element == null ? null : element.InnerText.Trim();
            int number;
            if (value != null && !int.TryParse(value, out number))
                throw new InvalidOperationException("Roblox's graphics setting is not a number: " + names[i]);
            values[names[i]] = value;
        }
        return values;
    }

    static string PresetValue(Dictionary<string, string> record, int i)
    {
        // Older three-field recovery records were created with a 15 FPS target.
        return i == 0 && !record.ContainsKey("AppliedCap") ? "15" : lightValues[i];
    }

    static Dictionary<string, string> ReadRecovery(string path)
    {
        var values = new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
        if (values == null || (values.Count != names.Length &&
            (values.Count != names.Length + 1 || !values.ContainsKey("AppliedCap") || values["AppliedCap"] != lightValues[0])))
            throw new InvalidOperationException("The light-preset recovery file could not be read. Existing settings were preserved.");
        foreach (string name in names)
        {
            int number;
            if (!values.ContainsKey(name) || (values[name] != null && !int.TryParse(values[name], out number)))
                throw new InvalidOperationException("Invalid light-preset recovery value. Existing settings were preserved.");
        }
        return values;
    }

    static void Set(XmlElement properties, int i, string value)
    {
        var element = Find(properties, i);
        if (value == null)
        {
            if (element != null) properties.RemoveChild(element);
            return;
        }
        if (element == null)
        {
            element = properties.OwnerDocument.CreateElement(tags[i]);
            element.SetAttribute("name", names[i]);
            properties.AppendChild(element);
        }
        element.InnerText = value;
    }

    static void Restore(string path, Dictionary<string, string> baseline)
    {
        var document = Load(path);
        var properties = Properties(document);
        var now = Read(properties);
        bool changed = false;
        for (int i = 0; i < names.Length; i++)
            if (now[names[i]] == PresetValue(baseline, i) && now[names[i]] != baseline[names[i]])
            {
                Set(properties, i, baseline[names[i]]);
                changed = true;
            }
        if (changed) AtomicWrite(path, XmlText(document));
    }

    static string XmlText(XmlDocument document)
    {
        var declaration = document.FirstChild as XmlDeclaration;
        if (declaration != null) declaration.Encoding = "utf-8";
        return document.OuterXml;
    }

    static void AtomicWrite(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        string temporary = path + ".light-" + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, text, new System.Text.UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try { if (original != null) Restore(settingsPath, original); }
        catch { RestoreFailed = true; } // Durable recovery values remain for the next launch/start.
        finally { gate.Release(); }
    }
}

public static class GameMemoryBudget
{
    // Keep 2 GiB available for Windows and interaction, in addition to another client.
    public static long RequiredRamMB(long largestPrivateMB)
    {
        long cost = Math.Max(1400, Math.Max(0, largestPrivateMB));
        return cost > long.MaxValue - 2048 ? long.MaxValue : cost + 2048;
    }

    public static string Describe(long ram, long commit, long largest)
    {
        if (ram <= 0 || commit <= 0) return "Memory low or unavailable. Wait before launching another game.";
        long need = RequiredRamMB(largest);
        string advice = CanLaunch(ram, commit, largest) ? "Memory check passed" :
            "Free " + (ram < need ? (need - ram) + " MB RAM" : "") +
            (ram < need && commit < need - 1024 ? " and " : "") +
            (commit < need - 1024 ? (need - 1024 - commit) + " MB commit" : "");
        return "Available  " + ram + " MB RAM  /  " + commit + " MB commit\n" + advice;
    }

    public static bool CanLaunch(long availableRamMB, long availableCommitMB, long largestPrivateMB)
    {
        long cost = Math.Max(1400, Math.Max(0, largestPrivateMB));
        if (cost > long.MaxValue - 2048) return false;
        return availableRamMB >= cost + 2048 && availableCommitMB >= cost + 1024;
    }
}

public static class LightGameSettingsTests
{
    static void Check(bool value, string description)
    {
        if (!value) throw new Exception(description);
    }

    static string Value(string path, string name)
    {
        var document = new XmlDocument { XmlResolver = null };
        document.Load(path);
        var element = document.SelectSingleNode("/roblox/Item/Properties/*[@name='" + name + "']");
        return element == null ? null : element.InnerText;
    }

    public static void Verify(List<string> results, Action<Task> finish)
    {
        string folder = Path.Combine(Store.Root, "graphics-fixtures");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "settings.xml"), recovery = Path.Combine(folder, "recovery.json");
        const string xml = "<?xml version=\"1.0\" encoding=\"utf-8\"?><roblox version=\"4\"><Item class=\"UserGameSettings\"><Properties><int name=\"FramerateCap\">144</int><int name=\"GraphicsQualityLevel\">10</int><token name=\"SavedQualityLevel\">10</token><string name=\"Other\">keep</string></Properties></Item></roblox>";
        File.WriteAllText(path, xml.Replace(">144<", ">15<"));
        File.WriteAllText(recovery, new JavaScriptSerializer().Serialize(new { FramerateCap = "144", GraphicsQualityLevel = "10", SavedQualityLevel = "10" }));
        Check(LightGameSettings.Recover(path, recovery) && Value(path, "FramerateCap") == "144", "old 15 FPS recovery records still restore");
        File.WriteAllText(path, xml);
        var acquire = LightGameSettings.Acquire(path, recovery, true, CancellationToken.None);
        finish(acquire);
        using (var lease = acquire.Result)
        {
            Check(Value(path, "FramerateCap") == "10" && Value(path, "GraphicsQualityLevel") == "1" && Value(path, "SavedQualityLevel") == "1", "light preset uses the three scoped graphics values");
            Check(Value(path, "Other") == "keep", "unrelated Roblox preferences are retained");
            using (var cancellation = new CancellationTokenSource())
            {
                var waiting = LightGameSettings.Acquire(path, recovery, false, cancellation.Token);
                Check(!waiting.IsCompleted, "another settings launch waits for the first lease");
                cancellation.Cancel();
                bool cancelled = false;
                try { finish(waiting); } catch (OperationCanceledException) { cancelled = true; }
                Check(cancelled, "a waiting settings launch can be cancelled");
            }
        }
        Check(Value(path, "FramerateCap") == "144" && Value(path, "GraphicsQualityLevel") == "10" && Value(path, "SavedQualityLevel") == "10", "all owned preferences restore after launch");
        acquire = LightGameSettings.Acquire(path, recovery, true, CancellationToken.None);
        finish(acquire);
        using (acquire.Result)
            File.WriteAllText(path, File.ReadAllText(path).Replace(">10<", ">60<").Replace(">keep<", ">user changed<"));
        Check(Value(path, "FramerateCap") == "60" && Value(path, "Other") == "user changed", "restoration preserves preferences changed manually during the lease");

        acquire = LightGameSettings.Acquire(path, recovery, true, CancellationToken.None);
        finish(acquire);
        acquire.Result.Dispose();
        File.WriteAllText(path, File.ReadAllText(path).Replace(">10<", ">1<").Replace(">60<", ">10<"));
        Check(LightGameSettings.Recover(path, recovery) && Value(path, "FramerateCap") == "60" && Value(path, "GraphicsQualityLevel") == "10", "late client writes recover to the latest user preferences");
        acquire = LightGameSettings.Acquire(path, recovery, false, CancellationToken.None);
        finish(acquire);
        using (acquire.Result) Check(Value(path, "FramerateCap") == "60", "a normal-quality launch keeps the user's own settings");

        string absentRecovery = Path.Combine(folder, "absent-recovery.json");
        File.WriteAllText(path, xml.Replace("<int name=\"GraphicsQualityLevel\">10</int>", ""));
        acquire = LightGameSettings.Acquire(path, absentRecovery, true, CancellationToken.None);
        finish(acquire);
        acquire.Result.Dispose();
        Check(Value(path, "GraphicsQualityLevel") == null, "preferences originally absent are removed on restore");

        File.WriteAllText(path, xml.Replace("utf-8", "utf-16"), System.Text.Encoding.Unicode);
        acquire = LightGameSettings.Acquire(path, recovery, true, CancellationToken.None);
        finish(acquire);
        acquire.Result.Dispose();
        Check(Value(path, "FramerateCap") == "144", "encoded XML remains readable after atomic changes and restoration");

        foreach (string invalid in new[]
        {
            "<!DOCTYPE roblox [<!ENTITY x SYSTEM 'file:///not-a-real-file'>]><roblox>&x;</roblox>",
            xml.Replace("</Properties>", "<int name=\"FramerateCap\">99</int></Properties>")
        })
        {
            File.WriteAllText(path, invalid);
            bool rejected = false;
            try { finish(LightGameSettings.Acquire(path, recovery, true, CancellationToken.None)); }
            catch (XmlException) { rejected = true; }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected && File.ReadAllText(path) == invalid, "unsafe or ambiguous settings are rejected without overwriting the file");
        }
        Check(GameMemoryBudget.Describe(3000, 2000, 2000).Contains("1048 MB RAM and 1024 MB commit") &&
            GameMemoryBudget.Describe(6000, 2000, 2000).Contains("Free 1024 MB commit") &&
            GameMemoryBudget.Describe(4048, 3024, 2000).Contains("passed"), "memory advice matches launch thresholds");
        Check(!GameMemoryBudget.CanLaunch(3000, 12000, 2000), "launch admission reserves RAM for the desktop");
        Check(!GameMemoryBudget.CanLaunch(10000, 2000, 2000), "launch admission also checks commit headroom");
        Check(GameMemoryBudget.CanLaunch(6000, 10000, 2500) && GameMemoryBudget.RequiredRamMB(2500) == 4548, "large private allocations are counted even when resident RAM was trimmed");
        Check(!GameMemoryBudget.CanLaunch(0, 0, 0), "unavailable memory readings fail closed");
        results.Add("PASS: scoped low graphics/10-FPS target; normal quality; serialized/cancelled preference leases; recovery, user edits, missing keys and XML encodings; unsafe XML rejection; RAM and commit admission reserves");
    }
}
