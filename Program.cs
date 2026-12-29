using System;
using System.Threading;
using System.Windows;

namespace GorgonProdigy {
    public static class Program {
        [STAThread]
        public static void Main() {
            bool first;
            using (var instance = new Mutex(true, @"Local\GorgonProdigy_1", out first)) {
                if (!first) {
                    MessageBox.Show("Gorgon Prodigy is already running. Restore it from the taskbar. The footer shows the shortcut for unlocking it.", "Gorgon Prodigy");
                    return;
                }
                try {
                    var app = new Application();
                    var settings = Settings.Read(Settings.FileName);
                    var tracker = new Overlay(settings, false);
                    app.Run(tracker.Start());
                } catch (Exception error) {
                    MessageBox.Show(error.GetBaseException().Message, "Gorgon Prodigy", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
