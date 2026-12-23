using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.E2E.Tests.Shared;

/// <summary>
/// Base fixture for live end-to-end (E2E) database test collections, managing connection lifecycle,
/// per-test database resets, seed script execution, and optional post-execution verification queries.
/// </summary>
public abstract class SqlFixtureBase : IAsyncLifetime
{
    private const string InitFolderName = "$Init";

    private Exception? _connectionError;
    private bool _isCurrentTestSkipped;

    protected virtual TimeSpan ConnectionTimeout => TimeSpan.FromSeconds(45);

    protected virtual TimeSpan ConnectionRetryInterval => TimeSpan.FromSeconds(2);

    protected abstract IDbConnection CreateConnection();

    protected abstract SqlBuilder ConfigureBuilder(SqlInterpolOptions? options);

    protected abstract SqlDialectKind Dialect { get; }

    /// <summary>
    /// Gets the active live database connection for the fixture, or <see langword="null"/> if initialization failed.
    /// </summary>
    public IDbConnection? Connection { get; private set; }

    /// <summary>
    /// Resets the target database to a clean state before executing seed scripts for the next test case.
    /// </summary>
    public abstract void ResetDatabase();

    /// <summary>
    /// Executes a dialect-native DDL/seed script directly using the fixture's script executor.
    /// </summary>
    public void ExecuteSetupSql(string sql)
    {
        EnsureConnectionOpen();
        ExecuteSql(sql);
    }

    /// <summary>
    /// Opens and verifies the live database connection, retrying until <see cref="ConnectionTimeout"/> elapses.
    /// </summary>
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

    /// <summary>
    /// Disposes the live database connection when the xUnit test collection completes.
    /// </summary>
    public virtual Task DisposeAsync()
    {
        Connection?.Dispose();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates a dialect-configured <see cref="SqlBuilder"/> and binds the active E2E connection
    /// to <see cref="SqlTestCase.CurrentConnection"/> unless the current test was explicitly skipped.
    /// </summary>
    /// <param name="options">Optional builder configuration overrides.</param>
    /// <returns>A configured <see cref="SqlBuilder"/> instance.</returns>
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
    {
        SqlTestCase.CurrentConnection.Value = _isCurrentTestSkipped ? null : Connection;
        return ConfigureBuilder(options);
    }

    /// <summary>
    /// Resets the target database, applies <c>$Init</c> plus the configured seed script,
    /// binds <see cref="SqlTestE2EConfig.ExpectedData"/> to <paramref name="testCase"/>,
    /// and loads any optional verification query into <see cref="SqlTestCase.CurrentVerifySql"/>.
    /// Multi-file seed directories execute in case-insensitive ordinal filename order
    /// (prefix files numerically such as <c>001_CreateTable.sql</c>, <c>002_InsertData.sql</c>).
    /// </summary>
    /// <param name="suiteFolder">The suite folder name under <c>Dialects/{Dialect}/</c>.</param>
    /// <param name="config">The E2E execution, expected data, and optional verification configuration.</param>
    /// <param name="testCase">The active <see cref="SqlTestCase"/> instance to bind expected data onto.</param>
    public void PrepareTest(string suiteFolder, SqlTestE2EConfig config, SqlTestCase testCase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(suiteFolder);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(testCase);

        SqlTestCase.CurrentVerifySql.Value = null;

        if (config.Seed.Kind == SqlScriptExecuteKind.Skip || testCase.ExpectedExceptionType is not null)
        {
            _isCurrentTestSkipped = true;
            SqlTestCase.CurrentConnection.Value = null;
            testCase.ExpectedData = null;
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

        // 3. Run test-specific seed script or inline SQL
        ExecuteTarget(scriptsRoot, config.Seed);

        // 4. Bind expected data and optional post-execution verification query
        testCase.ExpectedData = config.ExpectedData;
        SqlTestCase.CurrentVerifySql.Value = ResolveVerifySql(scriptsRoot, config.Verify);
    }

    /// <summary>
    /// Throws a <see cref="NotImplementedException"/> when a test method in an E2E suite
    /// has no configured <see cref="SqlTestE2EConfig"/> mapping or explicit <see cref="SqlTestE2EConfig.Skip"/> opt-out.
    /// </summary>
    /// <param name="testName">The unmapped test method name.</param>
    /// <param name="callerFilePath">Automatically populated by the compiler with the calling suite file path.</param>
    [DoesNotReturn]
    public SqlTestE2EConfig Unmapped(
        string testName,
        [CallerFilePath] string callerFilePath = "")
    {
        var suiteName = Path.GetFileNameWithoutExtension(callerFilePath);
        throw new NotImplementedException(
            $"No E2E configuration defined for '{testName}' in {suiteName}. " +
            $"Add a {nameof(SqlTestE2EConfig)} mapping or opt out explicitly with {nameof(SqlTestE2EConfig)}.{nameof(SqlTestE2EConfig.Skip)}().");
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

    private void ExecuteTarget(string scriptsRoot, SqlScriptExecute target)
    {
        if (target.Kind == SqlScriptExecuteKind.None || string.IsNullOrWhiteSpace(target.Value))
            return;

        if (target.Kind == SqlScriptExecuteKind.Inline)
        {
            ExecuteSql(target.Value);
            return;
        }

        var targetPath = Path.Combine(scriptsRoot, target.Value);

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

    private static string? ResolveVerifySql(string scriptsRoot, SqlScriptExecute? verify)
    {
        if (verify is null || verify.Kind is SqlScriptExecuteKind.None or SqlScriptExecuteKind.Skip)
            return null;

        if (verify.Kind == SqlScriptExecuteKind.Inline)
            return verify.Value;

        var targetPath = Path.Combine(scriptsRoot, verify.Value);

        if (File.Exists(targetPath))
            return File.ReadAllText(targetPath);

        if (File.Exists($"{targetPath}.sql"))
            return File.ReadAllText($"{targetPath}.sql");

        if (Directory.Exists(targetPath))
        {
            throw new InvalidOperationException(
                $"E2E verify target must be a single .sql file, not a directory: {targetPath}");
        }

        throw new FileNotFoundException($"E2E verify script not found: {targetPath}");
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