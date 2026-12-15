using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

[assembly: AssemblyTitle("LEGO Racers VR Launcher")]
[assembly: AssemblyProduct("LEGO Racers VR for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace RacersVR
{
    internal static class Game
    {
        internal const string Releases = "https://github.com/RyanCraighead/lego-racers-vr/releases";
        static readonly string Bin = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin");
        static readonly string[] Files = {
            "LEGORacers.exe", "GolDP.dll", "SDL3.dll", "msvcp140.dll", "vcruntime140.dll", "vcruntime140_1.dll"
        };

        internal static string MissingFile()
        {
            return Files.FirstOrDefault(name => !File.Exists(Path.Combine(Bin, name)));
        }

        internal static string DetectFolder()
        {
            string[] paths = {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Game"),
                AppDomain.CurrentDomain.BaseDirectory,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "LEGO Media", "LEGO Racers"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "LEGO Racers"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LEGO Media", "LEGO Racers"),
                @"C:\Games\LEGO Racers", @"C:\LEGO Racers"
            };
            return paths.FirstOrDefault(path => CheckFolder(path) == null) ?? "";
        }

        // Use the same LJAM signature as GolFileSource. The port skips intro movies.
        internal static string CheckFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return "Choose the folder where you installed the original LEGO Racers (1999) on PC.";
            try
            {
                if (!Path.IsPathRooted(path) || !Directory.Exists(path))
                    return "Folder not found. Browse to your installed PC game or reconnect the drive.";
                string jam = Path.Combine(path, "LEGO.JAM");
                if (!File.Exists(jam))
                    return "LEGO.JAM is missing. Choose the installed game folder, not the CD or the mod.";
                using (var file = new BinaryReader(File.OpenRead(jam)))
                {
                    if (file.BaseStream.Length < 44 || new string(file.ReadChars(4)) != "LJAM")
                        return "LEGO.JAM looks damaged. Restore the original file from your PC installation.";
                }
                if (!Directory.EnumerateFiles(path, "*.tun").Any(file => new FileInfo(file).Length > 16))
                    return "Music files are missing. Select the full game folder with LEGO.JAM and the .TUN files.";
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                return "Can't read this folder. Check its location and permissions, then try again.";
            }
        }

        internal static bool Number(string input, out decimal value)
        {
            return decimal.TryParse(input.Trim().Replace(',', '.'),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
        }

        internal static ProcessStartInfo StartInfo(string folder, bool vr, decimal scale, decimal height)
        {
            // Use a Unicode working directory. The port's Windows --path parser uses narrow _chdir.
            // Only fixed flags and validated numbers are arguments, never user-supplied path text.
            string args = "--renderer opengl3 --path . -novideo -window";
            if (vr)
                args += string.Format(CultureInfo.InvariantCulture,
                    " --openxr --vr-world-scale {0} --vr-seated-height {1}", scale, height);
            return new ProcessStartInfo(Path.Combine(Bin, "LEGORacers.exe"), args) {
                WorkingDirectory = folder, UseShellExecute = false
            };
        }
    }
}
