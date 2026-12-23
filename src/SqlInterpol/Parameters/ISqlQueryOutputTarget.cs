namespace SqlInterpol;

/// <summary>
/// Internal contract for output parameter value sinks populated after command execution.
/// </summary>
internal interface ISqlQueryOutputTarget
{
    /// <summary>
    /// Writes a database-returned value back into the strongly typed output handle.
    /// </summary>
    /// <param name="rawValue">The raw provider value, or <see langword="null"/> when the database returned NULL.</param>
    void SetDatabaseValue(object? rawValue);

    /// <summary>
    /// Reads the current converted CLR value stored in the output handle.
    /// </summary>
    object? GetDatabaseValue();
}
