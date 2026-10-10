using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ParqueSur.Shared.Infrastructure.Jobs;

namespace ParqueSur.Shared.Tests;

public class RecurringJobTests
{
    private sealed class CountingJob : IRecurringJob
    {
        public static int Runs;
        public static bool Fail;

        public Task<int> RunAsync(CancellationToken cancellationToken)
        {
            Runs++;
            return Fail ? throw new InvalidOperationException("caído") : Task.FromResult(1);
        }
    }

    private static IConfiguration Configuration(string? enabled) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [RecurringJobExtensions.EnabledKey] = enabled })
            .Build();

    private static ServiceProvider Build(string? enabled)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddRecurringJob<CountingJob>(Configuration(enabled), TimeSpan.FromMinutes(5));
        return services.BuildServiceProvider();
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    public void IsEnabled_UnlessExplicitlyFalse(string? value, bool expected) =>
        Assert.Equal(expected, RecurringJobExtensions.IsEnabled(Configuration(value)));

    [Fact]
    public void AddRecurringJob_RegistersTheJobAndItsService()
    {
        using var provider = Build(null);

        Assert.NotNull(provider.CreateScope().ServiceProvider.GetService<CountingJob>());
        var service = Assert.IsType<RecurringJobService<CountingJob>>(Assert.Single(provider.GetServices<IHostedService>()));
        Assert.Equal(TimeSpan.FromMinutes(5), service.Interval);
    }

    [Fact]
    public void AddRecurringJob_Disabled_OnlyRegistersTheJob()
    {
        using var provider = Build("false");

        Assert.NotNull(provider.CreateScope().ServiceProvider.GetService<CountingJob>());
        Assert.Empty(provider.GetServices<IHostedService>());
    }

    [Fact]
    public async Task RunOnce_FailureIsLoggedAndDoesNotThrow()
    {
        using var provider = Build(null);
        var service = (RecurringJobService<CountingJob>)provider.GetServices<IHostedService>().Single();
        CountingJob.Runs = 0;
        CountingJob.Fail = true;

        await service.RunOnceAsync(CancellationToken.None);
        CountingJob.Fail = false;
        await service.RunOnceAsync(CancellationToken.None);

        Assert.Equal(2, CountingJob.Runs);
    }
}
