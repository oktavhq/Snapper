using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Snapper.Json;
using Xunit;

namespace Snapper.Internals.Tests.Json
{
    public class JsonSnapshotSanitiserTests
    {
        private readonly JsonSnapshotSanitiser _sanitiser;

        public JsonSnapshotSanitiserTests()
        {
            _sanitiser = new JsonSnapshotSanitiser(SnapshotSettings.New());
            AssertionOptions.AssertEquivalencyUsing(opt => opt.ComparingByMembers<JsonElement>());
        }

        [Fact]
        public void SimpleJsonObjectTest()
        {
            var sanitisedObject = _sanitiser.SanitiseSnapshot(new
            {
                Key = "Value"
            });

            JsonNode.DeepEquals(sanitisedObject, JsonSerializer.SerializeToNode(new
            {
                Key = "Value"
            })).Should().BeTrue();
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2.1)]
        [InlineData(true)]
        [InlineData('a')]
        [InlineData("string")]
        public void PrimitivesTest(object obj)
        {
            var sanitisedObject = _sanitiser.SanitiseSnapshot(obj);

            JsonNode.DeepEquals(sanitisedObject, JsonSerializer.SerializeToNode(obj)).Should().BeTrue();
        }

        [Fact]
        public void ValidJsonStringTest()
        {
            var sanitisedObject = _sanitiser.SanitiseSnapshot("{ " +
                                                              "\"Key\" : \"value\"" +
                                                              "}");

            JsonNode.DeepEquals(sanitisedObject, JsonSerializer.SerializeToNode(new
            {
                Key = "value"
            })).Should().BeTrue();
        }

        [Fact]
        public void InvalidJsonStringTest()
        {
            var sanitisedObject = _sanitiser.SanitiseSnapshot("{ " + "\"Key\" : \"value\"");

            JsonNode.DeepEquals(sanitisedObject, JsonSerializer.SerializeToNode("{ \"Key\" : \"value\"")).Should().BeTrue();
        }

        [Fact]
        public void MalformedJsonStringTest()
        {
            var sanitisedObject = _sanitiser.SanitiseSnapshot("{ " +
                                                              "\"Key\" ======== \"value\"" +
                                                              "}");

            JsonNode.DeepEquals(sanitisedObject, JsonSerializer.SerializeToNode("{ " +
                "\"Key\" ======== \"value\"" +
                "}")).Should().BeTrue();
        }

        [Theory]
        [InlineData("123", "123")]
        [InlineData("true", "true")]
        [InlineData("[1,2]", "[1,2]")]
        [InlineData("{\"a\":{\"b\":[1,null]}}", "{\"a\":{\"b\":[1,null]}}")]
        [InlineData(@"""quoted""", @"""quoted""")]
        public void JsonLookingStringIsParsedAsJson(string snapshot, string expectedJson)
        {
            var sanitisedObject = _sanitiser.SanitiseSnapshot(snapshot);

            JsonNode.DeepEquals(sanitisedObject, JsonNode.Parse(expectedJson)).Should().BeTrue();
        }

        [Theory]
        [InlineData("plain text")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("{ \"a\": ")]
        [InlineData("01")]
        public void NonJsonStringIsKeptAsString(string snapshot)
        {
            var sanitisedObject = _sanitiser.SanitiseSnapshot(snapshot);

            JsonNode.DeepEquals(sanitisedObject, JsonValue.Create(snapshot)).Should().BeTrue();
        }

        [Fact]
        public void NullJsonString_Throws()
        {
            // Current behaviour: "null" is valid JSON but yields no node, so it throws
            // instead of falling back to the plain string.
            var act = () => _sanitiser.SanitiseSnapshot("null");

            act.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void JsonNodeIsReturnedAsIs()
        {
            var node = JsonNode.Parse("{\"a\":1}")!;

            _sanitiser.SanitiseSnapshot(node).Should().BeSameAs(node);
        }
    }
}
