namespace FluentSource.Tests.SimpleGenerator;

[Generator]
public class SimpleGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        Source
            .FromSyntax(context, (node, _) => node is ClassDeclarationSyntax c && c.Identifier.Text == "Target")
            .Select((ctx, _) => new { Name = ((ClassDeclarationSyntax)ctx.Node).Identifier.Text })
            .Render((spc, model) =>
            {
                spc.AddSource("Simple.g.cs", $"public class {model.Name}Generated {{ }}");
            });
    }
}
