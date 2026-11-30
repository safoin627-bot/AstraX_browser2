using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AstraX;

public sealed class MainForm : Form
{
    private readonly WebView2 browser = new();
    private readonly TextBox address = new();
    private readonly Label status = new();

    public MainForm()
    {
        Text = "AstraX Lite";
        Width = 1100;
        Height = 720;
        MinimumSize = new Size(700, 450);
        Icon = new Icon(Path.Combine(AppContext.BaseDirectory, "AstraX.ico"));

        var bar = new FlowLayoutPanel {
            Dock = DockStyle.Top, Height = 48, WrapContents = false,
            Padding = new Padding(6)
        };

        Button back = Btn("←"), forward = Btn("→"), reload = Btn("⟳"), home = Btn("⌂");

        back.Click += (_,_) => { if (browser.CanGoBack) browser.GoBack(); };
        forward.Click += (_,_) => { if (browser.CanGoForward) browser.GoForward(); };
        reload.Click += (_,_) => browser.Reload();
        home.Click += (_,_) => Navigate("https://www.google.com/");

        address.Dock = DockStyle.Fill;
        address.Font = new Font("Segoe UI", 11);
        address.KeyDown += Address_KeyDown;

        bar.Controls.Add(back);
        bar.Controls.Add(forward);
        bar.Controls.Add(reload);
        bar.Controls.Add(home);
        bar.Controls.Add(address);

        browser.Dock = DockStyle.Fill;

        status.Dock = DockStyle.Bottom;
        status.Height = 22;
        status.Text = "Starting AstraX…";

        Controls.Add(browser);
        Controls.Add(status);
        Controls.Add(bar);

        Shown += async (_,_) => await StartBrowser();
    }

    private static Button Btn(string text) => new() {
        Text = text, Width = 40, Height = 34,
        FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 12)
    };

    private async System.Threading.Tasks.Task StartBrowser()
    {
        string data = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AstraX", "WebView2");
        Directory.CreateDirectory(data);

        var env = await CoreWebView2Environment.CreateAsync(null, data);
        await browser.EnsureCoreWebView2Async(env);

        browser.CoreWebView2.DownloadStarting += (_,e) => {
            string downloads = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads");
            Directory.CreateDirectory(downloads);

            string name = Path.GetFileName(e.ResultFilePath);
            if (string.IsNullOrWhiteSpace(name)) name = "AstraX-Download";
            e.ResultFilePath = Path.Combine(downloads, name);
            status.Text = "Downloading: " + name;
        };

        browser.CoreWebView2.NewWindowRequested += (_,e) => {
            e.Handled = true;
            Navigate(e.Uri);
        };

        browser.NavigationCompleted += (_,e) => {
            address.Text = browser.Source?.ToString() ?? "";
            status.Text = e.IsSuccess ? "Ready" : "Navigation failed";
        };

        Navigate("https://www.google.com/");
    }

    private void Address_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;

        string q = address.Text.Trim();
        if (q.Contains("://") == false && q.Contains(".") && !q.Contains(" "))
            q = "https://" + q;
        else if (!q.StartsWith("http://") && !q.StartsWith("https://"))
            q = "https://www.google.com/search?q=" + Uri.EscapeDataString(q);

        Navigate(q);
    }

    private void Navigate(string url)
    {
        if (browser.CoreWebView2 != null)
            browser.CoreWebView2.Navigate(url);
    }
}
