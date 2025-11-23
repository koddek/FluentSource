namespace FluentSource.Demo.Generators
{
    [Generator]
    public class CombinedStreamsGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            // Stream 1: Classes (Many)
            var classStream = Source.FromSyntax(context,
                (node, _) => node is ClassDeclarationSyntax);

            // Stream 2: Interfaces (Many)
            var interfaceStream = Source.FromSyntax(context,
                (node, _) => node is InterfaceDeclarationSyntax);

            // Transform 1: Get Class Symbols
            // We use an intermediate anonymous type here. This is safe for intermediate steps.
            var classModels = classStream.Select((ctx, _) =>
            {
                var classDecl = (ClassDeclarationSyntax)ctx.Node;
                // Note: We can access the SemanticModel directly from ctx
                var symbol = ctx.SemanticModel.GetDeclaredSymbol(classDecl) as INamedTypeSymbol;
                return new { Node = classDecl, Symbol = symbol };
            });

            // Transform 2: Get Interface Names -> Collect into Single Array
            // Result is FluentStream<EquatableArray<string>> (Single Item)
            var interfaceNames = interfaceStream
                .Select((ctx, _) => ((InterfaceDeclarationSyntax)ctx.Node).Identifier.Text)
                .Collect();

            // Combine: (Many Classes) x (One Array of Interfaces)
            classModels.Combine(interfaceNames)
                .Select((pair, _) =>
                {
                    var (classInfo, allKnownInterfaces) = pair;
                    var symbol = classInfo.Symbol;

                    if (symbol is null)
                        return new CombinedModel(classInfo.Node.Identifier.Text, ImmutableArray<string>.Empty);

                    // Logic: Find which of the *known* interfaces this class implements
                    var implementedInterfaces = symbol.AllInterfaces
                        .Select(i => i.Name)
                        .Where(name => allKnownInterfaces.Contains(name)) // Check against the collected list
                        .ToImmutableArray();

                    return new CombinedModel(classInfo.Node.Identifier.Text, new EquatableArray<string>(implementedInterfaces));
                })
                .Render((spc, model) =>
                {
                    // Filter: Don't generate if no interfaces found
                    if (model.Interfaces.Array.Length == 0)
                        return;

                    var sb = new StringBuilder();
                    var interfaceList = string.Join(", ", model.Interfaces);
                    var quoteList = string.Join("\", \"", model.Interfaces);

                    sb.AppendLine($"// Class {model.ClassName} implements: {interfaceList}");
                    sb.AppendLine($"public static class {model.ClassName}Info {{");
                    sb.AppendLine($"    public static string[] ImplementedInterfaces = new[] {{ \"{quoteList}\" }};");
                    sb.AppendLine("}");

                    spc.AddSource($"{model.ClassName}Info.g.cs", sb.ToString());
                });
        }
    }
}
