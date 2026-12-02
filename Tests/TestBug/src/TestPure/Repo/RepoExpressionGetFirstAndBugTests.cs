using System;
using System.Reflection;
using FluentAssertions;
using mooSQL.data;
using mooSQL.data.Mapping;
using mooSQL.Pure.Tests.TestHelpers;
using Xunit;
using Xunit.Abstractions;

namespace mooSQL.Pure.Tests
{
    /// <summary>
    /// KNOWN_BUG-repo-expression-getfirst-and：
    /// Expression GetFirst / Fast LINQ 经 MethodBase.Invoke 执行时，把 SQL 异常包装成
    /// TargetInvocationException（生产上传 hash 去重栈与此一致）。
    /// 双字符串 &amp;&amp; 在列齐全时本身可查；缺列时 Expression 外层不可读、Clip 可读。
    /// 文档：Tests/TestBug/bugs/KNOWN_BUG-repo-expression-getfirst-and.md
    /// </summary>
    [Collection("SQLiteIntegration")]
    public class RepoExpressionGetFirstAndBugTests : IClassFixture<SQLiteTestFixture>
    {
        public const string KnowTable = "moo_t_bug_know";

        const string HitKb = "kb-guid-1111";
        const string HitHash = "hash-abc123deadbeef";
        const string MissHash = "hash-missing";
        const string HitId = "know-1";

        readonly SQLiteTestFixture _fx;
        readonly ITestOutputHelper _out;

        public RepoExpressionGetFirstAndBugTests(SQLiteTestFixture fixture, ITestOutputHelper output)
        {
            _fx = fixture;
            _out = output;
        }

