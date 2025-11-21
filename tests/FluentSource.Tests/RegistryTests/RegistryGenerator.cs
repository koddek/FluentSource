namespace FluentSource.Tests.RegistryTests;

[Generator]
public class RegistryGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        Source.FromSyntax(context, (node, _) => node is ClassDeclarationSyntax c && c.Identifier.Text.EndsWith("Service"))
            .Select((ctx, _) => new ServiceModel(((ClassDeclarationSyntax)ctx.Node).Identifier.Text))

            // Key Feature Test: Collect() aggregates the stream into a single array
            .Collect()

            .Render((spc, services) =>
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("public static class ServiceRegistry {");
                sb.AppendLine("    public static void RegisterAll() {");

                foreach(var svc in services)
                {
                    sb.AppendLine($"        Register<{svc.Name}>();");
                }

                sb.AppendLine("    }");
                sb.AppendLine("}");

                spc.AddSource("Registry.g.cs", sb.ToString());
            });
    }
}
