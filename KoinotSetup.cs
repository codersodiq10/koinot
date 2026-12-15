using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

internal static class KoinotSetup
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        try
        {
            string installDirectory = AppSupport.DefaultInstallDirectory;
            bool silent = false;

            foreach (string argument in args)
            {
                if (argument.Equals("--silent", StringComparison.OrdinalIgnoreCase))
                    silent = true;
                else if (argument.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase))
                    installDirectory = argument.Substring("--dir=".Length).Trim('"');
            }

            if (silent)
            {
                Install(installDirectory, true, true, null);
                return;
            }

            Application.Run(new SetupWindow(installDirectory));
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                "Dasturni o'rnatib bo'lmadi.\n\n" + exception.Message,
                AppSupport.DisplayName + " — o'rnatuvchi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    internal static void Install(string installDirectory, bool createDesktopShortcut,
        bool launchAfterInstall, IWin32Window owner)
    {
        if (!AppSupport.HasWebViewRuntime())
            InstallWebViewRuntime(owner);

        string executable = Path.Combine(installDirectory, AppSupport.ExecutableName);
        foreach (Process runningApp in Process.GetProcessesByName(
            Path.GetFileNameWithoutExtension(AppSupport.ExecutableName)))
        {
            using (runningApp)
            {
                if (!runningApp.HasExited && runningApp.MainModule != null &&
                    String.Equals(runningApp.MainModule.FileName, executable,
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Yangilashdan oldin Koinot laboratoriyasi ilovasini yoping.");
                }
            }
        }

        Directory.CreateDirectory(installDirectory);
        string[] resources =
        {
            "KoinotSetup.App.exe|Koinot laboratoriyasi.exe",
            "KoinotSetup.Core.dll|Microsoft.Web.WebView2.Core.dll",
            "KoinotSetup.WinForms.dll|Microsoft.Web.WebView2.WinForms.dll",
            "KoinotSetup.Loader.dll|WebView2Loader.dll",
            "KoinotSetup.License.txt|WebView2-LICENSE.txt"
        };

        foreach (string resource in resources)
        {
            string[] parts = resource.Split('|');
            ExtractResource(parts[0], Path.Combine(installDirectory, parts[1]));
        }

        string startMenu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs");
        Directory.CreateDirectory(startMenu);
        AppSupport.CreateShortcut(
            Path.Combine(startMenu, AppSupport.DisplayName + ".lnk"), executable);

        if (createDesktopShortcut)
        {
            string desktop = Environment.GetFolderPath(
                Environment.SpecialFolder.DesktopDirectory);
            AppSupport.CreateShortcut(
                Path.Combine(desktop, AppSupport.DisplayName + ".lnk"), executable);
        }

        AppSupport.RegisterInstallation(installDirectory);

        if (launchAfterInstall)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = installDirectory,
                UseShellExecute = true
            });
        }
    }

    private static void InstallWebViewRuntime(IWin32Window owner)
    {
        string bootstrapperPath = Path.Combine(Path.GetTempPath(),
            "KoinotLaboratoriyasi-WebView2-" + Guid.NewGuid().ToString("N") + ".exe");

        try
        {
            ExtractResource("KoinotSetup.WebView2Bootstrapper.exe", bootstrapperPath);
            Process installer = Process.Start(new ProcessStartInfo
            {
                FileName = bootstrapperPath,
                Arguments = "/silent /install",
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (installer == null)
                throw new InvalidOperationException(
                    "Microsoft WebView2 Runtime o'rnatuvchisini ishga tushirib bo'lmadi.");

            using (installer)
            {
                if (owner == null)
                    installer.WaitForExit();
                else
                {
                    using (SetupWindow.RuntimeInstallWindow progress =
                        new SetupWindow.RuntimeInstallWindow(installer))
                        progress.ShowDialog(owner);
                }

                if (installer.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        "WebView2 Runtime o'rnatilmadi (xato kodi: " +
                        installer.ExitCode + "). Runtime'ni yuklab o'rnatish uchun " +
                        "internetga ulaning, so'ng Setup.exe ni qayta oching.");
                }
            }

            if (!AppSupport.HasWebViewRuntime())
            {
                throw new InvalidOperationException(
                    "Microsoft o'rnatuvchisi tugadi, ammo WebView2 Runtime topilmadi. " +
                    "Internetga ulaning va Setup.exe ni qayta ishga tushiring.");
            }
        }
        finally
        {
            if (File.Exists(bootstrapperPath))
                File.Delete(bootstrapperPath);
        }
    }

    private static void ExtractResource(string resourceName, string destination)
    {
        using (Stream input = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream(resourceName))
        {
            if (input == null)
                throw new InvalidOperationException(
                    "O'rnatish fayli topilmadi: " + resourceName);

            using (Stream output = new FileStream(destination, FileMode.Create,
                FileAccess.Write, FileShare.None))
            {
                input.CopyTo(output);
            }
        }
    }
}

internal sealed class SetupWindow : Form
{
    private readonly TextBox directoryBox;
    private readonly CheckBox desktopShortcut;
    private readonly Button installButton;

