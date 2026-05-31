using System.Reflection;
using MarketData.Application.Ingestion;
using MarketData.Domain.Ticks;
using MarketData.Infrastructure.Exchanges;
using MarketData.Presentation.Api.HostedServices;

namespace MarketData.ArchitectureTests.Layers;

public sealed class LayerDependencyTests
{
    [Fact]
    public void Domain_does_not_depend_on_outer_layers()
    {
        var referenced = ReferencedAssemblyNames(typeof(MarketTick).Assembly);

        Assert.DoesNotContain("MarketData.Application", referenced);
        Assert.DoesNotContain("MarketData.Infrastructure", referenced);
        Assert.DoesNotContain("MarketData.Presentation.Api", referenced);
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_presentation()
    {
        var referenced = ReferencedAssemblyNames(typeof(TickIngestionPipeline).Assembly);

        Assert.DoesNotContain("MarketData.Infrastructure", referenced);
        Assert.DoesNotContain("MarketData.Presentation.Api", referenced);
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_presentation()
    {
        var referenced = ReferencedAssemblyNames(typeof(WebSocketExchangeClient).Assembly);

        Assert.DoesNotContain("MarketData.Presentation.Api", referenced);
    }

    [Fact]
    public void Presentation_is_composition_root_and_can_depend_on_inner_layers()
    {
        var referenced = ReferencedAssemblyNames(typeof(ExchangeIngestionHostedService).Assembly);

        Assert.Contains("MarketData.Application", referenced);
        Assert.Contains("MarketData.Infrastructure", referenced);
    }

    private static IReadOnlyCollection<string> ReferencedAssemblyNames(Assembly assembly)
        => assembly.GetReferencedAssemblies()
            .Select(static name => name.Name)
            .Where(static name => name is not null)
            .Cast<string>()
            .ToArray();
}
