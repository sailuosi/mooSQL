using System;
using FluentAssertions;
using mooSQL.data;
using Xunit;

namespace TestMooSQL.src;

/// <summary>
/// PostgreSQL：whereIn / whereNotIn / whereBetween + DataFam —— 精确 SQL（数值 / 日期时间 / 布尔 / UUID）。
/// </summary>
public class PostgreSQLWhereInDataFamTypedTests
{
    static DBInstance Db() => DBTest.usePostgreSQLDB();

    #region Numeric

    [Fact]
    public void WhereIn_Int32_ExactSql()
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
    public void WhereIn_Int32_FromStrings_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("n", new[] { "42", "-100" }, DataFam.Int32)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE n IN (42,-100)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_Double_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("x", new object[] { 3.14d, 1.23e-4d }, DataFam.Double)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE x IN (3.14,0.000123)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_Decimal_ExactSql_WithNumericCast()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("x", new object[] { 123.456789m }, DataFam.Decimal)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE x IN (123.456789::numeric)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereBetween_Int32_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereBetween("n", 1, 10, DataFam.Int32)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE n BETWEEN 1 AND 10");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    #endregion

    #region Boolean

    [Fact]
    public void WhereIn_Boolean_ExactSql_TrueFalseKeywords()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("b", new object[] { true, false }, DataFam.Boolean)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE b IN (TRUE,FALSE)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_Boolean_FromStringAliases_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("b", new[] { "yes", "off" }, DataFam.Boolean)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE b IN (TRUE,FALSE)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereBetween_Boolean_ExactSql()
    {
        // 布尔 BETWEEN 少见，但仍验证字面量拼装
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereBetween("b", false, true, DataFam.Boolean)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE b BETWEEN FALSE AND TRUE");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    #endregion

    #region Date / Time / Timestamp

    [Fact]
    public void WhereIn_Date_ExactSql()
    {
        var d = new DateTime(2026, 12, 8);
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("d", new object[] { d }, DataFam.Date)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE d IN ('2026-12-08'::date)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_Date_FromIsoString_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("d", new[] { "2026-12-08" }, DataFam.Date)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE d IN ('2026-12-08'::date)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_DateTime_ExactSql_Timestamp()
    {
        var dt = new DateTime(2026, 12, 8, 10, 30, 0, DateTimeKind.Unspecified);
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("ts", new object[] { dt }, DataFam.DateTime)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE ts IN ('2026-12-08 10:30:00'::timestamp)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_DateTimeOffset_ExactSql_Timestamptz()
    {
        var dto = new DateTimeOffset(2026, 12, 8, 10, 30, 0, TimeSpan.FromHours(8));
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("ts", new object[] { dto }, DataFam.DateTimeOffset)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE ts IN ('2026-12-08 10:30:00+08:00'::timestamptz)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_Time_ExactSql()
    {
        var t = new TimeSpan(10, 30, 0);
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("tm", new object[] { t }, DataFam.Time)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE tm IN ('10:30:00'::time)");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereBetween_Date_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereBetween("d", "2026-12-01", "2026-12-08", DataFam.Date)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE d BETWEEN '2026-12-01'::date AND '2026-12-08'::date");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereBetween_DateTime_ExactSql()
    {
        var lo = new DateTime(2026, 12, 8, 10, 0, 0);
        var hi = new DateTime(2026, 12, 8, 10, 30, 0);
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereBetween("ts", lo, hi, DataFam.DateTime)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE ts BETWEEN '2026-12-08 10:00:00'::timestamp AND '2026-12-08 10:30:00'::timestamp");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    #endregion

    #region UUID / Guid

    [Fact]
    public void WhereIn_Guid_ExactSql_UuidCast()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("id", WhereInDataFamTypedFixtures.GuidStrings, DataFam.Guid)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE id IN (" +
            WhereInDataFamTypedFixtures.PgUuidLiteral(WhereInDataFamTypedFixtures.Guid1) + "," +
            WhereInDataFamTypedFixtures.PgUuidLiteral(WhereInDataFamTypedFixtures.Guid2) + ")");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereNotIn_Guid_ExactSql_UuidCast()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereNotIn("id", WhereInDataFamTypedFixtures.GuidStrings, DataFam.Guid)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE id NOT IN (" +
            WhereInDataFamTypedFixtures.PgUuidLiteral(WhereInDataFamTypedFixtures.Guid1) + "," +
            WhereInDataFamTypedFixtures.PgUuidLiteral(WhereInDataFamTypedFixtures.Guid2) + ")");
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereBetween_Guid_ExactSql_UuidCast()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereBetween(
                "id",
                WhereInDataFamTypedFixtures.Guid1.ToString("D"),
                WhereInDataFamTypedFixtures.Guid2.ToString("D"),
                DataFam.Guid)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE id BETWEEN " +
            WhereInDataFamTypedFixtures.PgUuidLiteral(WhereInDataFamTypedFixtures.Guid1) +
            " AND " +
            WhereInDataFamTypedFixtures.PgUuidLiteral(WhereInDataFamTypedFixtures.Guid2));
        WhereInDataFamTypedFixtures.AssertNoParameters(cmd);
    }

    [Fact]
    public void WhereIn_Guid_Invalid_ExactSql_1Eq2()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("id", new[] { "not-a-guid" }, DataFam.Guid)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd, "SELECT * FROM t WHERE 1=2");
    }

    [Fact]
    public void WhereBetween_Guid_Invalid_ExactSql_1Eq2()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereBetween("id", "bad-min", "bad-max", DataFam.Guid)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd, "SELECT * FROM t WHERE 1=2");
    }

    [Fact]
    public void WhereIn_Guid_WithoutDataFam_Still_UuidLiterals_ExactSql()
    {
        var cmd = Db().useSQL()
            .select("*").from("t")
            .whereIn("id", WhereInDataFamTypedFixtures.GuidStrings)
            .toSelect();

        WhereInDataFamTypedFixtures.AssertSqlExact(cmd,
            "SELECT * FROM t WHERE id IN (" +
            WhereInDataFamTypedFixtures.PgUuidLiteral(WhereInDataFamTypedFixtures.Guid1) + "," +
            WhereInDataFamTypedFixtures.PgUuidLiteral(WhereInDataFamTypedFixtures.Guid2) + ")");
    }

    #endregion
}
