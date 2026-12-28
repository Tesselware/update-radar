using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;

namespace Tesselware.UpdateRadar.Bootstrapper;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var installPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "Tesselware Labs",
            "Tesselware Update Radar");

        var answer = MessageBox.Show(
            $"Установить Tesselware Update Radar 0.3.0 в:\n\n{installPath}",
            "Tesselware Labs",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Information);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(installPath);
            var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("tesselware-update-radar-payload.zip")
                ?? throw new InvalidOperationException("Installer payload is missing.");
            var temporaryZip = Path.Combine(Path.GetTempPath(), $"tesselware-update-radar-{Guid.NewGuid():N}.zip");
            using (payload)
            using (var destination = File.Create(temporaryZip))
            {
                payload.CopyTo(destination);
            }

            ZipFile.ExtractToDirectory(temporaryZip, installPath, overwriteFiles: true);
            File.Delete(temporaryZip);
            var executable = Path.Combine(installPath, "Tesselware.UpdateRadar.exe");
            MessageBox.Show("Установка завершена.", "Tesselware Labs", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (File.Exists(executable))
            {
                Process.Start(new ProcessStartInfo(executable) { UseShellExecute = true });
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Не удалось завершить установку.\n\n{exception.Message}", "Tesselware Labs", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
