using System;
using System.Windows;
using TiaUnifiedFaceplateExporter.Infrastructure;

namespace TiaUnifiedFaceplateExporter
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                // Must be called before any TIA Portal types are resolved!
                SiemensAssemblyResolver.Register();
                
                var app = new Application();
                var mainWindow = new MainWindow();
                app.Run(mainWindow);
                return 0;
            }
            catch (Exception exception)
            {
                MessageBox.Show("Fatal error: " + exception.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }
}
