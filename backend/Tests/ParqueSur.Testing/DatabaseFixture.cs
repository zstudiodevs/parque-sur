using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ParqueSur.Testing;

/// <summary>
/// Base de SQL Server propia de un proyecto de tests (<c>ParqueSur_Tests_&lt;Nombre&gt;</c>): se recrea con las
/// migraciones reales de cada DbContext registrado en <see cref="AddServices"/> al empezar y se borra al terminar. Los
/// servicios se registran con los <c>Add&lt;Módulo&gt;Persistence</c> reales, así que también se prueba el registro de DI.
/// </summary>
/// <remarks>
/// Servidor: la variable de entorno <see cref="ServerVariable"/> o, si no está, el SQL Server de <c>localhost</c> con
/// autenticación de Windows. Nunca toca la base de desarrollo.
/// </remarks>
public abstract class DatabaseFixture : IAsyncLifetime
{
    public const string ServerVariable = "PARQUESUR_TEST_SQLSERVER";
    private const string DefaultServer = "Server=localhost;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string[] tablesInDeleteOrder;
    private Type[] contextTypes = [];
    private ServiceProvider? services;

    /// <param name="name">Sufijo del nombre de la base.</param>
    /// <param name="tablesInDeleteOrder">Tablas que vacía <see cref="ResetAsync"/>, con su schema, hijas primero.</param>
    protected DatabaseFixture(string name, params string[] tablesInDeleteOrder)
    {
        this.tablesInDeleteOrder = tablesInDeleteOrder;
        ConnectionString = BuildConnectionString($"ParqueSur_Tests_{name}");
    }

    public string ConnectionString { get; }

    public IServiceProvider Services => services ?? throw new InvalidOperationException("The fixture is not initialized.");

    /// <summary>Reloj de la aplicación (se registra como su <see cref="TimeProvider"/>); vuelve a su inicio en <see cref="ResetAsync"/>.</summary>
    public TestClock Clock { get; } = new();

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

    /// <summary>Registra los servicios de persistencia (los <c>Add&lt;Módulo&gt;Persistence</c>).</summary>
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

    /// <summary>
    /// Ejecuta la acción con un DbContext registrado en un scope nuevo (p. ej. para inspeccionar el esquema o ejecutar
    /// SQL). Si hay varios (una base con varios módulos), el primero: todos apuntan a la misma base.
    /// </summary>
    public async Task<TResult> RunContext<TResult>(Func<DbContext, Task<TResult>> action)
    {
        await using var scope = CreateScope();
        return await action(Context(scope, contextTypes[0]));
    }

    /// <summary>Schemas de todas las tablas de la base (incluida la de historial de migraciones).</summary>
    public Task<List<string>> GetTableSchemas() =>
        RunContext(context => context.Database
            .SqlQueryRaw<string>("SELECT DISTINCT TABLE_SCHEMA AS [Value] FROM INFORMATION_SCHEMA.TABLES")
            .ToListAsync());

    /// <summary>Vacía las tablas indicadas (las secuencias no se reinician) y vuelve el reloj a su inicio.</summary>
    public Task ResetAsync() =>
        RunContext(async context =>
        {
            Clock.Reset();
            foreach (var table in tablesInDeleteOrder)
            {
#pragma warning disable EF1002 // Nombres de tabla fijos de cada fixture, no datos de usuario
                await context.Database.ExecuteSqlRawAsync($"DELETE FROM {table}");
#pragma warning restore EF1002
            }
            return true;
        });

    public virtual async ValueTask InitializeAsync()
    {
        ServiceCollection collection = new();
        collection.AddLogging();
        // Antes que los módulos: su AddSharedInfrastructure solo registra el reloj del sistema si no hay otro
        collection.AddSingleton<TimeProvider>(Clock.Time);
        AddServices(collection, CreateConfiguration(ConnectionString));
        contextTypes = [.. collection.Select(d => d.ServiceType).Where(t => typeof(DbContext).IsAssignableFrom(t)).Distinct()];
        if (contextTypes.Length == 0)
            throw new InvalidOperationException($"{GetType().Name} does not register any DbContext.");
        services = collection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        try
        {
            await using var scope = CreateScope();
            await Context(scope, contextTypes[0]).Database.EnsureDeletedAsync();
            // Cada módulo tiene su schema y su historial de migraciones: se migran uno por uno sobre la misma base
            foreach (var contextType in contextTypes)
                await Context(scope, contextType).Database.MigrateAsync();
        }
        catch (SqlException ex)
        {
            throw new InvalidOperationException(
                $"Could not prepare the test database on SQL Server ({ex.Message}). " +
                $"Start the local SQL Server or set {ServerVariable} to another server's connection string.", ex);
        }
    }

    public virtual async ValueTask DisposeAsync()
    {
        if (services is null)
            return;

        await using (var scope = CreateScope())
            await Context(scope, contextTypes[0]).Database.EnsureDeletedAsync();

        await services.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    private static DbContext Context(AsyncServiceScope scope, Type contextType) =>
        (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
}
