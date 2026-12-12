using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PilotLookUp.UiPreview
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out Rect32 rect);

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect32
        {
            public int Left, Top, Right, Bottom;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            var outDir = args.Length > 0 ? args[0] : "shots";
            var dark = args.Length > 1 && args[1].Equals("dark", StringComparison.OrdinalIgnoreCase);
            var only = args.Length > 2 ? args[2] : null;
            Directory.CreateDirectory(outDir);

            // Цвета окон Pilot задаёт хост через ColorScheme: акцент Pilot-ICE и светлая (Jedi) или тёмная (Sith) тема.
            // Без этого тема отдаёт красный акцент по умолчанию.
            Ascon.Pilot.Theme.ColorScheme.ColorScheme.Initialize(System.Windows.Media.Color.FromRgb(0x6D, 0x43, 0x80),
                dark ? Ascon.Pilot.Themes.ThemeNames.Sith : Ascon.Pilot.Themes.ThemeNames.Jedi);
            var suffix = dark ? "-dark" : "";

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var failures = 0;
            app.DispatcherUnhandledException += (s, e) =>
            {
                Console.WriteLine("Необработанное исключение окна: " + e.Exception);
                e.Handled = true;
            };

            foreach (var scenario in Scenarios.All())
            {
                if (only != null && scenario.Name != only)
                    continue;
                try
                {
                    var window = scenario.Create();
                    window.WindowStartupLocation = WindowStartupLocation.Manual;
                    window.Left = 40;
                    window.Top = 40;
                    window.Show();
                    Pump(scenario.WaitMs);
                    scenario.Prepare?.Invoke(window);
                    Pump(400);

                    var png = Capture(window);
                    File.WriteAllBytes(Path.Combine(outDir, scenario.Name + suffix + ".png"), png);
                    Print(scenario.Name + suffix, png);
                    if (scenario.CloseAfter)
                        window.Close();
                    else
                        window.Hide();
                }
                catch (Exception ex)
                {
                    failures++;
                    Console.WriteLine($"##FAIL {scenario.Name}: {ex}");
                }
            }

            Console.WriteLine(failures == 0 ? "##DONE" : "##DONE with failures: " + failures);
            Console.Out.Flush();
            Environment.Exit(failures == 0 ? 0 : 1);
            return failures;
        }

        private static void Pump(int ms)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                frame.Continue = false;
            };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }

        /// <summary>Снимок окна вместе с рамкой и заголовком (PrintWindow); если не вышло - только содержимое через RenderTargetBitmap.</summary>
        private static byte[] Capture(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero && GetWindowRect(handle, out var rect) && rect.Right > rect.Left && rect.Bottom > rect.Top)
            {
                using (var bitmap = new Bitmap(rect.Right - rect.Left, rect.Bottom - rect.Top))
                {
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        var hdc = graphics.GetHdc();
                        try { PrintWindow(handle, hdc, 2); }
                        finally { graphics.ReleaseHdc(hdc); }
                    }
                    if (!IsBlank(bitmap))
                    {
                        using (var stream = new MemoryStream())
                        {
                            bitmap.Save(stream, ImageFormat.Png);
                            return stream.ToArray();
                        }
                    }
                }
            }

            var width = (int)Math.Max(1, window.ActualWidth);
            var height = (int)Math.Max(1, window.ActualHeight);
            var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            target.Render(window);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(target));
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        private static bool IsBlank(Bitmap bitmap)
        {
            var first = bitmap.GetPixel(0, 0);
            for (var y = 0; y < bitmap.Height; y += Math.Max(1, bitmap.Height / 24))
                for (var x = 0; x < bitmap.Width; x += Math.Max(1, bitmap.Width / 24))
                    if (bitmap.GetPixel(x, y) != first)
                        return false;
            return true;
        }

        private static void Print(string name, byte[] png)
        {
            var text = Convert.ToBase64String(png);
            Console.WriteLine($"##PNG-BEGIN {name} {png.Length}");
            for (var i = 0; i < text.Length; i += 120)
                Console.WriteLine(text.Substring(i, Math.Min(120, text.Length - i)));
            Console.WriteLine("##PNG-END");
        }
    }
}