        void EnsureFullTable()
        {
            _fx.DropTableIfExists(KnowTable);
            _fx.ExecuteSql($@"
CREATE TABLE {KnowTable} (
  Kk_Id TEXT PRIMARY KEY,
  Kk_SpaceId TEXT NOT NULL,
  Kk_KnowledgeBaseId TEXT NOT NULL,
  Kk_FileHash TEXT,
  Kk_Title TEXT NOT NULL
)");
            SeedRow();
        }

        void EnsureTableMissingFileHash()
        {
            _fx.DropTableIfExists(KnowTable);
            _fx.ExecuteSql($@"
CREATE TABLE {KnowTable} (
  Kk_Id TEXT PRIMARY KEY,
  Kk_SpaceId TEXT NOT NULL,
  Kk_KnowledgeBaseId TEXT NOT NULL,
  Kk_Title TEXT NOT NULL
)");
            _fx.Db.useSQL().setTable(KnowTable)
                .set("Kk_Id", HitId)
                .set("Kk_SpaceId", Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee").ToString())
                .set("Kk_KnowledgeBaseId", HitKb)
                .set("Kk_Title", "t")
                .doInsert();
        }

        void SeedRow()
        {
            _fx.Db.useSQL().setTable(KnowTable)
                .set("Kk_Id", HitId)
                .set("Kk_SpaceId", Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee").ToString())
                .set("Kk_KnowledgeBaseId", HitKb)
                .set("Kk_FileHash", HitHash)
                .set("Kk_Title", "t")
                .doInsert();
        }

        /// <summary>列齐全时 Clip 双 where 对照（业务绕过路径）。</summary>
        [Fact]
        public void Clip_GetFirst_TwoStringWhere_HitAndMiss_OK()
        {
            EnsureFullTable();
            var repo = _fx.Db.useRepo<BugKnowEntity>();

            var hit = repo.GetFirst((c, k) =>
            {
                c.where(() => k.KnowledgeBaseId, HitKb)
                    .where(() => k.FileHash, HitHash);
            });
            hit.Should().NotBeNull();
            hit!.Id.Should().Be(HitId);
            hit.FileHash.Should().Be(HitHash);

            var miss = repo.GetFirst((c, k) =>
            {
                c.where(() => k.KnowledgeBaseId, HitKb)
                    .where(() => k.FileHash, MissHash);
            });
            miss.Should().BeNull();
        }

        /// <summary>
        /// 列齐全时 Expression 双字符串 &amp;&amp; 亦可查（说明 bug 不是 &amp;&amp; 翻译本身）。
        /// </summary>
        [Fact]
        public void Expression_GetFirst_TwoStringAnd_Works_WhenSchemaComplete()
        {
            EnsureFullTable();
            var repo = _fx.Db.useRepo<BugKnowEntity>();

            var hit = repo.GetFirst(k => k.KnowledgeBaseId == HitKb && k.FileHash == HitHash);
            hit.Should().NotBeNull();
            hit!.Id.Should().Be(HitId);

            var miss = repo.GetFirst(k => k.KnowledgeBaseId == HitKb && k.FileHash == MissHash);
            miss.Should().BeNull();
        }

        /// <summary>
        /// 复现：缺 FileHash 列时 Expression GetFirst 外层为 TargetInvocationException
        ///（FastMethodVisitor.Invoke 包装），与生产上传栈一致。
        /// 修 unwrap 后应改为断言外层不再是 TargetInvocationException。
        /// </summary>
        [Fact]
        public void KNOWN_BUG_Expression_WrapsSqlError_AsTargetInvocation()
        {
            EnsureTableMissingFileHash();
            var repo = _fx.Db.useRepo<BugKnowEntity>();

            Action act = () =>
                _ = repo.GetFirst(k => k.KnowledgeBaseId == HitKb && k.FileHash == HitHash);

            var ex = act.Should().Throw<TargetInvocationException>().Which;
            _out.WriteLine(Describe(ex));
            ex.InnerException.Should().NotBeNull();
            ex.InnerException!.Message.Should().Contain("Kk_FileHash");
        }

        /// <summary>
        /// 对照：同缺列条件下 Clip 抛可读 Exception，而不是 TargetInvocationException。
        /// </summary>
        [Fact]
        public void KNOWN_BUG_Clip_MissingColumn_ThrowsReadableException_NotTargetInvocation()
        {
            EnsureTableMissingFileHash();
            var repo = _fx.Db.useRepo<BugKnowEntity>();

            Action act = () =>
            {
                _ = repo.GetFirst((c, k) =>
                {
                    c.where(() => k.KnowledgeBaseId, HitKb)
                        .where(() => k.FileHash, HitHash);
                });
            };

            var ex = act.Should().Throw<Exception>().Which;
            _out.WriteLine(Describe(ex));
            ex.Should().NotBeOfType<TargetInvocationException>();
            ex.Message.Should().Contain("Kk_FileHash");
        }

        /// <summary>
        /// 期望行为契约：框架 unwrap 后，Expression 缺列也应直接可读（与 Clip 同级）。
        /// 当前 Skip；修 WhenRunQuery 后去掉 Skip，并与上条诊断用例一起改断言。
        /// </summary>
        [Fact(Skip = "KNOWN_BUG-repo-expression-getfirst-and")]
        public void KNOWN_BUG_Expression_MissingColumn_ShouldNotWrapTargetInvocation()
        {
            EnsureTableMissingFileHash();
            var repo = _fx.Db.useRepo<BugKnowEntity>();

            Action act = () =>
                _ = repo.GetFirst(k => k.KnowledgeBaseId == HitKb && k.FileHash == HitHash);

            var ex = act.Should().Throw<Exception>().Which;
            ex.Should().NotBeOfType<TargetInvocationException>();
            Describe(ex).Should().Contain("Kk_FileHash");
        }

        [Fact(Skip = "KNOWN_BUG-repo-expression-getfirst-and")]
        public void KNOWN_BUG_UseDbBus_WhereAnd_Take1_ToList_MissingColumn_NoTargetInvocation()
        {
            EnsureTableMissingFileHash();
            var q = _fx.Db.useDbBus<BugKnowEntity>();
            Action act = () =>
                _ = q.Where(k => k.KnowledgeBaseId == HitKb && k.FileHash == HitHash).Take(1).ToList();

            var ex = act.Should().Throw<Exception>().Which;
            ex.Should().NotBeOfType<TargetInvocationException>();
        }

        static string Describe(Exception ex)
        {
            var parts = new System.Collections.Generic.List<string>();
            for (var cur = ex; cur != null; cur = cur.InnerException!)
                parts.Add($"{cur.GetType().FullName}: {cur.Message}");
            return string.Join(" ==> ", parts);
        }

        /// <summary>对标 KnKnowledge：Guid + 双字符串（含可空 FileHash）。</summary>
        [SooTable(KnowTable)]
        public class BugKnowEntity
        {
            [SooColumn("Kk_Id", IsPrimaryKey = true, Length = 36)]
            public string Id { get; set; } = string.Empty;

            [SooColumn("Kk_SpaceId", CanBeNull = false)]
            public Guid SpaceId { get; set; }

            [SooColumn("Kk_KnowledgeBaseId", Length = 36, CanBeNull = false)]
            public string KnowledgeBaseId { get; set; } = string.Empty;

            [SooColumn("Kk_FileHash", Length = 128, CanBeNull = true)]
            public string? FileHash { get; set; }

            [SooColumn("Kk_Title", Length = 512, CanBeNull = false)]
            public string Title { get; set; } = string.Empty;
        }
    }
}
