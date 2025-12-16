using GlobalInputTracker.UI;

namespace GlobalInputTracker
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            // Enable visual styles for modern Windows look
            ApplicationConfiguration.Initialize();

            // Enable high DPI support
            Application.SetHighDpiMode(HighDpiMode.SystemAware);

            // Run the main form
            Application.Run(new MainForm());
        }
    }
}