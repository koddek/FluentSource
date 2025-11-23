namespace FluentSource.Demo.Generators
{
    [Generator]    public class DumpGenerator : IIncrementalGenerator
    {
        private const string AttributeCode = """
                                         namespace Test { [System.AttributeUsage(System.AttributeTargets.Class)] public class DumpAttribute : System.Attribute {} }
                                         """;

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            // 1. Pre-generate attribute
            Source.AddMarkerAttribute(context, "DumpAttribute.g.cs", AttributeCode);

            // 2. Pipeline
            Source.FromSyntax(context, (node, _) => node is ClassDeclarationSyntax { AttributeLists.Count: > 0 })
                // We don't strictly need CombineWithCompilation here because GeneratorSyntaxContext
                // already has the SemanticModel, but keeping it if you need global compilation access.
                // If you only need the symbol for the class, .SelectResult is enough without Combine.
                .SelectResult((ctx, _) =>
                {
                    // ctx is GeneratorSyntaxContext
                    var node = (ClassDeclarationSyntax)ctx.Node;

                    // FIX: Use the SemanticModel directly from the context
                    var symbol = ctx.SemanticModel.GetDeclaredSymbol(node) as INamedTypeSymbol;

                    if (symbol is null)
                        return GenResult<DumpModel>.Fail(Diagnostic.Create(
                            new DiagnosticDescriptor("ERR01", "Error", "Error", "Gen", DiagnosticSeverity.Error, true),
                            Location.None));

                    var hasAttr = symbol.GetAttributes().Any(a => a.AttributeClass?.Name == "DumpAttribute");

                    if (!hasAttr)
                        return GenResult<DumpModel>.Fail(Diagnostic.Create(
                            new DiagnosticDescriptor("IGN01", "Ignore", "Ignore", "Gen", DiagnosticSeverity.Hidden, true),
                            Location.None));

                    var props = symbol.GetMembers().OfType<IPropertySymbol>()
                        .Select(p => new PropInfo(p.Name))
                        .ToImmutableArray();

                    return GenResult<DumpModel>.Success(new DumpModel(symbol.Name, new EquatableArray<PropInfo>(props)));
                })
                .Render((spc, model) =>
                {
                    var sb = new StringBuilder();
                    sb.AppendLine($"partial class {model.ClassName} {{");
                    sb.AppendLine("    public string Dump() {");
                    sb.AppendLine("        var sb = new System.Text.StringBuilder();");
                    sb.AppendLine("        sb.AppendLine(\"{\");");

                    foreach (var p in model.Properties)
                    {
                        // Indented, non-quoted property name
                        // Note: We iterate p in model.Properties (which calls the Enumerator of EquatableArray)
                        sb.AppendLine($$"""        sb.AppendLine($"  {{p.Name}}: {this.{{p.Name}}}");""");
                    }

                    sb.AppendLine("        sb.AppendLine(\"}\");");
                    sb.AppendLine("        return sb.ToString();");
                    sb.AppendLine("    }");
                    sb.AppendLine("}");

                    spc.AddSource($"{model.ClassName}.Dump.g.cs", sb.ToString());
                });
        }
    }
}
