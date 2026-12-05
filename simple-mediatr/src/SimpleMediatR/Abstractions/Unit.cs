namespace SimpleMediatR;

/// <summary>
/// Represents the completion of an operation without a response value.
/// </summary>
public readonly record struct Unit : IComparable<Unit>, IComparable
{
    private static readonly Unit s_value;

    /// <summary>
    /// Gets the default and only value of the unit type.
    /// </summary>
    public static ref readonly Unit Value => ref s_value;

    /// <summary>
    /// Gets a completed task containing the unit value.
    /// </summary>
    public static Task<Unit> Task { get; } =
        System.Threading.Tasks.Task.FromResult(s_value);

    /// <summary>
    /// Compares the current instance with another unit value.
    /// </summary>
    /// <param name="other">The unit value to compare with.</param>
    /// <returns>Zero, since all unit values are equivalent.</returns>
    public int CompareTo(Unit other) => 0;

    /// <inheritdoc />
    int IComparable.CompareTo(object? obj) => 0;

    /// <summary>
    /// Returns the hash code of the unit value.
    /// </summary>
    /// <returns>Zero, since all unit values are equivalent.</returns>
    public override int GetHashCode() => 0;

    /// <summary>
    /// Returns the string representation of the unit value.
    /// </summary>
    public override string ToString() => "()";

    /// <summary>
    /// Determines whether the left unit value is less than the right unit value.
    /// </summary>
    public static bool operator <(Unit left, Unit right) => false;

    /// <summary>
    /// Determines whether the left unit value is greater than the right unit value.
    /// </summary>
    public static bool operator >(Unit left, Unit right) => false;

    /// <summary>
    /// Determines whether the left unit value is less than or equal to the right unit value.
    /// </summary>
    public static bool operator <=(Unit left, Unit right) => true;

    /// <summary>
    /// Determines whether the left unit value is greater than or equal to the right unit value.
    /// </summary>
    public static bool operator >=(Unit left, Unit right) => true;
}
