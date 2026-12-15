using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Windows.Forms;

internal static class AppSupport
{
    internal const string DisplayName = "Koinot laboratoriyasi";
    internal const string ExecutableName = "Koinot laboratoriyasi.exe";
    internal const string ProductDirectoryName = "KoinotLaboratoriyasi";

    private const string UninstallRegistryPath =
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\KoinotLaboratoriyasi";
    private const string WebViewRuntimeClientKey =
        @"SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";

    internal static string InstallDirectory
    {
        get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar); }
    }

    internal static string LocalDataDirectory
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                ProductDirectoryName);
        }
    }

    internal static string ContentDirectory
    {
        get { return Path.Combine(LocalDataDirectory, "Content"); }
    }

    internal static string WebViewDataDirectory
    {
        get { return Path.Combine(LocalDataDirectory, "WebView2"); }
    }

    internal static string DefaultInstallDirectory
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                ProductDirectoryName);
        }
    }

    internal static void PrepareContent()
    {
        Directory.CreateDirectory(ContentDirectory);
        ExtractResource("KoinotContent.html", "Koinot laboratoriyasi.html");
        ExtractResource("KoinotContent.three.min.js", "three.min.js");
        ExtractResource("KoinotContent.logo.png", "logo.png");
    }

    private static void ExtractResource(string resourceName, string fileName)
    {
        using (Stream input = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream(resourceName))
        {
            if (input == null)
                throw new InvalidOperationException("Ilova fayli topilmadi: " + resourceName);

            using (Stream output = new FileStream(
                Path.Combine(ContentDirectory, fileName),
                FileMode.Create,
                FileAccess.Write,
                FileShare.None))
            {
                input.CopyTo(output);
            }
        }
    }

    internal static bool HasWebViewRuntime()
    {
        RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32 };
        foreach (RegistryView view in views)
        {
            using (RegistryKey machine = RegistryKey.OpenBaseKey(
                RegistryHive.LocalMachine, view))
            using (RegistryKey clients = machine.OpenSubKey(
                WebViewRuntimeClientKey))
            {
                if (ContainsWebViewRuntime(clients))
                    return true;
            }

            using (RegistryKey user = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view))
            using (RegistryKey clients = user.OpenSubKey(
                WebViewRuntimeClientKey))
            {
                if (ContainsWebViewRuntime(clients))
                    return true;
            }
        }

        string[] runtimeDirectories =
        {
            Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFilesX86),
                "Microsoft", "EdgeWebView", "Application"),
            Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFiles),
                "Microsoft", "EdgeWebView", "Application"),
            Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "EdgeWebView", "Application")
        };

        foreach (string runtimeDirectory in runtimeDirectories)
        {
            if (Directory.Exists(runtimeDirectory))
            {
                foreach (string versionDirectory in Directory.GetDirectories(runtimeDirectory))
                {
                    if (File.Exists(Path.Combine(versionDirectory, "msedgewebview2.exe")))
                        return true;
                }
            }
        }

        return false;
    }

    private static bool ContainsWebViewRuntime(RegistryKey clients)
    {
        if (clients == null)
            return false;

        object value = clients.GetValue("pv");
        Version version;
        return value != null && Version.TryParse(value.ToString(), out version) &&
            version > new Version(0, 0, 0, 0);
    }

    internal static void RegisterInstallation(string directory)
    {
        string executablePath = Path.Combine(directory, ExecutableName);
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallRegistryPath))
        {
            key.SetValue("DisplayName", DisplayName);
            key.SetValue("DisplayVersion", "1.0.0");
            key.SetValue("Publisher", "Koinot laboratoriyasi");
            key.SetValue("InstallLocation", directory);
            key.SetValue("DisplayIcon", executablePath);
            key.SetValue("UninstallString", "\"" + executablePath + "\" --uninstall");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    internal static void CreateShortcut(string shortcutPath, string targetPath)
    {
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null)
            throw new InvalidOperationException("Windows yorliqlarini yaratib bo'lmadi.");

        object shell = Activator.CreateInstance(shellType);
        object shortcut = null;
        try
        {
            shortcut = shellType.InvokeMember("CreateShortcut",
                System.Reflection.BindingFlags.InvokeMethod, null, shell,
                new object[] { shortcutPath });
            Type shortcutType = shortcut.GetType();
            shortcutType.InvokeMember("TargetPath",
                System.Reflection.BindingFlags.SetProperty, null, shortcut,
                new object[] { targetPath });
            shortcutType.InvokeMember("WorkingDirectory",
                System.Reflection.BindingFlags.SetProperty, null, shortcut,
                new object[] { Path.GetDirectoryName(targetPath) });
            shortcutType.InvokeMember("IconLocation",
                System.Reflection.BindingFlags.SetProperty, null, shortcut,
                new object[] { targetPath + ",0" });
            shortcutType.InvokeMember("Description",
                System.Reflection.BindingFlags.SetProperty, null, shortcut,
                new object[] { DisplayName });
            shortcutType.InvokeMember("Save",
                System.Reflection.BindingFlags.InvokeMethod, null, shortcut, null);
        }
        finally
        {
            if (shortcut != null && Marshal.IsComObject(shortcut))
                Marshal.FinalReleaseComObject(shortcut);
            if (shell != null && Marshal.IsComObject(shell))
                Marshal.FinalReleaseComObject(shell);
        }
    }

    internal static void Uninstall()
    {
        if (MessageBox.Show(
            DisplayName + " va uning foydalanuvchi ma'lumotlarini o'chirib tashlaysizmi?",
            DisplayName + "ni o'chirish",
            System.Windows.Forms.MessageBoxButtons.YesNo,
            System.Windows.Forms.MessageBoxIcon.Question) !=
            System.Windows.Forms.DialogResult.Yes)
            return;

        string startMenuDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs");
        string desktopShortcut = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            DisplayName + ".lnk");
        string startMenuShortcut = Path.Combine(
            startMenuDirectory, DisplayName + ".lnk");

        File.Delete(desktopShortcut);
        File.Delete(startMenuShortcut);

        using (RegistryKey uninstallKey =
            Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall", true))
        {
            if (uninstallKey != null)
                uninstallKey.DeleteSubKeyTree("KoinotLaboratoriyasi", false);
        }

        string scriptPath = Path.Combine(Path.GetTempPath(),
            "KoinotUninstall-" + Guid.NewGuid().ToString("N") + ".cmd");
        string installDirectory = InstallDirectory;
        string localDataDirectory = LocalDataDirectory;
        File.WriteAllText(scriptPath,
            "@echo off\r\n" +
            "ping 127.0.0.1 -n 3 > nul\r\n" +
            "rmdir /s /q \"" + installDirectory + "\"\r\n" +
            "rmdir /s /q \"" + localDataDirectory + "\"\r\n" +
            "del /q \"%~f0\"\r\n");

        Process.Start(new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("ComSpec"),
            Arguments = "/c start \"\" /b \"" + scriptPath + "\"",
            CreateNoWindow = true,
            UseShellExecute = false,
            WindowStyle = ProcessWindowStyle.Hidden
        });
    }
}
