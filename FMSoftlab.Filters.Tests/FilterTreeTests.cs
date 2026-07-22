using FMSoftlab.Filters;
using Newtonsoft.Json;

namespace FMSoftlab.Filters.Tests;

public class FilterItemTests
{
    // ─── Constructor ────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_SetsProperties()
    {
        var item = new FilterItem(FilterItemType.Equal, "Name", "Alice");

        Assert.Equal(FilterItemType.Equal, item.Type);
        Assert.Equal("Name", item.Field);
        Assert.Equal("Alice", item.Value);
        Assert.NotNull(item.Items);
        Assert.Empty(item.Items);
    }

    [Fact]
    public void Constructor_InitialisesEmptyItemsList()
    {
        var item = new FilterItem(FilterItemType.And, "And", "And");

        Assert.NotNull(item.Items);
        Assert.Empty(item.Items);
    }

    // ─── And() / Or() ───────────────────────────────────────────────────────

    [Fact]
    public void And_AddsAndGroupToItems()
    {
        var root = new FilterItem(FilterItemType.And, "And", "And");
        var child = root.And();

        Assert.Single(root.Items);
        Assert.IsType<FilterGroupAnd>(root.Items[0]);
        Assert.IsType<FilterGroupAnd>(child);
    }

    [Fact]
    public void Or_AddsOrGroupToItems()
    {
        var root = new FilterItem(FilterItemType.Or, "Or", "Or");
        var child = root.Or();

        Assert.Single(root.Items);
        Assert.IsType<FilterGroupOr>(root.Items[0]);
        Assert.IsType<FilterGroupOr>(child);
    }

    // ─── Equal() ────────────────────────────────────────────────────────────

    [Fact]
    public void Equal_AddsEqualItemAndReturnsParent()
    {
        var root = new FilterGroupAnd();
        var returned = root.Equal("Age", "30");

        Assert.Same(root, returned);          // fluent – returns this
        Assert.Single(root.Items);
        Assert.IsType<FilterItemEqual>(root.Items[0]);
        Assert.Equal("Age", root.Items[0].Field);
        Assert.Equal("30", root.Items[0].Value);
    }

    [Fact]
    public void Equal_MultipleCallsChain()
    {
        var root = new FilterGroupAnd();
        root.Equal("A", "1").Equal("B", "2");

        Assert.Equal(2, root.Items.Count);
        Assert.Equal("A", root.Items[0].Field);
        Assert.Equal("B", root.Items[1].Field);
    }

    // ─── FromJson() ─────────────────────────────────────────────────────────

    [Fact]
    public void FromJson_NullInput_ReturnsNull()
    {
        var result = FilterItem.FromJson(null!);
        Assert.Null(result);
    }

    [Fact]
    public void FromJson_EmptyString_ReturnsNull()
    {
        var result = FilterItem.FromJson("");
        Assert.Null(result);
    }

    [Fact]
    public void FromJson_WhitespaceString_ReturnsNull()
    {
        var result = FilterItem.FromJson("   ");
        Assert.Null(result);
    }

    [Fact]
    public void FromJson_ValidJson_DeserializesItem()
    {
        var json = JsonConvert.SerializeObject(new
        {
            Type = FilterItemType.Equal,
            Field = "Country",
            Value = "GR",
            Items = Array.Empty<object>()
        });

        var result = FilterItem.FromJson(json);

        Assert.NotNull(result);
        Assert.Equal(FilterItemType.Equal, result.Type);
        Assert.Equal("Country", result.Field);
        Assert.Equal("GR", result.Value);
    }

    [Fact]
    public void FromJson_ValidNestedJson_DeserializesTree()
    {
        var json = JsonConvert.SerializeObject(new
        {
            Type = FilterItemType.And,
            Field = "And",
            Value = "And",
            Items = new[]
            {
                new { Type = FilterItemType.Equal, Field = "Name", Value = "Bob", Items = Array.Empty<object>() }
            }
        });

        var result = FilterItem.FromJson(json);

        Assert.NotNull(result);
        Assert.Equal(FilterItemType.And, result.Type);
        Assert.Single(result.Items);
        Assert.Equal("Name", result.Items[0].Field);
    }
}

// ─── Subclass tests ─────────────────────────────────────────────────────────

public class FilterGroupAndTests
{
    [Fact]
    public void FilterGroupAnd_HasCorrectType()
    {
        var g = new FilterGroupAnd();
        Assert.Equal(FilterItemType.And, g.Type);
    }

    [Fact]
    public void FilterGroupAnd_FieldAndValueAreAnd()
    {
        var g = new FilterGroupAnd();
        Assert.Equal("And", g.Field);
        Assert.Equal("And", g.Value);
    }
}

public class FilterGroupOrTests
{
    [Fact]
    public void FilterGroupOr_HasCorrectType()
    {
        var g = new FilterGroupOr();
        Assert.Equal(FilterItemType.Or, g.Type);
    }

    [Fact]
    public void FilterGroupOr_FieldAndValueAreOr()
    {
        var g = new FilterGroupOr();
        Assert.Equal("Or", g.Field);
        Assert.Equal("Or", g.Value);
    }
}

public class FilterItemEqualTests
{
    [Fact]
    public void FilterItemEqual_HasCorrectType()
    {
        var item = new FilterItemEqual("Score", "100");
        Assert.Equal(FilterItemType.Equal, item.Type);
    }

    [Fact]
    public void FilterItemEqual_SetsFieldAndValue()
    {
        var item = new FilterItemEqual("Score", "100");
        Assert.Equal("Score", item.Field);
        Assert.Equal("100", item.Value);
    }
}
