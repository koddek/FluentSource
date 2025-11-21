namespace FluentSource.Tests.RegistryTests;

public class RegistryGeneratorTests
{
    [Test]
    public async Task Generate_AggregatesClasses_WhenMultipleMatchesFound()
    {
        var source = """
                     public class UserService {}
                     public class OrderService {}
                     public class ProductModel {} // Should be ignored
                     """;

        var (diagnostics, output) = TestHelpers.RunGenerator<RegistryGenerator>(source);

        using var _ = Assert.Multiple();
        await Assert.That(diagnostics).IsEmpty();

        // Verify it generated ONE file containing BOTH services
        await Assert.That(output).Contains("public static class ServiceRegistry");
        await Assert.That(output).Contains("Register<UserService>();");
        await Assert.That(output).Contains("Register<OrderService>();");

        // Verify it ignored non-matching types
        await Assert.That(output).DoesNotContain("ProductModel");
    }
}
