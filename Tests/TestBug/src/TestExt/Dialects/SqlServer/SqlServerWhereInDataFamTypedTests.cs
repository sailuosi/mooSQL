using FluentAssertions;
using mooSQL.data;
using Xunit;

namespace TestMooSQL.src;

/// <summary>
/// SqlServer：whereIn / whereNotIn / whereBetween + DataFam —— 精确 SQL（默认发射）。
/// </summary>
public class SqlServerWhereInDataFamTypedTests
{
    static DBInstance Db() => DBTest.useMSSQLDB();

    [Fact]
    public void WhereIn_Guid_ExactSql_QuotedLiterals()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("id", WhereInDataFamTypedFixtures.GuidStrings, DataFam.Guid)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE id IN (" +
            WhereInDataFamTypedFixtures.QuotedGuidLiteral(WhereInDataFamTypedFixtures.Guid1) + "," +
            WhereInDataFamTypedFixtures.QuotedGuidLiteral(WhereInDataFamTypedFixtures.Guid2) + ")");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereNotIn_Guid_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereNotIn("id", new[] { WhereInDataFamTypedFixtures.Guid1.ToString("D") }, DataFam.Guid)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE id NOT IN (" +
            WhereInDataFamTypedFixtures.QuotedGuidLiteral(WhereInDataFamTypedFixtures.Guid1) + ")");
    }

    [Fact]
    public void WhereIn_Int_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("n", new object[] { 42, -100 }, DataFam.Int32)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE n IN (42,-100)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereBetween_Int_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereBetween("n", 1, 10, DataFam.Int32)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE n BETWEEN 1 AND 10");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_UnsafeNVarChar_ExactSql_WithTypedParam()
    {
        const string unsafeVal = "x y'z";
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("name", new[] { unsafeVal }, DataFam.NVarChar)
            .toSelect();

        var sql = WhereInDataFamTypedFixtures.SqlOf(cmd);
        sql.Should().MatchRegex(@"^SELECT \* FROM t WHERE name IN \(@\w+\)$");
        var p = cmd.para.value.Values.Should().ContainSingle().Subject;
        p.val.Should().Be(unsafeVal);
        p.dataType.Should().Be(DataFam.NVarChar);
    }
}
