using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Player bug reports (see <see cref="BugReportDialog"/> for the panel). Collects the last few errors and the steps that
/// led up to them, a screenshot from the moment the game was paused, the Unity logs and the run save, writes them to a
/// dated folder under persistentDataPath/BugReports, and posts them to a Discord channel through a webhook.
/// The player's Windows username is replaced with &lt;user&gt; in everything sent.
/// </summary>
public static class BugReport
{
    public const string FolderName = "BugReports";
    const int MaxErrors = 20;
    const int MaxSteps = 40;
    const int MaxLogBytes = 3 * 1024 * 1024;   // per log; Discord allows about 10 MB per message
    const int KeptReportFolders = 10;
    const float MinSecondsBetweenSends = 60f;

    public struct Result
    {
        public bool Sent;
        public bool TooSoon;
        public string Folder;
        public string Error;
    }

    static readonly object logLock = new object();
    static readonly Queue<string> recentErrors = new Queue<string>();
    static readonly Queue<string> recentSteps = new Queue<string>();
    static int errorCount;
    static Texture2D pauseScreenshot;

    /// <summary>The game as it looked when it was last paused (also the backdrop of the Pause and Options menus).</summary>
    public static Texture2D PauseScreenshot => pauseScreenshot;
    static float lastSentAt = -1000f;

