using FluentAssertions;
using mooSQL.data;
using Xunit;

namespace TestMooSQL.src;

/// <summary>
/// MySQL：whereIn / whereNotIn / whereBetween + DataFam —— 精确 SQL（默认发射）。
/// </summary>
public class MySqlWhereInDataFamTypedTests
{
    static DBInstance Db() => DBTest.useMySQLDB();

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
            .whereNotIn("id", WhereInDataFamTypedFixtures.GuidStrings, DataFam.Guid)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE id NOT IN (" +
            WhereInDataFamTypedFixtures.QuotedGuidLiteral(WhereInDataFamTypedFixtures.Guid1) + "," +
            WhereInDataFamTypedFixtures.QuotedGuidLiteral(WhereInDataFamTypedFixtures.Guid2) + ")");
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
    public void WhereIn_Boolean_ExactSql_QuotedTrueFalse()
    {
        // 默认发射：bool → ToString → valueToSQLString → 'True'/'False'
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("b", new object[] { true, false }, DataFam.Boolean)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE b IN ('True','False')");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_UnsafeVarChar_ExactSql_WithTypedParam()
    {
        const string unsafeVal = "a b;drop";
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("name", new[] { unsafeVal }, DataFam.VarChar)
            .toSelect();

        var sql = WhereInDataFamTypedFixtures.SqlOf(cmd);
        // 参数名含动态后缀，精确匹配占位形态
        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE name IN (?whin_0_0_0)");
        var p = cmd.para.value.Values.Should().ContainSingle().Subject;
        p.val.Should().Be(unsafeVal);
        p.dataType.Should().Be(DataFam.VarChar);
    }

    [Fact]
    public void WhereBetween_Int_ExactSql_OrParams()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereBetween("n", 1, 10, DataFam.Int32)
            .toSelect();

        // 默认方言两端字面量 → BETWEEN 1 AND 10
        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE n BETWEEN 1 AND 10");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }
}
