using DbUp;
using DbUp.Engine;
using DbUp.Helpers;
using Microsoft.Data.SqlClient;

namespace MaintenanceApi.Data;

public static class DatabaseInitializer
{
    private const string ProceduresFolder = ".Data.Sql.Procedures.";
    private const int MaxConnectionAttempts = 30;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    public static void ApplyScripts(string connectionString, ILogger logger)
    {
        WaitForSqlServer(connectionString, logger);

        EnsureDatabase.For.SqlDatabase(connectionString);

        var schemaUpgrader = DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DatabaseInitializer).Assembly,
                name => name.EndsWith(".sql") && !name.Contains(ProceduresFolder))
            .WithTransactionPerScript()
            .LogToConsole()
            .Build();

        var proceduresUpgrader = DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DatabaseInitializer).Assembly,
                name => name.Contains(ProceduresFolder))
            .JournalTo(new NullJournal())
            .WithTransactionPerScript()
            .LogToConsole()
            .Build();

        EnsureSuccess(schemaUpgrader.PerformUpgrade());
        EnsureSuccess(proceduresUpgrader.PerformUpgrade());
    }

    private static void WaitForSqlServer(string connectionString, ILogger logger)
    {
        var masterConnectionString = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master"
        }.ConnectionString;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var connection = new SqlConnection(masterConnectionString);
                connection.Open();
                return;
            }
            catch (SqlException) when (attempt < MaxConnectionAttempts)
            {
                logger.LogWarning("SQL Server aún no responde (intento {Attempt} de {MaxAttempts}). Reintentando en {Delay} s.",
                    attempt, MaxConnectionAttempts, RetryDelay.TotalSeconds);
                Thread.Sleep(RetryDelay);
            }
        }
    }

    private static void EnsureSuccess(DatabaseUpgradeResult result)
    {
        if (!result.Successful)
        {
            throw new InvalidOperationException("No se pudieron aplicar los scripts de base de datos.", result.Error);
        }
    }
}
