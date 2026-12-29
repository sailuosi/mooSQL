using FluentAssertions;
using mooSQL.data;
using mooSQL.Pure.Tests.TestHelpers;
using Xunit;

namespace mooSQL.Pure.Tests;

[Collection("SQLiteIntegration")]
public class RepoInsertMixedColumnsTests : IClassFixture<SQLiteTestFixture>
{
    private readonly DBInstance _db;

    [SooTable("mixed_insert")]
    public class Entry
    {
        [SooColumn("id", IsPrimaryKey = true)] public int Id { get; set; }
        [SooColumn("name")] public string? Name { get; set; }
        [SooColumn("branch")] public string? Branch { get; set; }
        [SooColumn("parent_id")] public int? ParentId { get; set; }
    }

    public RepoInsertMixedColumnsTests(SQLiteTestFixture fixture)
    {
        _db = fixture.Db;
        fixture.ExecuteSql("CREATE TABLE IF NOT EXISTS mixed_insert (id INTEGER PRIMARY KEY, " +
            "name TEXT DEFAULT 'default-name', branch TEXT DEFAULT 'default-branch', parent_id INTEGER)");
        fixture.ExecuteSql("DELETE FROM mixed_insert");
    }

    [Fact]
    public void EqualWidthDifferentColumns_CannotShiftValues()
    {
        var repo = _db.useRepo<Entry>();
        repo.BatchOptions.Mode = BatchWriteMode.MultiValues;
        repo.InsertRange(new[] {
            new Entry { Id = 1, Name = "N1" },
            new Entry { Id = 2, Branch = "B2" },
            new Entry { Id = 3, Name = "N3" }
        }).Should().Be(3);
        repo.GetById(2).Should().BeEquivalentTo(new Entry { Id = 2, Branch = "B2" });
        repo.GetById(1).Should().BeEquivalentTo(new Entry { Id = 1, Name = "N1" });
        repo.GetById(3).Should().BeEquivalentTo(new Entry { Id = 3, Name = "N3" });
    }

    [Theory]
    [InlineData(31, false)]
    [InlineData(32, false)]
    [InlineData(33, false)]
    [InlineData(32, true)]
    [InlineData(87, false)]
    public void MixedParentIds_ThresholdAndUnitOfWork(int count, bool unitOfWork)
    {
        var repo = _db.useRepo<Entry>();
        var entries = Enumerable.Range(0, count).Select(i => new Entry {
            Id = i + 1, ParentId = i >= 6 && i < 21 || i >= 32 ? i : null,
            Name = i % 2 == 0 ? "row" + i : null
        }).ToArray();
        if (unitOfWork)
        {
            using var work = _db.useWork();
            work.InsertRange(entries);
            work.Commit();
        }
        else
        {
            repo.BatchOptions.InsertBatchSize = 10;
            repo.InsertRange(entries).Should().Be(count);
        }
        foreach (var entry in entries)
        {
            var stored = repo.GetById(entry.Id);
            stored.ParentId.Should().Be(entry.ParentId);
            stored.Name.Should().Be(count < 32 && entry.Name == null ? "default-name" : entry.Name);
            stored.Branch.Should().Be("default-branch");
        }
    }

    [Fact]
    public void EmptyAndSingleRow_KeepDefaults()
    {
        var repo = _db.useRepo<Entry>();
        repo.InsertRange(Array.Empty<Entry>()).Should().Be(0);
        repo.InsertRange(new[] { new Entry { Id = 1 } }).Should().Be(1);
        repo.GetById(1).Name.Should().Be("default-name");
    }

    [Fact]
    public void ExplicitNull_OverridesDefault()
    {
        using var kit = _db.useSQL();
        kit.configSetNull(UpdateSetNullOption.AsDBNull);
        kit.setTable("mixed_insert").set("id", 1).set("name", null!)
            .newRow().set("id", 2).set("name", DBNull.Value).doInsert();
        _db.useRepo<Entry>().GetById(1).Name.Should().BeNull();
        _db.useRepo<Entry>().GetById(2).Name.Should().BeNull();
    }

    [Fact]
    public void LaterSegmentConflict_RollsBackEarlierSegment()
    {
        using var kit = _db.useSQL();
        ((StepBuilder)kit.Inner).InsertValuesBatchSize = 2;
        kit.setTable("mixed_insert").set("id", 1)
            .newRow().set("id", 2).set("name", "N2")
            .newRow().set("id", 1).set("name", "duplicate");
        var cmd = kit.toInsert();
        cmd.SegmentCount.Should().Be(2);
        kit.beginTransaction();
        try
        {
            Action write = () => kit.exeNonQuery(cmd);
            write.Should().Throw<Exception>().WithMessage("*UNIQUE*");
        }
        finally { if (kit.InTransaction) kit.rollback(); }
        using var read = _db.useSQL();
        read.from("mixed_insert").count().Should().Be(0);
    }
}
