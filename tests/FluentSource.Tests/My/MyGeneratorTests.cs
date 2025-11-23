namespace FluentSource.Tests.My;

public class MyGeneratorTests
{
    [Test]
    public async Task Generate_CreatesSourceFile_WhenClassFound()
    {
        var source = "public class User { }";

        var (diagnostics, output) = TestHelpers.RunGenerator<MyGenerator>(source);

        using var _ = Assert.Multiple();
        await Assert.That(diagnostics).IsEmpty();
        await Assert.That(output).Contains("// Hello User");
    }

    [Test]
    public async Task Generate_ProducesError_WhenBadClassPresent()
    {
        var source = "public class BadClass { }";

        var (diagnostics, output) = TestHelpers.RunGenerator<MyGenerator>(source);

        // Only consider real errors
        var errors = diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error);

        using var _ = Assert.Multiple();
        await Assert.That(errors).IsNotEmpty();
        var error = errors.Single();
        await Assert.That(error.Id).IsEqualTo("MY0001");

        // Ensure nothing was generated for the failing model
        await Assert.That(output).DoesNotContain("// Hello BadClass");
    }
}
