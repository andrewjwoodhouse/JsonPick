namespace JSONhelper
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            var cliResult = CliRunner.Run(args);
            if (!cliResult.ShouldLaunchGui)
            {
                return cliResult.ExitCode;
            }

            ApplicationConfiguration.Initialize();
            var mainForm = new Form1();
            if (!string.IsNullOrEmpty(cliResult.InitialJson) || !string.IsNullOrEmpty(cliResult.InitialFileName))
            {
                mainForm.LoadInitialInput(cliResult.InitialJson, cliResult.InitialFileName);
            }
            Application.Run(mainForm);
            return 0;
        }
    }
}