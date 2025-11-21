namespace FluentSource;

/// <summary>
/// Provides extension methods for <see cref="FluentStream{T}"/> to enable LINQ-style query operations
/// and result processing in source generation pipelines.
/// </summary>
/// <remarks>
/// This class contains extension methods that allow you to work with <see cref="FluentStream{T}"/> in a fluent,
/// LINQ-like manner. These methods are designed to be used in source generators to process syntax nodes,
/// transform data, and generate source code with proper error handling and caching.
/// </remarks>
public static class FluentStreamExtensions
{
    /// <summary>
    /// Collects all items in the stream into a single collection.
    /// </summary>
    /// <summary>
    /// Collects all items in the stream into a single <see cref="EquatableArray{T}"/>.
    /// </summary>
    /// <typeparam name="T">The type of elements in the stream, which must implement <see cref="IEquatable{T}"/>.</typeparam>
    /// <param name="stream">The source stream to collect items from.</param>
    /// <returns>A new <see cref="FluentStream{EquatableArray{T}}"/> containing a single <see cref="EquatableArray{T}"/> with all collected items.</returns>
    /// <remarks>
    /// This method is typically used at the end of a transformation pipeline when you need to work with all items as a collection.
    /// If the source stream contains a single item, it will be wrapped in a single-item array.
    /// </remarks>
    public static FluentStream<EquatableArray<T>> Collect<T>(this FluentStream<T> stream)
        where T : IEquatable<T>
    {
        // If it's already single, wrapping it in an array is weird but technically possible.
        // Usually Collect is called on Many.

        IncrementalValueProvider<EquatableArray<T>> collected;

        if (stream.IsSingle)
        {
            // If we collect a single item, we just get an array of 1.
            collected = stream.Single
                .Select((item, _) => new EquatableArray<T>(ImmutableArray.Create(item)));
        }
        else
        {
            // Standard accumulation
            collected = stream.Values
                .Collect()
                .Select((arr, _) => new EquatableArray<T>(arr));
        }

        // Returns a "Single" stream
        return new FluentStream<EquatableArray<T>>(collected, stream.Context);
    }

    /// <summary>
    /// Terminates the pipeline and registers source output.
    /// </summary>
    /// <summary>
    /// Terminates the pipeline and registers a callback to generate source code for each item in the stream.
    /// </summary>
    /// <typeparam name="T">The type of elements in the stream.</typeparam>
    /// <param name="stream">The source stream to process.</param>
    /// <param name="renderAction">
    /// A callback that generates source code for each item in the stream.
    /// The callback receives a <see cref="SourceProductionContext"/> for adding source files
    /// and the current item from the stream.
    /// </param>
    /// <remarks>
    /// This method is the terminal operation in the pipeline. It registers the provided callback
    /// to be executed during source generation. The callback will be called once for each item
    /// in the stream, or once with a single item if the stream was collected.
    /// </remarks>
    public static void Render<T>(
        this FluentStream<T> stream,
        Action<SourceProductionContext, T> renderAction)
    {
        if (stream.IsSingle)
        {
            // Register as a Value (Runs ONCE)
            stream.Context.RegisterSourceOutput(stream.Single, renderAction);
        }
        else
        {
            // Register as Values (Runs per item)
            stream.Context.RegisterSourceOutput(stream.Values, renderAction);
        }
    }

    /// <summary>
    /// Terminates a pipeline that contains Results.
    /// </summary>
    /// <summary>
    /// Terminates a pipeline that contains <see cref="GenResult{T}"/> values, handling success and error cases.
    /// </summary>
    /// <typeparam name="TModel">The type of the successful result value.</typeparam>
    /// <param name="stream">The source stream containing <see cref="GenResult{TModel}"/> values.</param>
    /// <param name="renderAction">
    /// A callback that generates source code for successfully processed items.
    /// This callback is only invoked for items where <see cref="GenResult{TModel}.IsSuccess"/> is <c>true</c>
    /// and <see cref="GenResult{TModel}.Value"/> is not <c>null</c>.
    /// </param>
    /// <remarks>
    /// This method automatically handles error reporting for failed <see cref="GenResult{TModel}"/> values
    /// by adding diagnostics to the <see cref="SourceProductionContext"/>. The <paramref name="renderAction">
    /// render action</paramref> is only called for successful results.
    /// </remarks>
    public static void Render<TModel>(
        this FluentStream<GenResult<TModel>> stream,
        Action<SourceProductionContext, TModel> renderAction)
    {
        var action = (Action<SourceProductionContext, GenResult<TModel>>)((spc, result) =>
        {
            if (!result.IsSuccess)
            {
                if (result.Error is { } error)
                {
                    spc.ReportDiagnostic(error);
                }
                return;
            }

            if (result.Value is not null)
            {
                renderAction(spc, result.Value);
            }
        });

        if (stream.IsSingle)
        {
            stream.Context.RegisterSourceOutput(stream.Single, action);
        }
        else
        {
            stream.Context.RegisterSourceOutput(stream.Values, action);
        }
    }
}
