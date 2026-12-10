using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Forms;

internal static class BetaUpdate {
    [DllImport("msdelta.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ApplyDeltaW(long flags, string source, string delta, string result);

    private static string Text(string russian, string english) {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? russian : english;
    }

    private static string Hash(string path) {
        using (var stream = File.OpenRead(path))
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }

    [STAThread]
    private static int Main(string[] args) {
        Application.EnableVisualStyles();
        bool quiet = args.Length == 2 && args[0] == "--apply";
        try {
            string path = quiet ? Path.GetFullPath(args[1]) :
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MacroPadStudio.exe");
            if (!quiet && !File.Exists(path)) {
                using (var dialog = new OpenFileDialog {
                    Title = Text("Выберите MacroPadStudio.exe из Beta 7", "Choose MacroPadStudio.exe from Beta 7"),
                    FileName = "MacroPadStudio.exe", Filter = "MacroPad Studio|MacroPadStudio.exe" }) {
                    if (dialog.ShowDialog() != DialogResult.OK) return 1;
                    path = dialog.FileName;
                }
            }
            string result = Update(path);
            if (!quiet) MessageBox.Show(result, "MacroPad Studio Beta 8", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        } catch (Exception error) {
            if (!quiet) MessageBox.Show(error.Message, "MacroPad Studio Beta 8", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 2;
        }
    }

    private static string Update(string path) {
        string current = Hash(path);
        if (current == UpdateHashes.Target)
            return Text("Beta 8 уже установлена.", "Beta 8 is already installed.");
        if (current != UpdateHashes.Source)
            throw new InvalidDataException(Text("Выберите MacroPadStudio.exe из официальной портативной Beta 7.",
                "Choose MacroPadStudio.exe from the official portable Beta 7 release."));
        string folder = Path.GetDirectoryName(path);
        string temporary = Path.Combine(folder, ".macropad-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporary);
        string delta = Path.Combine(temporary, "update.delta");
        string next = Path.Combine(temporary, "MacroPadStudio.exe");
        try {
            using (var resource = typeof(BetaUpdate).Assembly.GetManifestResourceStream("Studio.Update"))
            using (var file = new FileStream(delta, FileMode.CreateNew, FileAccess.Write))
                resource.CopyTo(file);
            if (!ApplyDeltaW(0, path, delta, next)) throw new Win32Exception(Marshal.GetLastWin32Error());
            if (Hash(next) != UpdateHashes.Target)
                throw new InvalidDataException(Text("Проверка обновления не прошла.", "Update verification failed."));
            // The backup belongs to this update and never overwrites a previous backup.
            string backup = Path.Combine(folder, "MacroPadStudio.beta7-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".bak");
            try {
                if (Hash(path) != UpdateHashes.Source)
                    throw new IOException(Text("Файл изменился во время проверки.", "The selected file changed during verification."));
                File.Replace(next, path, backup);
            } catch (IOException error) {
                throw new IOException(Text("Закройте Studio через меню «Выход» и повторите обновление. ",
                    "Exit Studio from its menu and run the update again. ") + error.Message, error);
            }
            return Text("Обновление завершено. Запустите MacroPadStudio.exe. Копия Beta 7 сохранена рядом.",
                "Update complete. Open MacroPadStudio.exe. A copy of Beta 7 is in the same folder.");
        } finally {
            if (File.Exists(delta)) File.Delete(delta);
            if (File.Exists(next)) File.Delete(next);
            Directory.Delete(temporary);
        }
    }
}
