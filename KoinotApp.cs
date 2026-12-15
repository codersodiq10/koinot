using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

internal static class KoinotApp
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length > 0 && args[0].Equals("--uninstall", StringComparison.OrdinalIgnoreCase))
        {
            AppSupport.Uninstall();
            return;
        }

        try
        {
            AppSupport.PrepareContent();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new KoinotWindow());
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                "Ilovani ishga tushirib bo'lmadi.\n\n" + exception.Message,
                AppSupport.DisplayName,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}

internal sealed class KoinotWindow : Form
{
    private readonly WebView2 browser = new WebView2();

    internal KoinotWindow()
    {
        Text = AppSupport.DisplayName;
        Width = 1280;
        Height = 820;
        MinimumSize = new System.Drawing.Size(800, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        browser.Dock = DockStyle.Fill;
        browser.CreationProperties = new CoreWebView2CreationProperties
        {
            UserDataFolder = AppSupport.WebViewDataDirectory
        };
        Controls.Add(browser);
        Shown += InitializeBrowser;
    }

    private async void InitializeBrowser(object sender, EventArgs e)
    {
        try
        {
            await browser.EnsureCoreWebView2Async();
            browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
            browser.CoreWebView2.Settings.AreDevToolsEnabled = false;
            browser.CoreWebView2.NavigationStarting += BlockExternalNavigation;
            browser.Source = new Uri(Path.Combine(AppSupport.ContentDirectory,
                "Koinot laboratoriyasi.html"));
        }
        catch (Exception exception)
        {
            string message = "Koinot laboratoriyasini ishga tushirib bo'lmadi.\n\n" +
                exception.Message;
            if (!AppSupport.HasWebViewRuntime())
            {
                message += "\n\nMicrosoft Edge WebView2 Runtime o'rnatilmagan. " +
                    "Uni https://developer.microsoft.com/microsoft-edge/webview2/ " +
                    "manzilidan o'rnating.";
            }

            MessageBox.Show(this, message, AppSupport.DisplayName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    private static void BlockExternalNavigation(object sender,
        CoreWebView2NavigationStartingEventArgs e)
    {
        if (!e.Uri.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            e.Cancel = true;
    }
}
