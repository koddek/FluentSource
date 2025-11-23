namespace FluentSource.Demo.Generators
{
    public static class TestHelpers
    {
        public static (ImmutableArray<Diagnostic> Diagnostics, string Output) RunGenerator<T>(string source)
            where T : IIncrementalGenerator, new()
        {
            var syntaxTree = CSharpSyntaxTree.ParseText(source);
        
            var references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
                .Select(a => MetadataReference.CreateFromFile(a.Location))
                .Cast<MetadataReference>();

            var compilation = CSharpCompilation.Create("Tests",
                [syntaxTree],
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            var generator = new T();
            GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        
            driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);
        
            // Combine all generated sources into one string for easy assertions
            var output = outputCompilation.SyntaxTrees.Count() > 1 
                ? string.Join("\n", outputCompilation.SyntaxTrees.Skip(1).Select(t => t.ToString()))
                : "";

            return (diagnostics, output);
        }
    }
}