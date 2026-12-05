namespace SimpleMediatR.Tests.Compatibility;

public sealed class UnitCompatibilityTests
{
    [Fact]
    public void ValueShouldEqualDefaultUnit()
    {
        // Arrange
        var expected = default(Unit);

        // Act
        var result = Unit.Value;

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task TaskShouldReturnUnitValueAsync()
    {
        // Act
        var result = await Unit.Task;

        // Assert
        Assert.Equal(Unit.Value, result);
    }

    [Fact]
    public void TaskShouldBeCompletedSuccessfully()
    {
        // Act
        var task = Unit.Task;

        // Assert
        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void TaskShouldReuseCompletedTaskInstance()
    {
        // Act
        var firstTask = Unit.Task;
        var secondTask = Unit.Task;

        // Assert
        Assert.Same(firstTask, secondTask);
    }

    [Fact]
    public void EqualsShouldReturnTrueForAllUnitValues()
    {
        // Arrange
        var first = new Unit();
        var second = default(Unit);

        // Act
        var result = first.Equals(second);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void EqualityOperatorShouldReturnTrueForAllUnitValues()
    {
        // Arrange
        var first = new Unit();
        var second = default(Unit);

        // Act
        var result = first == second;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void InequalityOperatorShouldReturnFalseForAllUnitValues()
    {
        // Arrange
        var first = new Unit();
        var second = default(Unit);

        // Act
        var result = first != second;

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void CompareToShouldReturnZeroForUnitValues()
    {
        // Arrange
        var first = new Unit();
        var second = default(Unit);

        // Act
        var result = first.CompareTo(second);

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void CompareToShouldSupportNonGenericComparable()
    {
        // Arrange
        IComparable comparable = Unit.Value;

        // Act
        var result = comparable.CompareTo(Unit.Value);

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void GetHashCodeShouldReturnZero()
    {
        // Act
        var result = Unit.Value.GetHashCode();

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void ToStringShouldReturnEmptyTupleRepresentation()
    {
        // Act
        var result = Unit.Value.ToString();

        // Assert
        Assert.Equal("()", result);
    }

    [Fact]
    public void ValueShouldSupportReadOnlyReference()
    {
        // Act
        ref readonly var result = ref Unit.Value;

        // Assert
        Assert.Equal(default(Unit), result);
    }

    [Fact]
    public void LessThanOperatorShouldReturnFalse()
    {
        // Arrange
        var first = new Unit();
        var second = default(Unit);

        // Act
        var result = first < second;

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void GreaterThanOperatorShouldReturnFalse()
    {
        // Arrange
        var first = new Unit();
        var second = default(Unit);

        // Act
        var result = first > second;

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void LessThanOrEqualOperatorShouldReturnTrue()
    {
        // Arrange
        var first = new Unit();
        var second = default(Unit);

        // Act
        var result = first <= second;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void GreaterThanOrEqualOperatorShouldReturnTrue()
    {
        // Arrange
        var first = new Unit();
        var second = default(Unit);

        // Act
        var result = first >= second;

        // Assert
        Assert.True(result);
    }
}
