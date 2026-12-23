// 📌 ATLAS配信画面専用ビューア
// 💡 接続先の配信画面だけをウィンドウ全面に表示する単体ソフト。
// 💡 接続先は初回入力して保存し、引数・環境変数でも上書きできる。

using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AtlasBroadcastViewer;

// ⚙️ 保存設定（接続先URLとウィンドウ位置）。
internal sealed class ViewerConfig
{
    public string Url { get; set; } = "";
    public int Width { get; set; } = 1280;
    public int Height { get; set; } = 720;
    public int? Left { get; set; }
    public int? Top { get; set; }
    public bool Maximized { get; set; }
}

// 📁 設定ファイルの読み書き（%LOCALAPPDATA%配下）。
internal static class ConfigStore
{
    public static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ATLAS Broadcast");

    private static string FilePath => Path.Combine(DirectoryPath, "config.json");

    public static ViewerConfig Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<ViewerConfig>(
                    File.ReadAllText(FilePath));
                if (loaded is not null) return loaded;
            }
        }
        catch
        {
            // 💡 壊れた設定は初期値へ戻し、初回入力からやり直す。
        }
        return new ViewerConfig();
    }

    public static void Save(ViewerConfig config)
    {
        Directory.CreateDirectory(DirectoryPath);
        File.WriteAllText(
            FilePath,
            JsonSerializer.Serialize(
                config, new JsonSerializerOptions { WriteIndented = true }));
    }
}

// 🔗 接続先URLの検証と正規化。
internal static class UrlRules
{
    // 💡 http/httpsのみ許可し、画面指定が無ければ配信画面を補う。
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = "";
        var text = (input ?? "").Trim();
        if (text.Length == 0) return false;
        if (!text.Contains("://", StringComparison.Ordinal))
        {
            text = "http://" + text;
        }
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme is not ("http" or "https")) return false;
        if (string.IsNullOrEmpty(uri.Host)) return false;
        var result = uri.ToString();
        if (string.IsNullOrEmpty(uri.Fragment))
        {
            result = result.TrimEnd('/') + "/#/broadcast";
        }
        normalized = result;
        return true;
    }
}

// 🖥️ 配信画面だけを表示するメインウィンドウ。
internal sealed class MainForm : Form
{
    private readonly ViewerConfig _config;
    private readonly WebView2 _webView = new() { Dock = DockStyle.Fill };
    private readonly Panel _overlay = new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.FromArgb(10, 10, 12),
        Visible = false,
    };
    private readonly Label _overlayLabel = new()
    {
        Dock = DockStyle.Fill,
        ForeColor = Color.White,
        Font = new Font("Yu Gothic UI", 16, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleCenter,
    };
    private readonly System.Windows.Forms.Timer _retryTimer = new()
    {
        Interval = 5000,
    };
    private string _url;
    private bool _fullscreen;
    private FormWindowState _stateBeforeFullscreen = FormWindowState.Normal;
    private Rectangle _boundsBeforeFullscreen;

    public MainForm(ViewerConfig config, string url)
    {
        _config = config;
        _url = url;
        Text = "ATLAS 配信画面";
        BackColor = Color.FromArgb(10, 10, 12);
        ClientSize = new Size(
            Math.Clamp(config.Width, 640, 7680),
            Math.Clamp(config.Height, 360, 4320));
        if (config.Left is int left && config.Top is int top)
        {
            StartPosition = FormStartPosition.Manual;
            Location = new Point(left, top);
        }
        else
        {
            StartPosition = FormStartPosition.CenterScreen;
        }
        if (config.Maximized) WindowState = FormWindowState.Maximized;
        KeyPreview = true;

        _overlay.Controls.Add(_overlayLabel);
        Controls.Add(_overlay);
        Controls.Add(_webView);
        _overlay.BringToFront();

        _retryTimer.Tick += (_, _) => Navigate();
        KeyDown += OnKeyDown;
        FormClosing += (_, _) => SaveWindowState();
        Load += async (_, _) => await InitializeWebViewAsync();
    }

    // 🌐 WebView2初期化（自動再生を許可して読み上げ・警報音を出す）。
    private async Task InitializeWebViewAsync()
    {
        try
        {
            var userData = Path.Combine(ConfigStore.DirectoryPath, "WebView2");
            Directory.CreateDirectory(userData);
            var options = new CoreWebView2EnvironmentOptions
            {
                AdditionalBrowserArguments =
                    "--autoplay-policy=no-user-gesture-required",
            };
            var environment = await CoreWebView2Environment.CreateAsync(
                null, userData, options);
            await _webView.EnsureCoreWebView2Async(environment);
            var core = _webView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.NavigationStarting += OnNavigationStarting;
            core.NavigationCompleted += OnNavigationCompleted;
            core.NewWindowRequested += (_, e) => e.Handled = true;
            core.ProcessFailed += (_, _) => ShowRetry("表示プロセスが停止しました");
            Navigate();
        }
        catch (Exception ex)
        {
            ShowRetry(
                "WebView2を初期化できませんでした。\n" +
                "Microsoft Edge WebView2ランタイムを確認してください。\n" +
                ex.Message);
        }
    }

    // 🔐 トップレベル遷移は接続先オリジン内に限定する。
    private void OnNavigationStarting(
        object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var target)) return;
        if (target.Scheme is "about" or "data") return;
        if (!Uri.TryCreate(_url, UriKind.Absolute, out var origin)) return;
        var sameOrigin =
            target.Scheme == origin.Scheme &&
            target.Host == origin.Host &&
            target.Port == origin.Port;
        if (!sameOrigin) e.Cancel = true;
    }

    // 🔄 接続失敗時は表示を出して自動再接続する。
    private void OnNavigationCompleted(
        object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (e.IsSuccess)
        {
            _retryTimer.Stop();
            _overlay.Visible = false;
        }
        else
        {
            ShowRetry($"接続できません（{e.WebErrorStatus}）");
        }
    }

    private void ShowRetry(string reason)
    {
        _overlayLabel.Text =
            "ATLAS 配信画面\n\n" + reason +
            "\n5秒ごとに再接続しています…\n" +
            "接続先の変更は Ctrl+,（カンマ）";
        _overlay.Visible = true;
        _overlay.BringToFront();
        _retryTimer.Stop();
        _retryTimer.Start();
    }

    private void Navigate()
    {
        try
        {
            _webView.CoreWebView2?.Navigate(_url);
        }
        catch
        {
            // 💡 初期化前・終了直後の遷移失敗は次回再試行に任せる。
        }
    }

    // ⌨️ 全画面・再読み込み・終了・接続先変更のキー操作。
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F11)
        {
            SetFullscreen(!_fullscreen);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Escape && _fullscreen)
        {
            SetFullscreen(false);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.F5)
        {
            Navigate();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.Q)
        {
            Close();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.Oemcomma)
        {
            ChangeUrl();
            e.Handled = true;
        }
    }

    private void SetFullscreen(bool fullscreen)
    {
        if (fullscreen == _fullscreen) return;
        if (fullscreen)
        {
            _stateBeforeFullscreen = WindowState;
            _boundsBeforeFullscreen = Bounds;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal;
            Bounds = Screen.FromControl(this).Bounds;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = _stateBeforeFullscreen;
            if (_stateBeforeFullscreen == FormWindowState.Normal)
            {
                Bounds = _boundsBeforeFullscreen;
            }
        }
        _fullscreen = fullscreen;
    }

    // ⚙️ 接続先URLの変更ダイアログ。
    private void ChangeUrl()
    {
        var input = UrlDialog.Show(this, _url);
        if (input is null) return;
        _url = input;
        _config.Url = input;
        ConfigStore.Save(_config);
        Navigate();
    }

    private void SaveWindowState()
    {
        if (_fullscreen) return;
        _config.Maximized = WindowState == FormWindowState.Maximized;
        var bounds = WindowState == FormWindowState.Normal
            ? Bounds
            : RestoreBounds;
        _config.Width = bounds.Width;
        _config.Height = bounds.Height;
        _config.Left = bounds.Left;
        _config.Top = bounds.Top;
        try
        {
            ConfigStore.Save(_config);
        }
        catch
        {
            // 💡 終了時の保存失敗で終了を妨げない。
        }
    }
}

