using System;
using System.IO;
using System.Text.Json.Nodes;
using FluentAssertions;
using Snapper.Core;
using Snapper.Json;
using Xunit;

namespace Snapper.Internals.Tests.Json;

public class JsonSnapshotStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "SnapperStoreTests", Guid.NewGuid().ToString("N"));
    private readonly JsonSnapshotStore _store = new(SnapshotSettings.New());

    private string FilePath => Path.Combine(_directory, "snapshots.json");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    [Fact]
    public void StoredSnapshot_WithoutIds_CanBeReadBack()
    {
        var id = new SnapshotId(FilePath, null, null);
        var value = JsonNode.Parse("{\"Text\":\"äöü <&> 😀\",\"Number\":1.5}")!;

        _store.StoreSnapshot(new JsonSnapshot(id, value));

        _store.GetSnapshot(id)!.Value.ToJsonString().Should().Be(value.ToJsonString());
    }

    [Fact]
    public void StoreSnapshot_WithPrimaryId_KeepsOtherEntries()
    {
        _store.StoreSnapshot(new JsonSnapshot(new SnapshotId(FilePath, "First", null), JsonNode.Parse("1")!));
        _store.StoreSnapshot(new JsonSnapshot(new SnapshotId(FilePath, "Second", null), JsonNode.Parse("2")!));

        ReadFile().Should().Be("{\n  \"First\": 1,\n  \"Second\": 2\n}");
        _store.GetSnapshot(new SnapshotId(FilePath, "First", null))!.Value.ToJsonString().Should().Be("1");
    }

    [Fact]
    public void StoreSnapshot_WithPrimaryId_ReplacesExistingEntry()
    {
        var id = new SnapshotId(FilePath, "First", null);
        _store.StoreSnapshot(new JsonSnapshot(id, JsonNode.Parse("1")!));

        _store.StoreSnapshot(new JsonSnapshot(id, JsonNode.Parse("{\"a\":2}")!));

        ReadFile().Should().Be("{\n  \"First\": {\n    \"a\": 2\n  }\n}");
    }

    [Fact]
    public void StoreSnapshot_WithPrimaryAndSecondaryId_NestsEntries()
    {
        _store.StoreSnapshot(new JsonSnapshot(new SnapshotId(FilePath, "Test", "child1"), JsonNode.Parse("1")!));
        _store.StoreSnapshot(new JsonSnapshot(new SnapshotId(FilePath, "Test", "child2"), JsonNode.Parse("2")!));

        ReadFile().Should().Be("{\n  \"Test\": {\n    \"child1\": 1,\n    \"child2\": 2\n  }\n}");
        _store.GetSnapshot(new SnapshotId(FilePath, "Test", "child2"))!.Value.ToJsonString().Should().Be("2");
    }

    [Fact]
    public void StoreSnapshot_CreatesMissingDirectory()
    {
        var id = new SnapshotId(Path.Combine(_directory, "a", "b", "snapshots.json"), null, null);

        _store.StoreSnapshot(new JsonSnapshot(id, JsonNode.Parse("1")!));

        File.Exists(id.FilePath).Should().BeTrue();
    }

    [Fact]
    public void GetSnapshot_MissingFile_ReturnsNull()
    {
        _store.GetSnapshot(new SnapshotId(FilePath, null, null)).Should().BeNull();
    }

    [Fact]
    public void GetSnapshot_MissingEntries_ReturnsNull()
    {
        _store.StoreSnapshot(new JsonSnapshot(new SnapshotId(FilePath, "Test", "child"), JsonNode.Parse("1")!));

        _store.GetSnapshot(new SnapshotId(FilePath, "Other", null)).Should().BeNull();
        _store.GetSnapshot(new SnapshotId(FilePath, "Test", "other")).Should().BeNull();
    }

    private string ReadFile() => File.ReadAllText(FilePath).Replace("\r\n", "\n");
}
