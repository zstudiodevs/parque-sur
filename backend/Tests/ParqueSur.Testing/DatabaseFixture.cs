using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ParqueSur.Testing;

/// <summary>
/// Base de SQL Server propia de un proyecto de tests de persistencia (<c>ParqueSur_Tests_&lt;Módulo&gt;</c>): se
/// recrea con las migraciones reales del módulo al empezar y se borra al terminar. Los servicios se registran con el
/// <c>Add&lt;Módulo&gt;Persistence</c> real, así que también se prueba el registro de DI.
/// </summary>
/// <remarks>
/// Servidor: la variable de entorno <see cref="ServerVariable"/> o, si no está, el SQL Server de <c>localhost</c> con
/// autenticación de Windows. Nunca toca la base de desarrollo.
/// </remarks>
public abstract class DatabaseFixture : IAsyncLifetime
{
    public const string ServerVariable = "PARQUESUR_TEST_SQLSERVER";
    private const string DefaultServer = "Server=localhost;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly Type contextType;
    private readonly string[] tablesInDeleteOrder;
    private ServiceProvider? services;

    /// <param name="module">Sufijo del nombre de la base.</param>
    /// <param name="contextType">DbContext del módulo (se resuelve desde DI).</param>
    /// <param name="tablesInDeleteOrder">Tablas que vacía <see cref="ResetAsync"/>, con su schema, hijas primero.</param>
    protected DatabaseFixture(string module, Type contextType, params string[] tablesInDeleteOrder)
    {
        this.contextType = contextType;
        this.tablesInDeleteOrder = tablesInDeleteOrder;
        ConnectionString = BuildConnectionString($"ParqueSur_Tests_{module}");
    }

    public string ConnectionString { get; }

    public IServiceProvider Services => services ?? throw new InvalidOperationException("The fixture is not initialized.");

    /// <summary>Configuración mínima que necesitan los <c>Add&lt;Módulo&gt;Persistence</c>.</summary>
    public static IConfiguration CreateConfiguration(string? connectionString) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connectionString })
            .Build();

    public static string BuildConnectionString(string database) =>
        new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ServerVariable) ?? DefaultServer)
        {
            InitialCatalog = database,
        }.ConnectionString;

    /// <summary>Registra los servicios del módulo (su <c>Add&lt;Módulo&gt;Persistence</c>).</summary>
    protected abstract void AddServices(IServiceCollection services, IConfiguration configuration);

    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    /// <summary>Resuelve <typeparamref name="TService"/> en un scope nuevo (un DbContext nuevo) y ejecuta la acción.</summary>
    public async Task<TResult> Run<TService, TResult>(Func<TService, Task<TResult>> action)
        where TService : notnull
    {
        await using var scope = CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <inheritdoc cref="Run{TService, TResult}"/>
    public async Task Run<TService>(Func<TService, Task> action)
        where TService : notnull
    {
        await using var scope = CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>Ejecuta la acción con el DbContext del módulo en un scope nuevo (p. ej. para inspeccionar el esquema).</summary>
    public async Task<TResult> RunContext<TResult>(Func<DbContext, Task<TResult>> action)
    {
        await using var scope = CreateScope();
        return await action(Context(scope));
    }

    /// <summary>Schemas de todas las tablas de la base (incluida la de historial de migraciones).</summary>
    public Task<List<string>> GetTableSchemas() =>
        RunContext(context => context.Database
            .SqlQueryRaw<string>("SELECT DISTINCT TABLE_SCHEMA AS [Value] FROM INFORMATION_SCHEMA.TABLES")
            .ToListAsync());

    /// <summary>Vacía las tablas del módulo (las secuencias no se reinician).</summary>
    public async Task ResetAsync()
    {
        await using var scope = CreateScope();
        var context = Context(scope);
        foreach (var table in tablesInDeleteOrder)
        {
#pragma warning disable EF1002 // Nombres de tabla fijos de cada fixture, no datos de usuario
            await context.Database.ExecuteSqlRawAsync($"DELETE FROM {table}");
#pragma warning restore EF1002
        }
    }

    public async ValueTask InitializeAsync()
    {
        ServiceCollection collection = new();
        collection.AddLogging();
        AddServices(collection, CreateConfiguration(ConnectionString));
        services = collection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        await using var scope = CreateScope();
        var context = Context(scope);
        try
        {
            await context.Database.EnsureDeletedAsync();
            await context.Database.MigrateAsync();
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(
                $"Could not prepare the test database on SQL Server ({ex.Message}). " +
                $"Start the local SQL Server or set {ServerVariable} to another server's connection string.", ex);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (services is null)
            return;

        await using (var scope = CreateScope())
            await Context(scope).Database.EnsureDeletedAsync();

        await services.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    private DbContext Context(AsyncServiceScope scope) => (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
}
