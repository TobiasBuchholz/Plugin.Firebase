namespace Plugin.Firebase.IntegrationTests.Functions;

internal static class FunctionsAssertions
{
    internal static void ArrayItems(object? value)
    {
        var items = Assert.IsAssignableFrom<IList<object?>>(value);
        Assert.Equal(2, items.Count);
        var first = Assert.IsAssignableFrom<IDictionary<string, object?>>(items[0]);
        var second = Assert.IsAssignableFrom<IDictionary<string, object?>>(items[1]);
        Assert.Equal("first", first["title"]);
        Assert.Equal(1L, first["value"]);
        Assert.Equal("second", second["title"]);
        Assert.Equal(2L, second["value"]);
    }
}