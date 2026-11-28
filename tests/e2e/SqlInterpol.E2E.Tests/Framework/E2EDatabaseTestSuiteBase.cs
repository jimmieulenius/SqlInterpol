using System.Data;
using System.Data.Common;
using System.Diagnostics;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.E2E.Tests.Framework;

public abstract class E2EDatabaseTestSuiteBase : IAsyncLifetime
{
    private const string InitFolderName = "$Init";

    private Exception? _connectionError;

    protected virtual TimeSpan ConnectionTimeout => TimeSpan.FromSeconds(45);

    protected virtual TimeSpan ConnectionRetryInterval => TimeSpan.FromSeconds(2);

    protected abstract IDbConnection CreateConnection();

    protected abstract SqlBuilder ConfigureBuilder(SqlInterpolOptions? options);

    protected abstract SqlDialectKind Dialect { get; }

    public IDbConnection? Connection { get; private set; }

    public abstract Task ResetDatabaseAsync();

    public async Task InitializeAsync()
    {
        var stopwatch = Stopwatch.StartNew();

        while (true)
        {
            IDbConnection? candidate = null;
            try
            {
                candidate = CreateConnection();

                if (candidate is DbConnection dbConnection)
                {
                    await dbConnection.OpenAsync();
                }
                else
                {
                    candidate.Open();
                }

                Connection = candidate;
                _connectionError = null;
                return;
            }
            catch (Exception ex)
            {
                candidate?.Dispose();
                _connectionError = ex;
                Connection = null;

                if (stopwatch.Elapsed >= ConnectionTimeout)
                {
                    return;
                }

                await Task.Delay(ConnectionRetryInterval);
            }
        }
    }

    public Task DisposeAsync()
    {
        Connection?.Dispose();
        return Task.CompletedTask;
    }

    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
    {
        SqlTestCase.CurrentConnection.Value = Connection;
        return ConfigureBuilder(options);
    }

    public void PrepareTest(string suiteFolder, SqlTestDbSeed? seed = null)
    {
        if (Connection is null)
        {
            throw new InvalidOperationException(
                $"E2E connection for '{Dialect}' is not open. Root cause: {_connectionError?.Message}",
                _connectionError);
        }

        SqlTestCase.CurrentConnection.Value = Connection;

        // 1. Wipe database via dialect-specific reset
        ResetDatabaseAsync().GetAwaiter().GetResult();

        var scriptsRoot = Path.Combine(
            AppContext.BaseDirectory,
            "Dialects",
            Dialect.Value,
            suiteFolder,
            "Db",
            "Scripts");

        // 2. Always run $Init scripts first if present
        if (Directory.Exists(scriptsRoot))
        {
            ExecuteDirectory(Path.Combine(scriptsRoot, InitFolderName));
        }

        if (seed is null || string.IsNullOrWhiteSpace(seed.Value))
            return;

        // 3. Run inline SQL or resolve folder/file path
        if (seed.Kind == SqlSeedKind.Inline)
        {
            ExecuteSql(seed.Value);
            return;
        }

        var targetPath = Path.Combine(scriptsRoot, seed.Value);

        if (Directory.Exists(targetPath))
        {
            ExecuteDirectory(targetPath);
        }
        else if (File.Exists(targetPath))
        {
            ExecuteFile(targetPath);
        }
        else if (File.Exists($"{targetPath}.sql"))
        {
            ExecuteFile($"{targetPath}.sql");
        }
        else
        {
            throw new FileNotFoundException($"E2E seed path not found: {targetPath}");
        }
    }

    private void ExecuteDirectory(string directoryPath)
    {
        if (!Directory.Exists(directoryPath)) return;

        var files = Directory
            .GetFiles(directoryPath, "*.sql", SearchOption.TopDirectoryOnly)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            ExecuteFile(file);
        }
    }

    private void ExecuteFile(string filePath)
    {
        var sql = File.ReadAllText(filePath);
        ExecuteSql(sql);
    }

    protected virtual void ExecuteSql(string sql)
    {
        if (Connection is null || string.IsNullOrWhiteSpace(sql)) return;

        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}