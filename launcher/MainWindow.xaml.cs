using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace RacersVR
{
    public partial class MainWindow : Window
    {
        static readonly string Settings = Path.Combine(
            Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Craighead Labs", "Racers VR", "launcher.txt");

        bool ready;
        bool running;
        decimal scale, height;
        string FolderPath => Folder.Text.Trim().Trim('"');

        [STAThread]
        public static void Main()
        {
            var app = new Application();
            app.Run(new MainWindow());
        }

        public MainWindow()
        {
            InitializeComponent();
            Width = Math.Min(Width, SystemParameters.WorkArea.Width);
            Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        }

        void Ready(object sender, RoutedEventArgs e)
        {
            try
            {
                if (File.Exists(Settings))
                {
                    var saved = File.ReadAllLines(Settings);
                    if (saved.Length == 3)
                    {
                        Folder.Text = saved[0];
                        Scale.Text = saved[1];
                        Seat.Text = saved[2];
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            if (FolderPath.Length == 0)
                Folder.Text = Game.DetectFolder();
            ready = true;
            Validate();
            if (VR.IsEnabled) VR.Focus();
            else Browse.Focus();
        }

        void StatusMessage(string message, Brush colour)
        {
            Status.Foreground = colour;
            Status.Text = message;
        }

        void Changed(object sender, RoutedEventArgs e)
        {
            if (ready) Validate();
        }

        void Validate()
        {
            VR.IsEnabled = Desktop.IsEnabled = false;
            if (running)
            {
                StatusMessage("Game running. You can close this launcher without ending the game.", Brushes.LightSkyBlue);
                return;
            }
            string missing = Game.MissingFile();
            if (missing != null)
            {
                StatusMessage("Missing bin\\" + missing + ". Extract the entire PC VR ZIP again into a new folder.", Brushes.Gold);
                return;
            }
            string error = Game.CheckFolder(FolderPath);
            if (error != null)
            {
                StatusMessage(error, FolderPath.Length == 0 ? Brushes.LightSkyBlue : Brushes.Gold);
                return;
            }
            Desktop.IsEnabled = true;
            if (!Game.Number(Scale.Text, out scale) || scale <= 0 || scale > 1000)
                StatusMessage("World scale must be greater than 0 and at most 1000. The default is 10.", Brushes.Gold);
            else if (!Game.Number(Seat.Text, out height) || height < -3 || height > 3)
                StatusMessage("Seat height must be between -3 and 3 metres. The default is 0.", Brushes.Gold);
            else
            {
                StatusMessage("✓  Game files found", Brushes.LightGreen);
                VR.IsEnabled = true;
            }
        }

        void BrowseClick(object sender, RoutedEventArgs e)
        {
            using (var picker = new Forms.FolderBrowserDialog {
                Description = "Select your installed LEGO Racers (1999) PC game folder",
                ShowNewFolderButton = false,
                SelectedPath = Directory.Exists(FolderPath) ? FolderPath : ""
            })
            {
                if (picker.ShowDialog() == Forms.DialogResult.OK)
                {
                    Folder.Text = picker.SelectedPath;
                    Validate();
                    if (VR.IsEnabled) VR.Focus();
                }
            }
        }

        void DragFolder(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        void DropFolder(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length == 1)
                Folder.Text = File.Exists(paths[0]) ? Path.GetDirectoryName(paths[0]) : paths[0];
            e.Handled = true;
        }

        void ResetClick(object sender, RoutedEventArgs e)
        {
            Scale.Text = "10";
            Seat.Text = "0";
            Validate();
        }

        void Save()
        {
            if (!Desktop.IsEnabled) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Settings));
                File.WriteAllLines(Settings, new[] { FolderPath, VR.IsEnabled ? Scale.Text : "10", VR.IsEnabled ? Seat.Text : "0" });
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Could not save launcher preferences. You can still play.", Title);
            }
        }

        void ClosingWindow(object sender, CancelEventArgs e) => Save();
        void DesktopClick(object sender, RoutedEventArgs e) => Launch(false);
        void VrClick(object sender, RoutedEventArgs e) => Launch(true);

        async void Launch(bool vr)
        {
            Validate();
            if (!(vr ? VR : Desktop).IsEnabled) return;
            Save();
            running = true;
            Folder.IsEnabled = Browse.IsEnabled = Scale.IsEnabled = Seat.IsEnabled = Reset.IsEnabled = false;
            Validate();
            try
            {
                using (var game = Process.Start(Game.StartInfo(FolderPath, vr, scale, height)))
                {
                    await System.Threading.Tasks.Task.Run(() => game.WaitForExit());
                    running = false;
                    Validate();
                    if (game.ExitCode != 0)
                        StatusMessage("Game exited with code " + game.ExitCode + ". Check the installed files and graphics driver.", Brushes.Gold);
                }
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException || ex is IOException)
            {
                running = false;
                Validate();
                StatusMessage("Couldn't start the game. " + ex.Message, Brushes.Gold);
            }
            finally
            {
                Folder.IsEnabled = Browse.IsEnabled = Scale.IsEnabled = Seat.IsEnabled = Reset.IsEnabled = true;
            }
        }

        void ReleasesClick(object sender, RoutedEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo(Game.Releases) { UseShellExecute = true }); }
            catch (Win32Exception) { StatusMessage(Game.Releases, Brushes.LightSkyBlue); }
        }
    }
}
