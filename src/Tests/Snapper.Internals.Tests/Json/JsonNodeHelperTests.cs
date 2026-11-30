using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using FluentAssertions;
using Snapper.Json;
using Xunit;

namespace Snapper.Internals.Tests.Json;

// Pins the exact JSON text Snapper writes for common value types. A System.Text.Json
// update that changes any of this changes every stored snapshot of its users.
public class JsonNodeHelperTests
{
    private enum Colour
    {
        Red,
        Green
    }

    public static IEnumerable<object[]> SerialisationCases()
    {
        // Numbers
        yield return new object[] { 1, "1" };
        yield return new object[] { 2.5, "2.5" };
        yield return new object[] { 1.0, "1" };
        yield return new object[] { 0.1 + 0.2, "0.30000000000000004" };
        yield return new object[] { 12.50m, "12.50" };
        yield return new object[] { 1234567890123456789L, "1234567890123456789" };

        // Primitives
        yield return new object[] { true, "true" };
        yield return new object[] { "text", "\"text\"" };
        yield return new object[] { Colour.Green, "1" };
        yield return new object[] { Guid.Parse("d3b07384-d9a0-4c9b-8b4e-6f1c4b3e5a11"), "\"d3b07384-d9a0-4c9b-8b4e-6f1c4b3e5a11\"" };

        // Dates and times
        yield return new object[] { new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), "\"2020-01-02T03:04:05Z\"" };
        yield return new object[] { new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(1234567), "\"2020-01-02T03:04:05.1234567Z\"" };
        yield return new object[] { new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)), @"""2020-01-02T03:04:05\u002B02:00""" };
        yield return new object[] { new DateOnly(2020, 1, 2), "\"2020-01-02\"" };
        yield return new object[] { new TimeOnly(3, 4, 5), "\"03:04:05\"" };
        yield return new object[] { new TimeSpan(1, 2, 3), "\"01:02:03\"" };

        // Escaping
        yield return new object[] { "äöü", @"""\u00E4\u00F6\u00FC""" };
        yield return new object[] { "<>&'+", @"""\u003C\u003E\u0026\u0027\u002B""" };
        yield return new object[] { "a\nb\t\"c\"\\", @"""a\nb\t\u0022c\u0022\\""" };
        yield return new object[] { "😀", @"""\uD83D\uDE00""" };

        // Structures
        yield return new object[] { Array.Empty<int>(), "[]" };
        yield return new object[] { new { }, "{}" };
        yield return new object[] { new[] { 1, 2 }, "[\n  1,\n  2\n]" };
        yield return new object[]
        {
            new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 },
            "{\n  \"b\": 2,\n  \"a\": 1\n}"
        };
        yield return new object[]
        {
            new { Name = "x", Age = (int?)null, Tags = new[] { "a", "b" }, Child = new { Id = 1 } },
            "{\n  \"Name\": \"x\",\n  \"Age\": null,\n  \"Tags\": [\n    \"a\",\n    \"b\"\n  ],\n  \"Child\": {\n    \"Id\": 1\n  }\n}"
        };
    }

    [Theory]
    [MemberData(nameof(SerialisationCases))]
    public void FromObject_ToString_WritesExpectedJson(object value, string expectedJson)
    {
        var json = JsonNodeHelper.FromObject(value, SnapshotSettings.New());

        JsonNodeHelper.ToString(json).Replace("\r\n", "\n").Should().Be(expectedJson);
    }

    [Fact]
    public void FromObject_Null_Throws()
    {
        // Current behaviour: a null snapshot is not supported.
        var act = () => JsonNodeHelper.FromObject(null, SnapshotSettings.New());

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void FromObject_JsonNode_IsReturnedAsIs()
    {
        var node = JsonNode.Parse("{\"a\":1}")!;

        JsonNodeHelper.FromObject(node, SnapshotSettings.New()).Should().BeSameAs(node);
    }

    [Theory]
    [InlineData("{\"a\":1,\"b\":2}", "{\"b\":2,\"a\":1}", true)]
    [InlineData("{\"a\":{\"b\":[1,2]}}", "{\"a\":{\"b\":[1,2]}}", true)]
    [InlineData(@"""\u00E4""", "\"ä\"", true)]
    [InlineData("[1,2]", "[2,1]", false)]
    [InlineData("{\"a\":1}", "{\"a\":2}", false)]
    [InlineData("{\"a\":null}", "{}", false)]
    [InlineData("1", "\"1\"", false)]
    [InlineData("true", "\"true\"", false)]
    [InlineData("1", "1", true)]
    public void JsonEquals_ComparesStructureAndValues(string left, string right, bool expected)
    {
        var settings = SnapshotSettings.New();

        var result = JsonNodeHelper.JsonEquals(
            JsonNodeHelper.ParseFromString(left, settings),
            JsonNodeHelper.ParseFromString(right, settings));

        result.Should().Be(expected);
    }
}