    internal SetupWindow(string defaultDirectory)
    {
        Text = AppSupport.DisplayName + " — o'rnatuvchi";
        Width = 570;
        Height = 360;
        MinimumSize = new Size(570, 360);
        MaximumSize = new Size(570, 360);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;

        using (Stream iconStream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("KoinotSetup.Logo.png"))
        {
            if (iconStream != null)
            {
                Image image;
                using (Image source = Image.FromStream(iconStream))
                    image = new Bitmap(source);

                PictureBox logo = new PictureBox
                {
                    Image = image,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Location = new Point(24, 20),
                    Size = new Size(76, 76)
                };
                Controls.Add(logo);
            }
        }

        Controls.Add(new Label
        {
            Text = AppSupport.DisplayName,
            Font = new Font(Font, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(116, 34)
        });
        Controls.Add(new Label
        {
            Text = "Sayyoralar va koinotni o'rganish ilovasini kompyuteringizga o'rnating.",
            AutoSize = false,
            Size = new Size(405, 44),
            Location = new Point(116, 62)
        });
        Controls.Add(new Label
        {
            Text = "O'rnatish joyi:",
            AutoSize = true,
            Location = new Point(24, 128)
        });

        directoryBox = new TextBox
        {
            Location = new Point(24, 153),
            Size = new Size(416, 25),
            Text = defaultDirectory
        };
        Controls.Add(directoryBox);

        Button browseButton = new Button
        {
            Text = "Ko'rib chiqish...",
            Location = new Point(448, 151),
            Size = new Size(100, 28)
        };
        browseButton.Click += Browse;
        Controls.Add(browseButton);

        desktopShortcut = new CheckBox
        {
            Text = "Ish stoliga yorliq yaratish",
            Checked = true,
            AutoSize = true,
            Location = new Point(24, 197)
        };
        Controls.Add(desktopShortcut);

        Controls.Add(new Label
        {
            Text = "WebView2 Runtime kerak bo'lsa, Microsoft'dan avtomatik o'rnatiladi (internet kerak).",
            AutoSize = false,
            Size = new Size(520, 34),
            Location = new Point(24, 224),
            ForeColor = SystemColors.GrayText
        });

        installButton = new Button
        {
            Text = "O'rnatish",
            Location = new Point(348, 282),
            Size = new Size(100, 34),
            DialogResult = DialogResult.None
        };
        installButton.Click += Install;
        Controls.Add(installButton);

        Button cancelButton = new Button
        {
            Text = "Bekor qilish",
            Location = new Point(458, 282),
            Size = new Size(90, 34),
            DialogResult = DialogResult.Cancel
        };
        Controls.Add(cancelButton);
        AcceptButton = installButton;
        CancelButton = cancelButton;
    }

    private void Browse(object sender, EventArgs e)
    {
        using (FolderBrowserDialog dialog = new FolderBrowserDialog())
        {
            dialog.Description = "Ilova o'rnatiladigan papkani tanlang.";
            dialog.ShowNewFolderButton = true;
            dialog.SelectedPath = directoryBox.Text;
            if (dialog.ShowDialog(this) == DialogResult.OK)
                directoryBox.Text = dialog.SelectedPath;
        }
    }

    private void Install(object sender, EventArgs e)
    {
        if (String.IsNullOrWhiteSpace(directoryBox.Text))
        {
            MessageBox.Show(this, "O'rnatish papkasini tanlang.",
                AppSupport.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        installButton.Enabled = false;
        try
        {
            KoinotSetup.Install(directoryBox.Text.Trim(),
                desktopShortcut.Checked, false, this);

            if (MessageBox.Show(this,
                "Ilova muvaffaqiyatli o'rnatildi. Hozir ishga tushirilsinmi?",
                AppSupport.DisplayName,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information) == DialogResult.Yes)
            {
                string executable = Path.Combine(
                    directoryBox.Text.Trim(), AppSupport.ExecutableName);
                Process.Start(new ProcessStartInfo
                {
                    FileName = executable,
                    WorkingDirectory = Path.GetDirectoryName(executable),
                    UseShellExecute = true
                });
            }

            Close();
        }
        catch (Exception exception)
        {
            installButton.Enabled = true;
            MessageBox.Show(this,
                "Ilovani o'rnatib bo'lmadi.\n\n" + exception.Message,
                AppSupport.DisplayName,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    internal sealed class RuntimeInstallWindow : Form
    {
        private readonly Process installer;
        private readonly Timer timer;

        internal RuntimeInstallWindow(Process installer)
        {
            this.installer = installer;
            Text = "WebView2 Runtime o'rnatilmoqda";
            Width = 445;
            Height = 145;
            MinimumSize = new Size(445, 145);
            MaximumSize = new Size(445, 145);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ControlBox = false;
            ShowInTaskbar = false;

            Controls.Add(new Label
            {
                Text = "Microsoft WebView2 Runtime yuklab olinib o'rnatilmoqda...",
                AutoSize = true,
                Location = new Point(20, 20)
            });
            Controls.Add(new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Location = new Point(20, 53),
                Size = new Size(389, 24)
            });

            timer = new Timer { Interval = 500 };
            timer.Tick += CheckInstaller;
            Shown += StartChecking;
            FormClosed += StopChecking;
        }

        private void StartChecking(object sender, EventArgs e)
        {
            timer.Start();
            CheckInstaller(sender, e);
        }

        private void CheckInstaller(object sender, EventArgs e)
        {
            if (!installer.HasExited)
                return;

            timer.Stop();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void StopChecking(object sender, FormClosedEventArgs e)
        {
            timer.Stop();
            timer.Dispose();
        }
    }
}
