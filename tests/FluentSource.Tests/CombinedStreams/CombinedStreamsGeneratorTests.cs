namespace FluentSource.Tests.CombinedStreams;

public class CombinedStreamsGeneratorTests
{
    [Test]
    public async Task Generate_CombinesClassAndInterfaceStreams_WhenBothExist()
    {
        var source = """
                     public interface ILogger { }
                     public interface IDisposable { }

                     public class MyService : ILogger { }
                     public class MyOtherService : IDisposable { }
                     public class CombinedService : ILogger, IDisposable { }
                     public class SimpleClass { }  // Should be ignored
                     """;

        var (diagnostics, output) = TestHelpers.RunGenerator<CombinedStreamsGenerator>(source);

        using var _ = Assert.Multiple();
        await Assert.That(diagnostics).IsEmpty();

        // Verify MyService
        await Assert.That(output).Contains("// Class MyService implements: ILogger");
        await Assert.That(output).Contains("public static class MyServiceInfo");
        await Assert.That(output).Contains("public static string[] ImplementedInterfaces = new[] { \"ILogger\" };");

        // Verify MyOtherService
        await Assert.That(output).Contains("// Class MyOtherService implements: IDisposable");
        await Assert.That(output).Contains("public static class MyOtherServiceInfo");
        await Assert.That(output).Contains("public static string[] ImplementedInterfaces = new[] { \"IDisposable\" };");

        // Verify CombinedService
        await Assert.That(output).Contains("// Class CombinedService implements: ILogger, IDisposable");
        await Assert.That(output).Contains("public static class CombinedServiceInfo");
        // Note: The order depends on Roslyn symbol resolution, typically declaration order, but robust tests usually check contains
        await Assert.That(output).Contains("\"ILogger\", \"IDisposable\"");

        // Verify SimpleClass Ignored
        await Assert.That(output).DoesNotContain("SimpleClassInfo");
    }

    [Test]
    public async Task Generate_HandlesEmptyInterfaceList_WhenNoInterfacesImplemented()
    {
        var source = "public class SimpleClass { }";

        var (diagnostics, output) = TestHelpers.RunGenerator<CombinedStreamsGenerator>(source);

        using var _ = Assert.Multiple();
        await Assert.That(diagnostics).IsEmpty();
        await Assert.That(output).IsEmpty();
    }
}