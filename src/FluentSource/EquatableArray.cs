namespace FluentSource;

/// <summary>
/// A wrapper for <see cref="ImmutableArray{T}"/> that implements value equality.
/// <para>
/// Roslyn's default array equality compares references, which breaks Incremental Caching.
/// Use this struct when your Model contains lists of items.
/// </para>
/// </summary>
public readonly struct EquatableArray<T>(ImmutableArray<T> array) : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    /// <summary>
    /// Gets the underlying immutable array.
    /// </summary>
    public ImmutableArray<T> Array { get; } = array;

    /// <inheritdoc />
    /// <summary>
    /// Determines whether the specified <see cref="EquatableArray{T}"/> is equal to the current instance.
    /// </summary>
    /// <param name="other">The <see cref="EquatableArray{T}"/> to compare with the current instance.</param>
    /// <returns>true if the specified <see cref="EquatableArray{T}"/> is equal to the current instance; otherwise, false.</returns>
    public bool Equals(EquatableArray<T> other)
    {
        if (Array.IsDefault && other.Array.IsDefault) return true;
        if (Array.IsDefault || other.Array.IsDefault) return false;
        return Array.SequenceEqual(other.Array);
    }

    /// <inheritdoc />
    /// <summary>
    /// Determines whether the specified object is equal to the current instance.
    /// </summary>
    /// <param name="obj">The object to compare with the current instance.</param>
    /// <returns>true if the specified object is equal to the current instance; otherwise, false.</returns>
    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    /// <inheritdoc />
    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>A 32-bit signed integer that is the hash code for this instance.</returns>
    public override int GetHashCode()
    {
        if (Array.IsDefault) return 0;
        unchecked
        {
            var hash = 17;
            foreach (var item in Array)
            {
                hash = hash * 23 + (item?.GetHashCode() ?? 0);
            }

            return hash;
        }
    }

    /// <inheritdoc />
    /// <summary>
    /// Returns an enumerator that iterates through the collection.
    /// </summary>
    /// <returns>An enumerator that can be used to iterate through the collection.</returns>
    public IEnumerator<T> GetEnumerator()
    {
        IEnumerable<T> collection = Array.IsDefault ? ImmutableArray<T>.Empty : Array;
        return collection.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Implicitly converts an <see cref="ImmutableArray{T}"/> to an <see cref="EquatableArray{T}"/>
    /// </summary>
    /// <param name="array">The array to convert.</param>
    public static implicit operator EquatableArray<T>(ImmutableArray<T> array) => new(array);
    /// <summary>
    /// Implicitly converts an <see cref="EquatableArray{T}"/> to an <see cref="ImmutableArray{T}"/>
    /// </summary>
    /// <param name="eq">The equatable array to convert.</param>
    public static implicit operator ImmutableArray<T>(EquatableArray<T> eq) => eq.Array;
}
