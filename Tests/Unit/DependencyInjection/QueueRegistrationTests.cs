using Microsoft.EntityFrameworkCore;
using MyVocaList.Domain.RepositoryInterface;
using MyVocaList.Domain.ServicesInterfaces;
using MyVocaList.Extensions;
using MyVocaList.Infra;

namespace MyVocaList.Tests.Unit.DependencyInjection;

/// <summary>Level C plumbing check: queue repositories and services resolve, and the Singleton undo service passes scope validation.</summary>
public class QueueRegistrationTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=:memory:"));
        services.AddAppServices();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = false });
    }

    [Fact]
    public void AddAppServices_ResolvesQueueRepositoriesAndServices()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        Assert.NotNull(sp.GetRequiredService<IEventRepository>());
        Assert.NotNull(sp.GetRequiredService<IQueueEntryRepository>());
        Assert.NotNull(sp.GetRequiredService<IEventService>());
        Assert.NotNull(sp.GetRequiredService<IQueueService>());
        Assert.NotNull(sp.GetRequiredService<IQueueEstimateService>());
    }

    [Fact]
    public void AddAppServices_QueueUndoServiceIsSingletonAndResolvesFromRootWithScopeValidation()
    {
        using var provider = BuildProvider();

        var first = provider.GetRequiredService<IQueueUndoService>();
        var second = provider.GetRequiredService<IQueueUndoService>();

        Assert.Same(first, second);
    }
}