    public static bool IsSending { get; private set; }
    public static float SecondsUntilNextSend => Mathf.Max(0f, lastSentAt + MinSecondsBetweenSends - Time.unscaledTime);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        lock (logLock)
        {
            recentErrors.Clear();
            recentSteps.Clear();
            errorCount = 0;
        }
        lastSentAt = -1000f;
        IsSending = false;
        Application.logMessageReceivedThreaded -= OnLog;
        Application.logMessageReceivedThreaded += OnLog;
    }

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            return;
        lock (logLock)
        {
            errorCount++;
            recentErrors.Enqueue(DateTime.Now.ToString("HH:mm:ss") + " [" + type + "] " + condition
                + (string.IsNullOrEmpty(stackTrace) ? "" : "\n" + stackTrace.TrimEnd()));
            while (recentErrors.Count > MaxErrors)
                recentErrors.Dequeue();
        }
    }

    /// <summary>
    /// A breadcrumb: one line in the log and in the report's "Recent steps" (new run, node entered, fight started...).
    /// Main thread, view side only: never call it from simulated game logic.
    /// </summary>
    public static void Step(string message)
    {
        Debug.Log("[Run] " + message);
        lock (logLock)
        {
            recentSteps.Enqueue(DateTime.Now.ToString("HH:mm:ss") + "  " + message);
            while (recentSteps.Count > MaxSteps)
                recentSteps.Dequeue();
        }
    }

    /// <summary>
    /// Grabs this frame once it has rendered, for the report's screenshot. The pause menu yields on this before it
    /// shows, so the shot is the game as the player last saw it, not the menu.
    /// </summary>
    public static IEnumerator CaptureAtEndOfFrame()
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = null;
        try
        {
            shot = ScreenCapture.CaptureScreenshotAsTexture();
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Bug report: screenshot failed (" + exception.Message + ")");
        }
        if (shot == null)
            yield break;
        if (pauseScreenshot != null)
            UnityEngine.Object.Destroy(pauseScreenshot);
        pauseScreenshot = shot;
    }

    /// <summary>
    /// Builds the report, saves it locally and posts it. Runs as a coroutine on <paramref name="host"/>;
    /// <paramref name="done"/> is always called once (also when sending fails or is skipped).
    /// </summary>
    public static IEnumerator Send(string note, string contact, string webhookUrl, Action<Result> done)
    {
        var result = new Result();
        if (IsSending || SecondsUntilNextSend > 0f)
        {
            result.TooSoon = !IsSending;
            result.Error = IsSending ? "already sending" : "too soon";
            done?.Invoke(result);
            yield break;
        }

        IsSending = true;
        List<(string name, byte[] bytes, string mime)> files = null;
        string summaryText = null;
        try
        {
            summaryText = BuildInfo(note, contact);
            files = CollectFiles(summaryText);
            result.Folder = SaveLocally(files, note);
        }
        catch (Exception exception)
        {
            result.Error = "could not build the report: " + exception.Message;
        }

        if (files == null)
        {
            IsSending = false;
            done?.Invoke(result);
            yield break;
        }

        if (!IsWebhook(webhookUrl))
        {
            result.Error = "no webhook configured";
            IsSending = false;
            done?.Invoke(result);
            yield break;
        }

        var form = new List<IMultipartFormSection>
        {
            new MultipartFormDataSection("payload_json", BuildPayload(note, contact), "application/json"),
        };
        for (int i = 0; i < files.Count; i++)
            form.Add(new MultipartFormFileSection("files[" + i + "]", files[i].bytes, files[i].name, files[i].mime));

        string url = webhookUrl.Trim();
        url += url.Contains("?") ? "&wait=true" : "?wait=true";
        using (UnityWebRequest request = UnityWebRequest.Post(url, form))
        {
            request.timeout = 60;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                result.Sent = true;
                lastSentAt = Time.unscaledTime;
            }
            else
            {
                result.Error = request.responseCode + " " + request.error;
                // Not Debug.LogError: a failed upload is not a game bug and would land in the next report's errors.
                Debug.LogWarning("Bug report: upload failed (" + result.Error + ") " + Truncate(request.downloadHandler?.text, 300));
            }
        }

        IsSending = false;
        done?.Invoke(result);
    }

    public static bool IsWebhook(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        url = url.Trim();
        return url.StartsWith("https://discord.com/api/webhooks/") || url.StartsWith("https://discordapp.com/api/webhooks/")
            || url.StartsWith("https://ptb.discord.com/api/webhooks/") || url.StartsWith("https://canary.discord.com/api/webhooks/");
    }

    public static void OpenFolder(string folder)
    {
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
        Application.OpenURL(new Uri(folder).AbsoluteUri);
    }

    // ---- Report contents ----------------------------------------------------------------------------------------

    static string BuildInfo(string note, string contact)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Hecatomb bug report");
        sb.AppendLine("Version: " + Application.version + " (Unity " + Application.unityVersion + ")" + (Application.isEditor ? " [editor]" : ""));
        sb.AppendLine("Time: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " local, " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC");
        sb.AppendLine("Contact: " + (string.IsNullOrWhiteSpace(contact) ? "(none)" : contact.Trim()));
        sb.AppendLine();
        sb.AppendLine("What happened:");
        sb.AppendLine(string.IsNullOrWhiteSpace(note) ? "(no description)" : note.Trim());
        sb.AppendLine();

        sb.AppendLine("== Game ==");
        foreach (string line in GameLines())
            sb.AppendLine(line);
        sb.AppendLine();

        sb.AppendLine("== System ==");
        sb.AppendLine("OS: " + SystemInfo.operatingSystem);
        sb.AppendLine("CPU: " + SystemInfo.processorType + " (" + SystemInfo.processorCount + " threads), RAM " + SystemInfo.systemMemorySize + " MB");
        sb.AppendLine("GPU: " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsMemorySize + " MB, " + SystemInfo.graphicsDeviceVersion + ")");
        sb.AppendLine("Screen: " + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height + " " + UnityEngine.Screen.fullScreenMode + ", " + UnityEngine.Screen.currentResolution.refreshRateRatio.value.ToString("0") + " Hz, quality " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
        sb.AppendLine("Language: " + Application.systemLanguage);
        sb.AppendLine();

        string[] steps, errors;
        int errorTotal;
        lock (logLock)
        {
            steps = recentSteps.ToArray();
            errors = recentErrors.ToArray();
            errorTotal = errorCount;
        }

        sb.AppendLine("== Recent steps ==");
        if (steps.Length == 0) sb.AppendLine("(none)");
        foreach (string step in steps) sb.AppendLine(step);
        sb.AppendLine();

        sb.AppendLine("== Errors this session: " + errorTotal + (errorTotal > errors.Length ? " (last " + errors.Length + " below)" : "") + " ==");
        if (errors.Length == 0) sb.AppendLine("(none)");
        foreach (string error in errors)
        {
            sb.AppendLine(error);
            sb.AppendLine();
        }
        return Redact(sb.ToString());
    }

    static IEnumerable<string> GameLines()
    {
        var lines = new List<string>();
        void Add(string label, Func<string> value)
        {
            try { lines.Add(label + ": " + value()); }
            catch (Exception exception) { lines.Add(label + ": (unavailable: " + exception.GetType().Name + ")"); }
        }

        Controller c = Controller.Instance;
        if (c == null)
        {
            lines.Add("(no controller)");
            return lines;
        }

        Add("Screen", () => ScreenHandler.Instance != null && ScreenHandler.Instance.CurrentScreen != null ? ScreenHandler.Instance.CurrentScreen.Name.ToString() : "(none)");
        Add("Run seed", () => c.RunSeed.ToString());
        Add("Run type", () => c.IsTestChamber ? "test chamber" : c.IsTutorialRun ? "tutorial" : "normal");
        Add("Heartstrings", () => c.RunHeartStrings.ToString());
        Add("Paused", () => c.GamePaused.ToString());
        Add("In combat", () => c.GameRunning.ToString());
        if (c.GameRunning && c.Player1 != null && c.Player2 != null)
        {
            Add("Fight", () => c.ProgressionHandler != null ? c.ProgressionHandler.GetCurrentFightDisplayName() : "?");
            Add("Turn", () => c.Player1.TurnNumber + " (current player: " + (c.CanonGameState?.CurrentPlayer == c.Player1 ? "you" : "opponent") + ")");
            Add("Health", () => "you " + c.Player1.Health + ", opponent " + c.Player2.Health);
        }
        Add("Run save on disk", () => File.Exists(RunSave.Path) ? File.GetLastWriteTime(RunSave.Path).ToString("yyyy-MM-dd HH:mm:ss") : "none");
        return lines;
    }

    static List<(string name, byte[] bytes, string mime)> CollectFiles(string summaryText)
    {
        var files = new List<(string, byte[], string)>
        {
            ("report.txt", Encoding.UTF8.GetBytes(summaryText), "text/plain"),
        };

        if (pauseScreenshot != null)
        {
            try { files.Add(("screenshot.jpg", pauseScreenshot.EncodeToJPG(85), "image/jpeg")); }
            catch (Exception exception) { Debug.LogWarning("Bug report: could not encode screenshot (" + exception.Message + ")"); }
        }

        string log = Application.consoleLogPath;
        if (!string.IsNullOrEmpty(log))
        {
            AddText(files, log, Application.isEditor ? "Editor.log" : "Player.log");
            string dir = Path.GetDirectoryName(log);
            string prev = Path.Combine(dir ?? "", Path.GetFileNameWithoutExtension(log) + "-prev" + Path.GetExtension(log));
            AddText(files, prev, Application.isEditor ? "Editor-prev.log" : "Player-prev.log");
        }
        AddText(files, RunSave.Path, RunSave.FileName);
        return files;
    }

    static void AddText(List<(string, byte[], string)> files, string path, string name)
    {
        string text = ReadTail(path, MaxLogBytes);
        if (text != null)
            files.Add((name, Encoding.UTF8.GetBytes(Redact(text)), "text/plain"));
    }

    /// <summary>The file's last <paramref name="maxBytes"/>, readable while Unity still has the log open.</summary>
    static string ReadTail(string path, int maxBytes)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                bool trimmed = stream.Length > maxBytes;
                if (trimmed) stream.Seek(-maxBytes, SeekOrigin.End);
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string text = reader.ReadToEnd();
                    return trimmed ? "[... start of log trimmed, last " + (maxBytes / (1024 * 1024)) + " MB below ...]\n" + text : text;
                }
            }
        }
        catch (Exception exception)
        {
            return "(could not read " + Path.GetFileName(path) + ": " + exception.Message + ")";
        }
    }

    static string SaveLocally(List<(string name, byte[] bytes, string mime)> files, string note)
    {
        string root = Path.Combine(Application.persistentDataPath, FolderName);
        string folder = Path.Combine(root, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
        Directory.CreateDirectory(folder);
        foreach (var file in files)
            File.WriteAllBytes(Path.Combine(folder, file.name), file.bytes);

        try
        {
            var old = new List<string>(Directory.GetDirectories(root));
            old.Sort(StringComparer.Ordinal);
            for (int i = 0; i < old.Count - KeptReportFolders; i++)
                Directory.Delete(old[i], true);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Bug report: could not tidy old reports (" + exception.Message + ")");
        }
        return folder;
    }

    // ---- Discord payload ----------------------------------------------------------------------------------------

    [Serializable] class Payload { public string username; public Embed[] embeds; public AllowedMentions allowed_mentions; }
    [Serializable] class AllowedMentions { public string[] parse = new string[0]; }
    [Serializable] class Embed { public string title; public string description; public int color; public Field[] fields; }
    [Serializable] class Field { public string name; public string value; public bool inline; }

    static string BuildPayload(string note, string contact)
    {
        Controller c = Controller.Instance;
        var fields = new List<Field>
        {
            new Field { name = "Version", value = Application.version + (Application.isEditor ? " (editor)" : ""), inline = true },
        };
        void Add(string name, Func<string> value, bool inline = true)
        {
            string text;
            try { text = value(); }
            catch { text = "?"; }
            if (!string.IsNullOrWhiteSpace(text))
                fields.Add(new Field { name = name, value = Truncate(text, 1000), inline = inline });
        }

        if (c != null)
        {
            Add("Screen", () => ScreenHandler.Instance?.CurrentScreen != null ? ScreenHandler.Instance.CurrentScreen.Name.ToString() : null);
            Add("Seed", () => c.RunSeed + (c.IsTestChamber ? " (test chamber)" : c.IsTutorialRun ? " (tutorial)" : ""));
            if (c.GameRunning && c.Player1 != null)
                Add("Fight", () => c.ProgressionHandler.GetCurrentFightDisplayName() + ", turn " + c.Player1.TurnNumber);
        }
        int errors;
        lock (logLock) errors = errorCount;
        Add("Errors", () => errors.ToString());
        Add("System", () => Redact(SystemInfo.operatingSystem + "\n" + SystemInfo.graphicsDeviceName), false);
        Add("Contact", () => string.IsNullOrWhiteSpace(contact) ? null : contact.Trim(), false);

        var payload = new Payload
        {
            username = "Hecatomb Bug Report",
            allowed_mentions = new AllowedMentions(),
            embeds = new[]
            {
                new Embed
                {
                    title = "Bug report",
                    description = Truncate(string.IsNullOrWhiteSpace(note) ? "*(no description)*" : note.Trim(), 3500),
                    color = 0xD9733F,
                    fields = fields.ToArray(),
                },
            },
        };
        return JsonUtility.ToJson(payload);
    }

    // ---- Helpers ------------------------------------------------------------------------------------------------

    static Regex userPathPattern;

    /// <summary>
    /// Replaces the player's Windows username with &lt;user&gt; in paths (C:\Users\name\...) and in the editor's
    /// licensing channel names (LicenseClient-name). Not every bare occurrence: a short or common username would mangle the log.
    /// </summary>
    static string Redact(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        if (userPathPattern == null)
        {
            string user = Environment.UserName;
            if (string.IsNullOrEmpty(user))
                return text;
            userPathPattern = new Regex(@"([\\/]Users[\\/]|LicenseClient-)" + Regex.Escape(user) + @"(?=[\\/\-""\s]|$)", RegexOptions.IgnoreCase | RegexOptions.Multiline);
        }
        return userPathPattern.Replace(text, "$1<user>");
    }

    static string Truncate(string text, int max)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= max) return text;
        return text.Substring(0, max - 1) + "…";
    }
}
