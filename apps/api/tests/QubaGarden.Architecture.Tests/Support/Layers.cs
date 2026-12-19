using System.Reflection;

namespace QubaGarden.Api.Architecture.Tests.Support;

/// <summary>Qat assembly-ləri. Birbaşa tip istinadı ilə — ad səhvi kompilyasiyada tutulur.</summary>
internal static class Layers
{
    public const string DomainNamespace = "QubaGarden.Domain";
    public const string ApplicationNamespace = "QubaGarden.Application";
    public const string InfrastructureNamespace = "QubaGarden.Infrastructure";
    public const string ApiNamespace = "QubaGarden.Api";

    public static Assembly Domain { get; } = typeof(Domain.Units.UnitId).Assembly;

    public static Assembly Application { get; } = typeof(Application.AssemblyMarker).Assembly;

    public static Assembly Infrastructure { get; } = typeof(Infrastructure.DependencyInjection).Assembly;

    public static Assembly Api { get; } = typeof(Program).Assembly;
}
