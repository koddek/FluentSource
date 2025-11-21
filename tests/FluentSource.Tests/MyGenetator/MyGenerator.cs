namespace FluentSource.Tests.MyGenetator;

public record Model(string Name);

[Generator]
public class MyGenerator : IIncrementalGenerator
{
    public static readonly DiagnosticDescriptor MyErrorDescriptor =
        new("MY0001", "Error", "Error: {0}", "FluentSource", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // 1. Start a Stream
        Source.FromSyntax(context, (node, _) => node is ClassDeclarationSyntax)

            // 2. Transform & Validate (Return GenResult)
            .SelectResult((ctx, ct) =>
            {
                var node = (ClassDeclarationSyntax)ctx.Node;
                if (node.Identifier.Text == "BadClass")
                    return GenResult<Model>.Fail(Diagnostic.Create(MyErrorDescriptor, node.GetLocation()));

                return new Model(node.Identifier.Text);
            })

            // 3. Render (Auto-handles errors)
            .Render((spc, model) => { spc.AddSource($"{model.Name}.g.cs", $"// Hello {model.Name}"); });
    }
}