// 🔗 初回起動・変更時の接続先URL入力ダイアログ。
internal static class UrlDialog
{
    public static string? Show(IWin32Window? owner, string current)
    {
        using var form = new Form
        {
            Text = "ATLAS 配信画面 - 接続先",
            ClientSize = new Size(560, 190),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = owner is null
                ? FormStartPosition.CenterScreen
                : FormStartPosition.CenterParent,
        };
        var label = new Label
        {
            Text = "配信画面のURLを入力してください。\n" +
                   "例: http://ホスト名:8787/#/broadcast\n" +
                   "voice・sound・demo等のパラメータも含めて指定できます。",
            Location = new Point(16, 14),
            Size = new Size(528, 62),
        };
        var textBox = new TextBox
        {
            Text = current,
            Location = new Point(16, 84),
            Size = new Size(528, 28),
        };
        var ok = new Button
        {
            Text = "表示する",
            DialogResult = DialogResult.OK,
            Location = new Point(356, 132),
            Size = new Size(88, 34),
        };
        var cancel = new Button
        {
            Text = "キャンセル",
            DialogResult = DialogResult.Cancel,
            Location = new Point(456, 132),
            Size = new Size(88, 34),
        };
        form.Controls.AddRange([label, textBox, ok, cancel]);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        while (true)
        {
            var result = owner is null
                ? form.ShowDialog()
                : form.ShowDialog(owner);
            if (result != DialogResult.OK) return null;
            if (UrlRules.TryNormalize(textBox.Text, out var normalized))
            {
                return normalized;
            }
            MessageBox.Show(
                form,
                "http:// または https:// で始まるURLを入力してください。",
                "ATLAS 配信画面",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }
}

internal static class Program
{
    // 🚀 接続先の優先順位: 引数 > 環境変数 > 保存設定 > 初回入力。
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var config = ConfigStore.Load();
        var candidate =
            ArgumentUrl(args) ??
            Environment.GetEnvironmentVariable("ATLAS_BROADCAST_URL") ??
            config.Url;
        if (!UrlRules.TryNormalize(candidate, out var url))
        {
            var input = UrlDialog.Show(null, "");
            if (input is null) return;
            url = input;
        }
        config.Url = url;
        ConfigStore.Save(config);
        Application.Run(new MainForm(config, url));
    }

    private static string? ArgumentUrl(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i].StartsWith("--url=", StringComparison.Ordinal))
            {
                return args[i]["--url=".Length..];
            }
            if (args[i] == "--url" && i + 1 < args.Length) return args[i + 1];
            if (!args[i].StartsWith("-", StringComparison.Ordinal))
            {
                return args[i];
            }
        }
        return null;
    }
}
