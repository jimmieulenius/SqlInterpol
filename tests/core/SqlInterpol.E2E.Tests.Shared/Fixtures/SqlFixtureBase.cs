using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net.Sockets;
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

    private static readonly ConcurrentDictionary<Type, SemaphoreSlim> ReadinessLocks = new();
    private static readonly ConcurrentDictionary<Type, Exception?> ReadinessResults = new();

    private Exception? _connectionError;
    private bool _isCurrentTestSkipped;

    protected virtual TimeSpan ConnectionTimeout => TimeSpan.FromSeconds(45);

    protected virtual TimeSpan ConnectionRetryInterval => TimeSpan.FromSeconds(2);

    protected virtual TimeSpan TcpProbeTimeout => TimeSpan.FromSeconds(3);

    protected abstract string DefaultConnectionString { get; }

    protected abstract IDbConnection CreateConnection();

    protected abstract SqlBuilder ConfigureBuilder(SqlInterpolOptions? options);

    protected abstract SqlDialectKind Dialect { get; }

    /// <summary>
    /// Gets the effective connection string for this fixture (<c>ConnectionStrings__{Dialect}</c> override or <see cref="DefaultConnectionString"/>).
    /// </summary>
    public string ConnectionString => SqlFixtureConfig.ResolveConnectionString(Dialect, DefaultConnectionString);

    /// <summary>
    /// Extracts the TCP <c>(Host, Port)</c> endpoint from <paramref name="connectionString"/> when the fixture uses a networked listener,
    /// or returns <see langword="null"/> for in-process / non-TCP transports.
    /// </summary>
    protected virtual (string Host, int Port)? ResolveTcpEndpoint(string connectionString) => null;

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
    /// Opens and verifies the live database connection without opening a throwaway probe session.
    /// If the first fixture for a networked dialect fails to reach the listener or exhausts
    /// <see cref="ConnectionTimeout"/>, the failure is cached so remaining fixtures fail fast.
    /// </summary>
    public virtual async Task InitializeAsync()
    {
        (string Host, int Port)? endpoint = null;
        try
        {
            endpoint = ResolveTcpEndpoint(ConnectionString);
        }
        catch
        {
            // Fall through to OpenFixtureConnectionAsync so the native provider reports malformed connection strings.
        }

        if (endpoint is { } tcpEndpoint)
        {
            var fixtureType = GetType();
            if (ReadinessResults.TryGetValue(fixtureType, out var cachedError))
            {
                if (cachedError is not null)
                {
                    _connectionError = cachedError;
                    Connection = null;
                    return;
                }
            }
            else
            {
                var gate = ReadinessLocks.GetOrAdd(fixtureType, static _ => new SemaphoreSlim(1, 1));
                await gate.WaitAsync().ConfigureAwait(false);
                try
                {
                    if (ReadinessResults.TryGetValue(fixtureType, out cachedError))
                    {
                        if (cachedError is not null)
                        {
                            _connectionError = cachedError;
                            Connection = null;
                            return;
                        }
                    }
                    else
                    {
                        if (!await IsTcpPortReachableAsync(tcpEndpoint.Host, tcpEndpoint.Port, TcpProbeTimeout).ConfigureAwait(false))
                        {
                            var offlineError = new InvalidOperationException(
                                $"No TCP listener on {tcpEndpoint.Host}:{tcpEndpoint.Port} for '{Dialect}'. Ensure the E2E database container is running.");
                            ReadinessResults[fixtureType] = offlineError;
                            _connectionError = offlineError;
                            Connection = null;
                            return;
                        }

                        await OpenFixtureConnectionAsync().ConfigureAwait(false);
                        ReadinessResults[fixtureType] = _connectionError;
                        return;
                    }
                }
                finally
                {
                    gate.Release();
                }
            }
        }

        await OpenFixtureConnectionAsync().ConfigureAwait(false);
    }

    private async Task OpenFixtureConnectionAsync()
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
                    await dbConnection.OpenAsync().ConfigureAwait(false);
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

                await Task.Delay(ConnectionRetryInterval).ConfigureAwait(false);
            }
        }
    }

    private static async Task<bool> IsTcpPortReachableAsync(string host, int port, TimeSpan timeout)
    {
        using var client = new TcpClient();
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            await client.ConnectAsync(host, port, cts.Token).ConfigureAwait(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Explicitly closes and disposes the live database connection when the xUnit test collection completes.
    /// </summary>
    public virtual async Task DisposeAsync()
    {
        if (Connection is DbConnection dbConnection)
        {
            try
            {
                if (dbConnection.State != ConnectionState.Closed)
                {
                    await dbConnection.CloseAsync().ConfigureAwait(false);
                }
            }
            finally
            {
                await dbConnection.DisposeAsync().ConfigureAwait(false);
            }

            return;
        }

        Connection?.Dispose();
    }

    /// <summary>
    /// Creates a dialect-configured <see cref="SqlBuilder"/> and binds the active E2E connection
    /// to <see cref="SqlTestCase.CurrentConnection"/> unless the current test was explicitly skipped.
    /// </summary>
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
    {
        SqlTestCase.CurrentConnection.Value = _isCurrentTestSkipped ? null : Connection;
        return ConfigureBuilder(options);
    }

    /// <summary>
    /// Resets the target database, applies <c>$Init</c> plus the configured seed script,
    /// binds <see cref="SqlTestE2EConfig.ExpectedData"/> to <paramref name="testCase"/>,
    /// and loads any optional verification query into <see cref="SqlTestCase.CurrentVerifySql"/>.
    /// </summary>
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
