using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.E2E.Tests.Framework;

public abstract class E2EDatabaseTestSuiteBase : IAsyncLifetime
{
    private const string InitFolderName = "$Init";

    private Exception? _connectionError;
    private bool _isCurrentTestSkipped;

    protected virtual TimeSpan ConnectionTimeout => TimeSpan.FromSeconds(45);

    protected virtual TimeSpan ConnectionRetryInterval => TimeSpan.FromSeconds(2);

    protected abstract IDbConnection CreateConnection();

    protected abstract SqlBuilder ConfigureBuilder(SqlInterpolOptions? options);

    protected abstract SqlDialectKind Dialect { get; }

    public IDbConnection? Connection { get; private set; }

    public abstract void ResetDatabase();

    public virtual async Task InitializeAsync()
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

    public virtual Task DisposeAsync()
    {
        Connection?.Dispose();
        return Task.CompletedTask;
    }

    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
    {
        SqlTestCase.CurrentConnection.Value = _isCurrentTestSkipped ? null : Connection;
        return ConfigureBuilder(options);
    }

    /// <summary>
    /// Resets the target database and applies <c>$Init</c> plus test-specific seed scripts.
    /// Multi-file directories execute in case-insensitive ordinal filename order
    /// (prefix files numerically such as <c>001_CreateTable.sql</c>, <c>002_InsertData.sql</c>).
    /// </summary>
    /// <param name="suiteFolder">The suite folder name under <c>Dialects/{Dialect}/</c>.</param>
    /// <param name="seed">The mandatory seed configuration or explicit <see cref="SqlTestDbSeed.Skip"/> opt-out.</param>
    public void PrepareTest(string suiteFolder, SqlTestDbSeed seed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suiteFolder);
        ArgumentNullException.ThrowIfNull(seed);

        if (seed.Kind == SqlSeedKind.Skip)
        {
            _isCurrentTestSkipped = true;
            SqlTestCase.CurrentConnection.Value = null;
            return;
        }

        _isCurrentTestSkipped = false;

        EnsureConnectionOpen();

        SqlTestCase.CurrentConnection.Value = Connection;

        // 1. Wipe database via dialect-specific reset
        ResetDatabase();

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

        if (seed.Kind == SqlSeedKind.None || string.IsNullOrWhiteSpace(seed.Value))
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

    private void EnsureConnectionOpen()
    {
        if (Connection is null)
        {
            throw new InvalidOperationException(
                $"E2E connection for '{Dialect}' is not open. Root cause: {_connectionError?.Message}",
                _connectionError);
        }

        if (Connection.State == ConnectionState.Open)
            return;

        try
        {
            if (Connection.State != ConnectionState.Closed)
            {
                Connection.Close();
            }

            Connection.Open();
        }
        catch
        {
            Connection.Dispose();
            Connection = null;

            var replacement = CreateConnection();
            try
            {
                replacement.Open();
                Connection = replacement;
            }
            catch (Exception reopenEx)
            {
                replacement.Dispose();
                _connectionError = reopenEx;
                throw new InvalidOperationException(
                    $"Failed to reopen E2E connection for '{Dialect}': {reopenEx.Message}",
                    reopenEx);
            }
        }
    }

    /// <summary>
    /// Throws a <see cref="NotImplementedException"/> when a test method in an E2E suite
    /// has no configured seed or explicit <see cref="SqlTestDbSeed.Skip"/> opt-out.
    /// </summary>
    [DoesNotReturn]
    public (SqlTestDbSeed Seed, SqlTestDbData? ExpectedData) Unmapped(
        string testName,
        [CallerFilePath] string callerFilePath = "")
    {
        var suiteName = Path.GetFileNameWithoutExtension(callerFilePath);
        throw new NotImplementedException(
            $"No E2E configuration defined for '{testName}' in {suiteName}. " +
            $"Add a seed/assertion mapping or opt out explicitly with {nameof(SqlTestDbSeed)}.{nameof(SqlTestDbSeed.Skip)}().");
    }

    /// <summary>
    /// Executes all <c>.sql</c> files in <paramref name="directoryPath"/> ordered by filename
    /// (<see cref="StringComparer.OrdinalIgnoreCase"/>). Use numeric prefixes
    /// (<c>001_Schema.sql</c>, <c>002_Seed.sql</c>) to guarantee execution order.
    /// </summary>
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