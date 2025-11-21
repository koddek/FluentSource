namespace FluentSource;

/// <summary>
/// The entry point for the FluentSource API.
/// Use this class to start data streams from syntax or other providers.
/// </summary>
public static class Source
{
    /// <summary>
    /// Registers static source code (like marker Attributes) during the Post-Initialization phase.
    /// This runs before the main pipeline, ensuring attributes are available for semantic analysis.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    /// <param name="hintName">The file name (e.g., "MyAttribute.g.cs").</param>
    /// <param name="source">The source code content.</param>
    public static void AddMarkerAttribute(
        IncrementalGeneratorInitializationContext context,
        string hintName,
        string source)
    {
        context.RegisterPostInitializationOutput(ctx => ctx.AddSource(hintName, source));
    }

    /// <summary>
    /// Starts a data stream from Syntax Nodes (e.g., Classes, Methods, Attributes) that match a predicate.
    /// This is the most efficient way to query the syntax tree.
    /// </summary>
    /// <param name="context">The generator initialization context.</param>
    /// <param name="predicate">A fast, syntactic check to filter nodes before semantic analysis.</param>
    /// <returns>A stream of <see cref="GeneratorSyntaxContext"/> containing the SyntaxNode and SemanticModel.</returns>
    public static FluentStream<GeneratorSyntaxContext> FromSyntax(
        IncrementalGeneratorInitializationContext context,
        Func<SyntaxNode, CancellationToken, bool> predicate)
    {
        var provider = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: predicate,
            transform: (ctx, _) => ctx
        );

        return new FluentStream<GeneratorSyntaxContext>(provider, context);
    }

    /// <summary>
    /// Starts a data stream from an existing IncrementalValueProvider (e.g., AnalyzerConfigOptions, Compilation).
    /// </summary>
    /// <typeparam name="T">The type of data in the provider.</typeparam>
    /// <param name="context">The generator initialization context.</param>
    /// <param name="provider">The existing provider to wrap.</param>
    /// <returns>A fluent stream of data.</returns>
    public static FluentStream<T> From<T>(
        IncrementalGeneratorInitializationContext context,
        IncrementalValueProvider<T> provider)
    {
        return new FluentStream<T>(provider, context);
    }

    /// <summary>
    /// Starts a data stream from an existing IncrementalValuesProvider (e.g., AdditionalTexts).
    /// </summary>
    /// <typeparam name="T">The type of data in the provider.</typeparam>
    /// <param name="context">The generator initialization context.</param>
    /// <param name="provider">The existing provider to wrap.</param>
    /// <returns>A fluent stream of data.</returns>
    public static FluentStream<T> From<T>(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<T> provider)
    {
        return new FluentStream<T>(provider, context);
    }
}
