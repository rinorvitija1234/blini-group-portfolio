using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace BliniGroup.Desktop;

public sealed class MainForm : Form
{
    private const string AppUrl = "http://localhost:4000/login";
    private const string ApiHealthUrl = "http://localhost:4000/health";
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(45);

    private readonly HttpClient httpClient = new() { Timeout = TimeSpan.FromSeconds(3) };
    private readonly List<Process> startedProcesses = [];
    private readonly Label statusLabel = new();
    private readonly ProgressBar progressBar = new();
    private readonly WebView2 webView = new();
    private readonly Button retryButton = new();
    private bool isClosing;

    public MainForm()
    {
        Text = "Blini Group ERP";
        MinimumSize = new Size(1200, 760);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        BackColor = Color.White;

        BuildLayout();
        Shown += async (_, _) => await StartApplicationAsync();
        FormClosing += OnFormClosing;
    }

    private void BuildLayout()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            BackColor = Color.FromArgb(220, 24, 35),
            Padding = new Padding(18, 0, 18, 0)
        };

        var title = new Label
        {
            Dock = DockStyle.Left,
            Width = 360,
            Text = "BLINI GROUP ERP",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        statusLabel.Dock = DockStyle.Fill;
        statusLabel.Text = "Duke hapur programin...";
        statusLabel.ForeColor = Color.White;
        statusLabel.Font = new Font("Segoe UI", 10, FontStyle.Regular);
        statusLabel.TextAlign = ContentAlignment.MiddleRight;

        header.Controls.Add(statusLabel);
        header.Controls.Add(title);

        progressBar.Dock = DockStyle.Top;
        progressBar.Height = 4;
        progressBar.Style = ProgressBarStyle.Marquee;
        progressBar.MarqueeAnimationSpeed = 25;

        webView.Dock = DockStyle.Fill;
        webView.Visible = false;

        retryButton.Text = "Provo përsëri";
        retryButton.Width = 140;
        retryButton.Height = 38;
        retryButton.Visible = false;
        retryButton.Anchor = AnchorStyles.None;
        retryButton.Click += async (_, _) => await StartApplicationAsync();

        var centerPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        centerPanel.Controls.Add(retryButton);
        centerPanel.Resize += (_, _) =>
        {
            retryButton.Left = (centerPanel.ClientSize.Width - retryButton.Width) / 2;
            retryButton.Top = (centerPanel.ClientSize.Height - retryButton.Height) / 2;
        };

        Controls.Add(webView);
        Controls.Add(centerPanel);
        Controls.Add(progressBar);
        Controls.Add(header);
        centerPanel.SendToBack();
    }

    private async Task StartApplicationAsync()
    {
        retryButton.Visible = false;
        progressBar.Visible = true;
        webView.Visible = false;

        try
        {
            var root = FindApplicationRoot();
            SetStatus("Duke kontrolluar backend-in...");
            if (!await IsHealthyAsync(ApiHealthUrl))
            {
                StartBackend(root);
                await WaitUntilHealthyAsync(ApiHealthUrl, "backend");
            }

            SetStatus("Programi është gati");
            await OpenWebViewAsync();
        }
        catch (Exception ex)
        {
            progressBar.Visible = false;
            retryButton.Visible = true;
            SetStatus("Nuk u hap programi. " + ex.Message);
            MessageBox.Show(
                "Programi nuk u hap automatikisht.\n\n" + ex.Message,
                "Blini Group ERP",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async Task OpenWebViewAsync()
    {
        var userDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BliniGroupPortfolio",
            "WebView2");

        var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: userDataFolder);
        await webView.EnsureCoreWebView2Async(environment);

        webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
        webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
        webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        webView.Source = new Uri(AppUrl);
        webView.Visible = true;
        progressBar.Visible = false;
    }

    private void StartBackend(string root)
    {
        var packagedApi = Path.Combine(root, "api", "BliniGroup.Api.exe");
        if (File.Exists(packagedApi))
        {
            StartProcess(packagedApi, "", Path.GetDirectoryName(packagedApi)!,
                new Dictionary<string, string>
                {
                    ["ASPNETCORE_ENVIRONMENT"] = Environment.GetEnvironmentVariable("BLINI_ENVIRONMENT") ?? "Development",
                    ["ASPNETCORE_URLS"] = "http://localhost:4000"
                });
            return;
        }

        var apiProject = Path.Combine(root, "apps", "api");
        StartProcess("dotnet", "run --launch-profile BliniGroup.Api", apiProject);
    }

    private void StartProcess(string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string>? environmentVariables = null)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            },
            EnableRaisingEvents = true
        };

        if (environmentVariables is not null)
        {
            foreach (var item in environmentVariables)
            {
                process.StartInfo.Environment[item.Key] = item.Value;
            }
        }

        process.Start();
        startedProcesses.Add(process);
    }

    private async Task WaitUntilHealthyAsync(string url, string serviceName)
    {
        var deadline = DateTimeOffset.UtcNow + StartupTimeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            if (await IsHealthyAsync(url))
            {
                return;
            }

            await Task.Delay(1000);
            SetStatus($"Duke ndezur {serviceName}...");
        }

        throw new TimeoutException($"{serviceName} nuk u ndez brenda kohës së pritur.");
    }

    private async Task<bool> IsHealthyAsync(string url)
    {
        try
        {
            using var response = await httpClient.GetAsync(url);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private static string FindApplicationRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var packagedApi = Path.Combine(directory.FullName, "api", "BliniGroup.Api.exe");
            if (File.Exists(packagedApi))
            {
                return directory.FullName;
            }

            var packageJson = Path.Combine(directory.FullName, "package.json");
            var apiProject = Path.Combine(directory.FullName, "apps", "api", "BliniGroup.Api.csproj");
            if (File.Exists(packageJson) && File.Exists(apiProject))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Nuk u gjet folderi kryesor i programit.");
    }

    private void SetStatus(string text)
    {
        if (isClosing || IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => SetStatus(text));
            return;
        }

        statusLabel.Text = text;
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        isClosing = true;
        foreach (var process in startedProcesses)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // Best effort cleanup only.
            }
        }

        httpClient.Dispose();
    }
}
