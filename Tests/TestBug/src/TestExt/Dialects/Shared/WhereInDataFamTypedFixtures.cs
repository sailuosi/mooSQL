using System;
using System.Text.RegularExpressions;
using FluentAssertions;
using mooSQL.data;

namespace TestMooSQL.src;

/// <summary>
/// whereIn / whereNotIn / whereBetween + DataFam 构建产物用例共用样本与精确 SQL 断言。
/// </summary>
public static class WhereInDataFamTypedFixtures
{
    public static readonly Guid Guid1 = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Guid2 = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static string[] GuidStrings { get; } =
    {
        Guid1.ToString("D"),
        Guid2.ToString("D"),
    };

    public static string PgUuidLiteral(Guid g) => $"'{g:D}'::uuid";

    public static string QuotedGuidLiteral(Guid g) => $"'{g:D}'";

    public static string SqlOf(SQLCmd cmd) => (cmd.sql ?? cmd.toRawSQL() ?? string.Empty).Trim();

    /// <summary>空白折叠后精确相等。</summary>
    public static void AssertSqlExact(SQLCmd cmd, string expected)
    {
        Normalize(SqlOf(cmd)).Should().Be(Normalize(expected), because: "构建 SQL 须精确匹配（仅折叠空白）");
    }

    public static void AssertNoParameters(SQLCmd cmd)
    {
        cmd.para.value.Count.Should().Be(0, because: "强类型字面量路径不应产生绑定参数");
    }

    static string Normalize(string s)
        => Regex.Replace((s ?? string.Empty).Trim(), @"\s+", " ");
}
