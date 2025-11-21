namespace FluentSource.Tests.SimpleGenerator;

public class SimpleGeneratorTests
{
    [Test]
    public async Task Initialize_GeneratesClass_WhenTargetExists()
    {
        var source = "public class Target { }";

        var (diagnostics, output) = TestHelpers.RunGenerator<SimpleGenerator>(source);

        using var _ = Assert.Multiple();
        await Assert.That(diagnostics).IsEmpty();
        await Assert.That(output).Contains("public class TargetGenerated { }");
    }

    [Test]
    public async Task Initialize_DoNothing_WhenTargetIsMissing()
    {
        var source = "public class Other { }";

        var (diagnostics, output) = TestHelpers.RunGenerator<SimpleGenerator>(source);

        using var _ = Assert.Multiple();
        await Assert.That(diagnostics).IsEmpty();
        await Assert.That(output).IsEmpty();
    }
}
