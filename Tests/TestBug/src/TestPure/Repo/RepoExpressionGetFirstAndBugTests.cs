using System;
using FluentAssertions;
using mooSQL.data;
using mooSQL.Pure.Tests.TestHelpers;
using Xunit;

namespace mooSQL.Pure.Tests
{
    /// <summary>
    /// KNOWN_BUG-repo-expression-getfirst-and：
    /// Expression GetFirst 双字符串 == 与 &amp;&amp; 触发 TargetInvocationException
    ///（FastMethodVisitor.WhenRunQuery → MethodBase.Invoke → EntityQueryable）。
    /// 业务出处：bidaibuddy KnowledgeService.UploadFileAsync hash 去重（已改 Clip 绕过）。
    /// 文档：Tests/TestBug/bugs/KNOWN_BUG-repo-expression-getfirst-and.md
    /// </summary>
    [Collection("SQLiteIntegration")]
    public class RepoExpressionGetFirstAndBugTests : IClassFixture<SQLiteTestFixture>
    {
        const string HitName = "KbHashDup";
        const string HitCategory = "hash-abc123";
        const string MissCategory = "hash-missing";
        const int HitId = 9901;

        readonly SQLiteTestFixture _fx;

        public RepoExpressionGetFirstAndBugTests(SQLiteTestFixture fixture)
        {
            _fx = fixture;
            if (!_fx.TableExists(SQLiteTestFixture.ProductTable))
                _fx.CreateAllTables();

            TestDatabaseHelper.UseSQL(_fx.Db)
                .setTable(SQLiteTestFixture.ProductTable)
                .where("id", HitId)
                .doDelete();

            _fx.Db.useSQL().setTable(SQLiteTestFixture.ProductTable)
                .set("id", HitId)
                .set("name", HitName)
                .set("category", HitCategory)
                .set("price", 1m)
                .set("stock", 1)
                .doInsert();
        }

        /// <summary>
        /// 对照基线：Clip 双 where 必须绿（业务绕过路径）。
        /// </summary>
        [Fact]
        public void Clip_GetFirst_TwoStringWhere_HitAndMiss_OK()
        {
            var repo = _fx.Db.useRepo<SQLiteTestProduct>();

            var hit = repo.GetFirst((c, p) =>
            {
                c.where(() => p.Name, HitName)
                    .where(() => p.Category, HitCategory);
            });
            hit.Should().NotBeNull();
            hit!.Id.Should().Be(HitId);
            hit.Name.Should().Be(HitName);
            hit.Category.Should().Be(HitCategory);

            var miss = repo.GetFirst((c, p) =>
            {
                c.where(() => p.Name, HitName)
                    .where(() => p.Category, MissCategory);
            });
            miss.Should().BeNull();
        }

        /// <summary>
        /// 复现：Expression GetFirst(A==a &amp;&amp; B==b)。修完后去掉 Skip。
        /// </summary>
        [Fact(Skip = "KNOWN_BUG-repo-expression-getfirst-and")]
        public void KNOWN_BUG_Expression_GetFirst_TwoStringAnd_HitAndMiss()
        {
            var repo = _fx.Db.useRepo<SQLiteTestProduct>();

            Action hitAct = () =>
            {
                var hit = repo.GetFirst(p => p.Name == HitName && p.Category == HitCategory);
                hit.Should().NotBeNull();
                hit!.Id.Should().Be(HitId);
            };
            hitAct.Should().NotThrow();

            Action missAct = () =>
            {
                var miss = repo.GetFirst(p => p.Name == HitName && p.Category == MissCategory);
                miss.Should().BeNull();
            };
            missAct.Should().NotThrow();
        }

        /// <summary>
        /// 钉在 LINQ 层：useDbBus Where(&amp;&amp;).Take(1).ToList()，与 GetFirst Expression 同路径。
        /// </summary>
        [Fact(Skip = "KNOWN_BUG-repo-expression-getfirst-and")]
        public void KNOWN_BUG_UseDbBus_WhereAnd_Take1_ToList()
        {
            var q = _fx.Db.useDbBus<SQLiteTestProduct>();
            Action act = () =>
            {
                var list = q.Where(p => p.Name == HitName && p.Category == HitCategory)
                    .Take(1)
                    .ToList();
                list.Should().HaveCount(1);
                list[0].Id.Should().Be(HitId);
            };
            act.Should().NotThrow();
        }
    }
}
