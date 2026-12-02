namespace MilleMiettes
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
            ApplicationConfiguration.Initialize();
            Backoffice backoffice;
            try
            {
                backoffice = new Backoffice();
            }
            catch (InvalidDataException ex)
            {
                MessageBox.Show(ex.Message, "Erreur de démarrage", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Application.Run(backoffice);
        }
    }
}