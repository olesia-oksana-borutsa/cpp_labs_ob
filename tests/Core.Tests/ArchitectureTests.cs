using Core.Domain;

namespace Core.Tests;

// 2!!!
public sealed class ArchitectureTests
{
    [Fact]
    public void CoreAssembly_ShouldNotReference_InfrastructureOrWebFrameworks()
    {
        var coreAssembly = typeof(Product).Assembly;
        var referencedAssemblies = coreAssembly.GetReferencedAssemblies();

        Assert.DoesNotContain(
            referencedAssemblies,
            a => a.Name is not null &&
                 (a.Name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase) ||
                  a.Name.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase) ||
                  a.Name.StartsWith("Scalar.AspNetCore", StringComparison.OrdinalIgnoreCase)));
    }
}
