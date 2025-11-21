namespace FluentSource;

/// <summary>
/// Represents a LINQ-like data stream in the source generation pipeline that enables
/// efficient transformation and processing of source generation data with automatic caching.
/// </summary>
/// <typeparam name="T">
/// The type of data flowing through the stream. This can be any type, but for best results with
/// Roslyn's incremental generation, it should be immutable and properly implement value equality.
/// </typeparam>
/// <remarks>
/// <para>
/// <see cref="FluentStream{T}"/> is the core type in the FluentSource library, providing a fluent
/// interface for building source generation pipelines. It wraps Roslyn's incremental generator
/// APIs with a more ergonomic, LINQ-like syntax.
/// </para>
/// <para>
/// The stream can operate in two modes:
/// <list type="bullet">
///   <item><description><b>Multiple items</b>: Represents a sequence of values (wraps <see cref="IncrementalValuesProvider{T}"/>)</description></item>
///   <item><description><b>Single item</b>: Represents a single value (wraps <see cref="IncrementalValueProvider{T}"/>)</description></item>
/// </list>
/// </para>
/// </remarks>
public readonly struct FluentStream<T>
{
    // We store both possibilities. Since they are structs, this is cheap (no heap alloc).
    internal readonly IncrementalValuesProvider<T> Values;
    internal readonly IncrementalValueProvider<T> Single;

    /// <summary>
    /// Gets a value indicating whether this stream represents a single value (true)
    /// or multiple values (false).
    /// </summary>
    /// <value>
    /// <c>true</c> if this stream contains a single value; otherwise, <c>false</c> if it contains multiple values.
    /// </value>
    internal readonly bool IsSingle;

    internal readonly IncrementalGeneratorInitializationContext Context;

    // Constructor for "Many" items (standard stream)
    /// <summary>
    /// Initializes a new instance of the <see cref="FluentStream{T}"/> struct for multiple values.
    /// </summary>
    /// <param name="provider">The underlying values provider.</param>
    /// <param name="context">The generator initialization context.</param>
    /// <remarks>
    /// This constructor is used internally by the library to create streams that represent
    /// multiple values. Use <see cref="Source.FromSyntax"/> or <see cref="Source.From{T}(IncrementalGeneratorInitializationContext, IncrementalValuesProvider{T})"/>
    /// to create new streams.
    /// </remarks>
    internal FluentStream(IncrementalValuesProvider<T> provider, IncrementalGeneratorInitializationContext context)
    {
        Values = provider;
        Single = default;
        IsSingle = false;
        Context = context;
    }

    // Constructor for "Single" item (e.g. after Collect or from Compilation)
    // FIX: Store the single provider directly instead of hacking it into a Values provider.
    /// <summary>
    /// Initializes a new instance of the <see cref="FluentStream{T}"/> struct for a single value.
    /// </summary>
    /// <param name="provider">The underlying value provider.</param>
    /// <param name="context">The generator initialization context.</param>
    /// <remarks>
    /// This constructor is used internally by the library to create streams that represent
    /// a single value. Use <see cref="Source.From{T}(IncrementalGeneratorInitializationContext, IncrementalValueProvider{T})"/>
    /// to create new single-value streams.
    /// </remarks>
    internal FluentStream(IncrementalValueProvider<T> provider, IncrementalGeneratorInitializationContext context)
    {
        Values = default;
        Single = provider;
        IsSingle = true;
        Context = context;
    }

    /// <summary>
    /// Filters the stream.
    /// <para>Note: If called after .Collect(), this implicitly converts the single item back to a stream to allow filtering.</para>
    /// </summary>
    /// <summary>
    /// Filters the elements of the stream based on a predicate.
    /// </summary>
    /// <param name="predicate">A function to test each element for a condition.</param>
    /// <returns>A new <see cref="FluentStream{T}"/> that contains elements from the input stream that satisfy the condition.</returns>
    /// <remarks>
    /// <para>
    /// If this stream is in single-item mode (created with <see cref="Source.From{T}(IncrementalGeneratorInitializationContext, IncrementalValueProvider{T})">),
    /// calling this method will convert it to a multi-item stream. If the predicate returns <c>false</c> for the single item,
    /// the resulting stream will be empty.
    /// </para>
    /// <para>
    /// The predicate is called for each item in the stream. For optimal performance, keep the predicate simple and fast,
    /// as it may be called multiple times during the same generation pass.
    /// </para>
    /// </remarks>
    public FluentStream<T> Where(Func<T, bool> predicate)
    {
        if (IsSingle)
        {
            // If we filter a single item, we must convert it to a Values stream
            // so it can be "empty" if the predicate fails.
            // We use the Context.SyntaxProvider trick only here where strictly necessary.
            var filtered = Context.SyntaxProvider.CreateSyntaxProvider((_, _) => true, (_, _) => 0)
                .Combine(Single)
                .Select((pair, _) => pair.Right)
                .Where(predicate);

            return new FluentStream<T>(filtered, Context);
        }

        return new FluentStream<T>(Values.Where(predicate), Context);
    }

    /// <summary>
    /// Transforms elements in the stream.
    /// </summary>
    /// <summary>
    /// Transforms each element of the stream by invoking a transform function.
    /// </summary>
    /// <typeparam name="TResult">The type of the value returned by the transform function.</typeparam>
    /// <param name="transform">
    /// A transform function to apply to each element. The second parameter of the function represents a cancellation token
    /// that can be used to cancel the transformation.
    /// </param>
    /// <returns>
    /// A new <see cref="FluentStream{TResult}"/> whose elements are the result of invoking the transform function
    /// on each element of the source stream.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The transform function is called for each item in the stream. For optimal performance, keep the transform function
    /// simple and fast, as it may be called multiple times during the same generation pass.
    /// </para>
    /// <para>
    /// If you need to perform validation or handle errors during transformation, consider using
    /// <see cref="SelectResult{TResult}(Func{T, CancellationToken, GenResult{TResult}})"/> instead.
    /// </para>
    /// </remarks>
    public FluentStream<TResult> Select<TResult>(Func<T, CancellationToken, TResult> transform)
    {
        return IsSingle
            ? new FluentStream<TResult>(Single.Select(transform), Context)
            : new FluentStream<TResult>(Values.Select(transform), Context);
    }

    /// <summary>
    /// Transforms elements into a Result.
    /// </summary>
    /// <summary>
    /// Transforms each element of the stream by invoking a transform function that returns a <see cref="GenResult{TResult}"/>.
    /// </summary>
    /// <typeparam name="TResult">The type of the value returned by the transform function on success.</typeparam>
    /// <param name="transform">
    /// A transform function that returns a <see cref="GenResult{TResult}"/>. The second parameter of the function
    /// represents a cancellation token that can be used to cancel the transformation.
    /// </param>
    /// <returns>
    /// A new <see cref="FluentStream{GenResult{TResult}}"/> where each element is the result of invoking the transform function
    /// on each element of the source stream. Failed results will be reported as diagnostics.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This method is ideal for transformations that might fail and need to report errors. The transform function should return:
    /// <list type="bullet">
    ///   <item><description><see cref="GenResult{TResult}.Success(TResult)"/> for successful transformations</description></item>
    ///   <item><description><see cref="GenResult{TResult}.Fail(Diagnostic)"/> for failed transformations, with an appropriate diagnostic</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// When using the resulting stream with <see cref="FluentStreamExtensions.Render{TModel}(FluentStream{GenResult{TModel}}, Action{SourceProductionContext, TModel})">,
    /// failed results will be automatically reported as diagnostics and the render action will only be called for successful results.
    /// </para>
    /// </remarks>
    public FluentStream<GenResult<TResult>> SelectResult<TResult>(
        Func<T, CancellationToken, GenResult<TResult>> transform)
    {
        return IsSingle
            ? new FluentStream<GenResult<TResult>>(Single.Select(transform), Context)
            : new FluentStream<GenResult<TResult>>(Values.Select(transform), Context);
    }

    /// <summary>
    /// Combines the stream with the Compilation.
    /// </summary>
    /// <summary>
    /// Combines each element in the stream with the current <see cref="Compilation"/>.
    /// </summary>
    /// <returns>
    /// A new <see cref="FluentStream{ValueTuple{T, Compilation}}"/> where each element is a tuple containing
    /// the original element and the current <see cref="Compilation"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This method is useful when you need access to the <see cref="Compilation"/> in subsequent operations,
    /// such as when you need to resolve symbols or perform semantic analysis.
    /// </para>
    /// <para>
    /// The compilation is retrieved from the <see cref="IncrementalGeneratorInitializationContext.CompilationProvider">
    /// and is combined with each element in the stream. The resulting stream will have the same number of elements
    /// as the source stream, but each element will be a tuple containing both the original value and the compilation.
    /// </para>
    /// </remarks>
    public FluentStream<(T Value, Compilation Compilation)> CombineWithCompilation()
    {
        return IsSingle
            ? new FluentStream<(T, Compilation)>(Single.Combine(Context.CompilationProvider), Context)
            : new FluentStream<(T, Compilation)>(Values.Combine(Context.CompilationProvider), Context);
    }

    /// <summary>
    /// Combines the stream with another provider.
    /// </summary>
    /// <summary>
    /// Combines each element in the stream with a value from another provider.
    /// </summary>
    /// <typeparam name="TRight">The type of the right side value.</typeparam>
    /// <param name="other">The provider to combine with.</param>
    /// <returns>
    /// A new <see cref="FluentStream{ValueTuple{T, TRight}}"/> where each element is a tuple containing
    /// the original element and the value from the other provider.
    /// </returns>
    /// <remarks>
    /// <para>
    /// This method is useful for combining data from different sources in your pipeline. The <paramref name="other">
    /// provider</paramref> is combined with each element in the stream, similar to a cross join in LINQ.
    /// </para>
    /// <para>
    /// If the source stream is empty, the resulting stream will also be empty. If the <paramref name="other">
    /// provider</paramref> changes, all elements in the stream will be re-evaluated.
    /// </para>
    /// <para>
    /// For combining with the compilation, consider using <see cref="CombineWithCompilation"/> instead.
    /// </para>
    /// </remarks>
    public FluentStream<(T Left, TRight Right)> Combine<TRight>(IncrementalValueProvider<TRight> other)
    {
        return IsSingle
            ? new FluentStream<(T, TRight)>(Single.Combine(other), Context)
            : new FluentStream<(T, TRight)>(Values.Combine(other), Context);
    }

    /// <summary>
    /// Combines this stream with another Single-Value FluentStream.
    /// <para>The 'other' stream must be a Single value (e.g. result of .Collect() or .From(Compilation)).</para>
    /// </summary>
    public FluentStream<(T Left, TRight Right)> Combine<TRight>(FluentStream<TRight> other)
    {
        if (!other.IsSingle)
        {
            // Roslyn limitation: You cannot combine Many-to-Many streams directly (Cartesian product).
            // You must Collect() the right side first.
            throw new InvalidOperationException(
                "Cannot Combine with a multi-value stream. Call .Collect() on the argument stream first.");
        }

        if (IsSingle)
        {
            // Single + Single = Single
            return new FluentStream<(T, TRight)>(Single.Combine(other.Single), Context);
        }

        // Many + Single = Many
        return new FluentStream<(T, TRight)>(Values.Combine(other.Single), Context);
    }
}
