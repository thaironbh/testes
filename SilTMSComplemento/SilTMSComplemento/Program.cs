using System;
using System.Windows.Forms;

namespace SilTMSComplemento
{
    internal static class Program
    {
        private const string DevelopmentConnectionString =
            "0030002C0030002C00530041005000420044005F00440061007400650076002C0050004C006F006D0056004900490056";

        [STAThread]
        private static int Main(string[] args)
        {
            string connectionString = (args != null && args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
                ? args[0]
                : DevelopmentConnectionString;

            Logger.Info("Iniciando SilTMSComplemento (x64 / SAP B1 10.0 HANA Lightweight)...");
            using (var engine = new AddonEngine())
            {
                try
                {
                    engine.Start(connectionString);
                    Application.Run();
                    return 0;
                }
                catch (Exception ex)
                {
                    Logger.Error("Erro fatal na inicialização do SilTMSComplemento.", ex);
                    return 1;
                }
            }
        }
    }
}