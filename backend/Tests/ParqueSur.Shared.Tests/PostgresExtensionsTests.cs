using Npgsql;
using ParqueSur.Shared.Infrastructure.Persistence;

namespace ParqueSur.Shared.Tests;

public class PostgresExtensionsTests
{
    [Fact]
    public void WithoutGssEncryption_DisablesItAndKeepsTheRest()
    {
        var result = new NpgsqlConnectionStringBuilder(
            PostgresExtensions.WithoutGssEncryption("Host=db;Port=5432;Database=parquesur;Username=app;Password=secreta;SSL Mode=Require"));

        Assert.Equal(GssEncryptionMode.Disable, result.GssEncryptionMode);
        Assert.Equal(("db", 5432, "parquesur", "app", "secreta", SslMode.Require),
            (result.Host, result.Port, result.Database, result.Username, result.Password, result.SslMode));
    }

    [Fact]
    public void WithoutGssEncryption_RespectsAnExplicitValue()
    {
        var result = new NpgsqlConnectionStringBuilder(
            PostgresExtensions.WithoutGssEncryption("Host=db;Username=app;GSS Encryption Mode=Prefer"));

        Assert.Equal(GssEncryptionMode.Prefer, result.GssEncryptionMode);
    }

    [Fact]
    public void WithoutGssEncryption_EmptyConnectionString_DoesNotThrow() =>
        Assert.Contains("Gss", PostgresExtensions.WithoutGssEncryption(string.Empty), StringComparison.OrdinalIgnoreCase);
}
