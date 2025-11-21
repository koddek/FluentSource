namespace FluentSource.Tests.DumpGenerator;

public class DumpGeneratorTests
{
    [Test]
    public async Task Generate_ReturnsDumpMethod_WhenAttributeIsPresent()
    {
        var source = """
                     using Test;
                     [Dump]
                     public partial class User {
                         public string Name { get; set; }
                         public int Age { get; set; }
                     }
                     """;

        var (diagnostics, output) = TestHelpers.RunGenerator<DumpGenerator>(source);

        // Ignore the "Ignore" hidden diagnostic
        var errors = diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error);

        using var _ = Assert.Multiple();
        await Assert.That(errors).IsEmpty();

        // Check structure
        await Assert.That(output).Contains("public string Dump()");

        // Check indentation and format (Non-quoted keys)
        // Expecting: sb.AppendLine($"  Name: {this.Name}");
        await Assert.That(output).Contains("sb.AppendLine($\"  Name: {this.Name}\");");
        await Assert.That(output).Contains("sb.AppendLine($\"  Age: {this.Age}\");");
    }
}
