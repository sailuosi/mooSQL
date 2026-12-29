using System.Text.RegularExpressions;
using FluentAssertions;
using mooSQL.data;
using mooSQL.data.model;
using mooSQL.Pure.Tests.TestHelpers;
using Xunit;

namespace mooSQL.Pure.Tests;

public class InsertMixedColumnsTests
{
    private static SQLBuilder Postgres(int batchSize = 200)
    {
        var kit = TestDatabaseHelper.UseSQL(TestDatabaseHelper.CreateTestDBInstance(DataBaseType.PostgreSQL));
        ((StepBuilder)kit.Inner).InsertValuesBatchSize = batchSize;
        return kit;
    }

    // 这些用例只生成简单列名、占位符和 NULL。逐位置核对真实参数，避免等宽错列也通过。
    private static IEnumerable<Dictionary<string, object?>> ReadRows(SQLCmd cmd, params string[] columns)
    {
        foreach (var segment in cmd.ExpandSegments())
        {
            var tuples = Regex.Matches(segment.sql, @"\(([^()]*)\)");
            tuples.Count.Should().BeGreaterThan(1);
            string[] Cells(int i) => tuples[i].Groups[1].Value.Split(',').Select(s => s.Trim()).ToArray();
            Cells(0).Should().Equal(columns);
            var used = new HashSet<string>();
            for (int i = 1; i < tuples.Count; i++)
            {
                var values = Cells(i);
                values.Length.Should().Be(columns.Length);
                var row = new Dictionary<string, object?>();
                for (int j = 0; j < columns.Length; j++)
                {
                    var token = values[j];
                    if (token.Equals("NULL", StringComparison.OrdinalIgnoreCase))
                        row.Add(columns[j], null);
                    else
                    {
                        token.Should().StartWith(":");
                        var key = token.Substring(1);
                        used.Add(key).Should().BeTrue();
                        row.Add(columns[j], segment.para.GetParameter(key).val);
                    }
                }
                yield return row;
            }
            used.Count.Should().Be(segment.para.Count);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingParent_InEitherOrder(bool reverse)
    {
        using var kit = Postgres();
        kit.setTable("demo");
        for (int i = 0; i < 2; i++)
        {
            if (i > 0) kit.newRow();
            kit.set("id", i).set("parent_id", (i == 0) == reverse ? (object)17 : null!);
        }
        var rows = ReadRows(kit.toInsert(), "id", "parent_id").ToArray();
        rows.Select(r => r["id"]).Should().Equal(0, 1);
        rows[reverse ? 0 : 1]["parent_id"].Should().Be(17);
        rows[reverse ? 1 : 0]["parent_id"].Should().BeNull();
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 3)]
    [InlineData(3, 2)]
    [InlineData(200, 1)]
    public void OnlyMiddleRowHasValue_AllSegmentsUseSameColumns(int batch, int segments)
    {
        using var kit = Postgres(batch);
        kit.setTable("demo");
        for (int i = 0; i < 5; i++)
        {
            if (i > 0) kit.newRow();
            kit.set("id", i);
            if (i == 2) kit.set("parent_id", 0);
        }
        var cmd = kit.toInsert();
        cmd.SegmentCount.Should().Be(segments);
        var rows = ReadRows(cmd, "id", "parent_id").ToArray();
        rows.Select(r => r["id"]).Should().Equal(0, 1, 2, 3, 4);
        rows.Select(r => r["parent_id"]).Should().Equal(new object?[] { null, null, 0, null, null });
    }

    [Theory]
    [InlineData(200, false, 1)]
    [InlineData(10, false, 9)]
    [InlineData(10, true, 9)]
    public void MixedHierarchy_87Rows_22Columns(int batch, bool reverse, int segments)
    {
        using var kit = Postgres(batch);
        var common = Enumerable.Range(0, 21).Select(n => "c" + n).ToArray();
        kit.setTable("demo");
        var ids = Enumerable.Range(0, 87).ToArray();
        if (reverse) Array.Reverse(ids);
        bool HasParent(int id) => id >= 6 && id < 21 || id >= 32;
        foreach (int id in ids)
        {
            if (id != ids[0]) kit.newRow();
            for (int j = 0; j < common.Length; j++) kit.set(common[j], id * 100 + j);
            if (HasParent(id)) kit.set("parent_id", id + 1);
        }
        var cmd = kit.toInsert();
        cmd.SegmentCount.Should().Be(segments);
        var rows = ReadRows(cmd, common.Append("parent_id").ToArray()).ToArray();
        rows.Length.Should().Be(87);
        rows.Count(r => r["parent_id"] == null).Should().Be(17);
        for (int i = 0; i < ids.Length; i++)
        {
            for (int j = 0; j < common.Length; j++) rows[i][common[j]].Should().Be(ids[i] * 100 + j);
            rows[i]["parent_id"].Should().Be(HasParent(ids[i]) ? ids[i] + 1 : (int?)null);
        }
    }

    [Fact]
    public void NonInsertableCellsAndEmptyRows_DoNotLeak()
    {
        using var kit = Postgres();
        kit.setTable("demo").newRow().set("id", 1).set("secret", "x", insertable: false)
            .set("label", "hidden", insertable: false).newRow()
            .set("label", "").set("id", 2).set("secret", "y", insertable: false).newRow();
        var rows = ReadRows(kit.toInsert(), "id", "label").ToArray();
        rows.Length.Should().Be(2);
        rows[0]["label"].Should().BeNull();
        rows[1]["label"].Should().Be("");
        rows[1]["id"].Should().Be(2);
    }

    [Fact]
    public void ExplicitNullAndIgnoredColumn()
    {
        using var kit = Postgres();
        kit.setTable("demo").set("id", 1).set("skip", null!).set("label", DBNull.Value)
            .newRow().set("id", 2).set("skip", null!).set("label", "kept");
        var rows = ReadRows(kit.toInsert(), "id", "label").ToArray();
        rows[0]["label"].Should().BeNull();
        rows[1]["label"].Should().Be("kept");
    }

    [Fact]
    public void BaseParametersAndLiterals_KeepSegmentMetadata()
    {
        using var kit = Postgres();
        var original = kit.Dialect.paramMaxSize;
        try
        {
            kit.Dialect.paramMaxSize = 4;
            kit.setTable("demo").prefix("/*start*/").subfix("/*end*/");
            kit.ps.Add("shared", 7);
            kit.set("id", 1).newRow().set("id", 2).set("score", "42", paramed: false)
                .newRow().set("id", 3).set("score", 99);
            var cmd = kit.toInsert();
            cmd.type.Should().Be(QueryType.Insert);
            cmd.TargetTable.Should().Be("demo");
            var segments = cmd.ExpandSegments().ToArray();
            segments.Length.Should().Be(2);
            segments[0].sql.Should().Contain("42").And.Contain("NULL");
            foreach (var segment in segments)
            {
                segment.sql.Should().StartWith("/*start*/").And.EndWith("/*end*/");
                segment.para.GetParameter("shared").val.Should().Be(7);
                segment.para.Count.Should().Be(3);
            }
        }
        finally { kit.Dialect.paramMaxSize = original; }
    }

    [Fact]
    public void TrailingEmptyRow_DoesNotDetermineColumns()
    {
        using var kit = Postgres();
        kit.setTable("demo").set("id", 8).newRow();
        ReadRows(kit.toInsert(), "id").Single()["id"].Should().Be(8);
    }

    [Theory]
    [InlineData(4, 2)]
    [InlineData(5, 1)]
    public void Budget_UsesActualParameterCount(int limit, int expected)
    {
        using var kit = Postgres();
        var original = kit.Dialect.paramMaxSize;
        try
        {
            kit.Dialect.paramMaxSize = limit;
            kit.setTable("demo").set("id", 1).newRow().set("id", 2).set("label", "b")
                .newRow().set("id", 3).set("label", "c");
            var cmd = kit.toInsert();
            cmd.SegmentCount.Should().Be(expected);
            foreach (var seg in cmd.ExpandSegments()) seg.para.Count.Should().BeLessThanOrEqualTo(limit);
            ReadRows(cmd, "id", "label").Select(r => r["id"]).Should().Equal(1, 2, 3);
        }
        finally { kit.Dialect.paramMaxSize = original; }
    }
}
