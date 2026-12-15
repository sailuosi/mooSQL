using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using FluentAssertions;
using mooSQL.data;
using mooSQL.data.model;
using mooSQL.Pure.Tests.TestHelpers;
using Xunit;

namespace mooSQL.Pure.Tests
{
    public class LinkTransactionTests : IDisposable
    {
        private readonly string _masterPath;
        private readonly string _slavePath;
        private readonly List<string> _errors = new List<string>();

        public LinkTransactionTests()
        {
            _masterPath = Path.Combine(Path.GetTempPath(), $"moo_ltx_m_{Guid.NewGuid():N}.db");
            _slavePath = Path.Combine(Path.GetTempPath(), $"moo_ltx_s_{Guid.NewGuid():N}.db");
        }

        public void Dispose()
        {
            TryDelete(_masterPath);
            TryDelete(_slavePath);
            TryDelete(_masterPath + "-wal");
            TryDelete(_masterPath + "-shm");
            TryDelete(_slavePath + "-wal");
            TryDelete(_slavePath + "-shm");
        }

        [Fact]
        public void Begin_twice_skips_second_without_replacing_executor()
        {
            var db = CreateSqlite(_masterPath);
            EnsureProbe(db);
            var kit = TestDatabaseHelper.UseSQL(db);
            kit.beginTransaction();
            var exe1 = kit.Executor;
            exe1.Should().NotBeNull();
            kit.beginTransaction();
            ReferenceEquals(kit.Executor, exe1).Should().BeTrue("G6: 重复 begin 应略过");
            kit.rollback();
        }

        [Fact]
        public void WithTxn_after_main_begin_immediately_opens_slave()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);

            var m = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            m.beginTransaction();
            s.Executor.Should().BeNull("注册前从方尚未开启");

            m.withTxn(s);
            s.Executor.Should().NotBeNull("主已开启时 withTxn 应立即被动 begin");

            m.clear().setTable("ltx_probe").set("id", 1).set("name", "m").doInsert();
            s.clear().setTable("ltx_probe").set("id", 1).set("name", "s").doInsert();
            CountViaKit(s).Should().Be(1);
            CountViaNewConn(_slavePath).Should().Be(0, "立即 begin 后的写入仍在从事务内");

            m.commit();
            CountViaNewConn(_slavePath).Should().Be(1, "主 commit 仍带动迟到注册的从 commit");
            s.Executor.Should().BeNull();
        }

        [Fact]
        public void UnWithTxn_while_in_transaction_still_throws()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);
            var m = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            m.withTxn(s);
            m.beginTransaction();
            Action act = () => m.unWithTxn(s);
            act.Should().Throw<InvalidOperationException>().WithMessage("*已在事务中*");
            m.rollback();
        }

        [Fact]
        public void Pessimistic_dual_kit_commit_slave_txn_begin_and_visibility()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);

            var m = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            m.withTxn(s);
            m.beginTransaction();

            m.Executor.Should().NotBeNull("主事务应开启");
            s.Executor.Should().NotBeNull("从方应由 withTxn 被动 begin");

            m.clear().setTable("ltx_probe").set("id", 1).set("name", "m").doInsert();
            s.clear().setTable("ltx_probe").set("id", 1).set("name", "s").doInsert();

            // 经持有 Executor 的 kit 可见未提交写入；独立连接不可见 → 证明落在本地事务内而非自动提交
            CountViaKit(m).Should().Be(1, "主 kit 应读到自身未提交写入");
            CountViaKit(s).Should().Be(1, "从 kit 应读到自身未提交写入");
            CountViaNewConn(_masterPath).Should().Be(0, "主库 commit 前对外不可见");
            CountViaNewConn(_slavePath).Should().Be(0, "从库 commit 前对外不可见");

            m.commit();

            CountViaNewConn(_masterPath).Should().Be(1, "主 commit 后主库可见");
            CountViaNewConn(_slavePath).Should().Be(1, "主 commit 带动从 commit 后从库可见");
            s.Executor.Should().BeNull("从方 commit 后应清空 Executor");
            m.Executor.Should().BeNull();
        }

        [Fact]
        public void Master_rollback_discards_slave_uncommitted_writes()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);

            var m = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            m.withTxn(s);
            m.beginTransaction();
            s.Executor.Should().NotBeNull();

            m.clear().setTable("ltx_probe").set("id", 1).set("name", "m").doInsert();
            s.clear().setTable("ltx_probe").set("id", 1).set("name", "s").doInsert();
            CountViaNewConn(_slavePath).Should().Be(0);

            m.rollback();

            CountViaNewConn(_masterPath).Should().Be(0, "主 rollback 后主库无行");
            CountViaNewConn(_slavePath).Should().Be(0, "主 rollback 应带动从 rollback，从库无行");
            s.Executor.Should().BeNull();
            m.Executor.Should().BeNull();
        }

        [Fact]
        public void Master_commit_success_slave_fail_keeps_master_and_notifies()
        {
            var master = CreateSqlite(_masterPath);
            EnsureProbe(master);
            AttachLog(master);

            var faults = new List<TxnParticipantFault>();
            var bad = new FailingLinkTransaction { FailOnCommit = true };
            bad.OnFailKeepUp = f => faults.Add(f);

            var m = TestDatabaseHelper.UseSQL(master);
            m.withTxn(bad);
            m.beginTransaction();
            m.clear().setTable("ltx_probe").set("id", 2).set("name", "ok").doInsert();
            m.commit();

            Count(master).Should().Be(1, "主成从败不推翻主结果");
            faults.Should().ContainSingle(f => f.Phase == TxnParticipantPhase.Commit && f.MainSucceeded);
            _errors.Should().NotBeEmpty("须经 Client.Loggor 外输");
        }

        [Fact]
        public void Master_rollback_calls_slave_rollback()
        {
            var master = CreateSqlite(_masterPath);
            EnsureProbe(master);
            var spy = new SpyLinkTransaction();
            var m = TestDatabaseHelper.UseSQL(master);
            m.withTxn(spy);
            m.beginTransaction();
            spy.BeginCount.Should().Be(1);
            m.rollback();
            spy.RollbackCount.Should().Be(1);
        }

        [Fact]
        public void Commit_skips_slave_not_in_transaction()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);
            AttachLog(master);

            var m = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            m.withTxn(s);
            m.beginTransaction();
            s.InTransaction.Should().BeTrue();

            m.clear().setTable("ltx_probe").set("id", 1).set("name", "m").doInsert();
            s.clear().setTable("ltx_probe").set("id", 1).set("name", "s").doInsert();
            s.rollback();
            s.InTransaction.Should().BeFalse();

            m.commit();

            _errors.Should().NotContain(e => e != null && e.IndexOf("Commit", StringComparison.OrdinalIgnoreCase) >= 0,
                "从方已不在事务中时主 commit 不应产生 LinkTxn Commit 噪音");
            CountViaNewConn(_masterPath).Should().Be(1);
            CountViaNewConn(_slavePath).Should().Be(0, "从已自行 rollback，主 commit 不得再提交从写入");
        }

        [Fact]
        public void Dispose_after_commit_does_not_log_slave_rollback_errors()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);
            AttachLog(master);

            var m = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            m.withTxn(s);
            m.beginTransaction();
            m.clear().setTable("ltx_probe").set("id", 1).set("name", "m").doInsert();
            s.clear().setTable("ltx_probe").set("id", 1).set("name", "s").doInsert();
            m.commit();

            m.Dispose();

            _errors.Should().NotContain(e => e != null && e.IndexOf("Rollback", StringComparison.OrdinalIgnoreCase) >= 0,
                "已收尾从方不应再触发 LinkTxn Rollback 噪音");
            CountViaNewConn(_slavePath).Should().Be(1);
        }

        [Fact]
        public void UseTransaction_after_withTxn_opens_slave()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);

            var m = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            m.withTxn(s);
            s.Executor.Should().BeNull();

            // 先 withTxn，再经 useTransaction 挂载已开启的 Executor（不走 m.beginTransaction）
            var donor = TestDatabaseHelper.UseSQL(master);
            donor.beginTransaction();
            var exe = donor.Executor;
            donor.useTransaction(null!);
            exe.Should().NotBeNull();

            m.useTransaction(exe!);
            s.Executor.Should().NotBeNull("useTransaction 应被动 begin 已登记从方");

            m.clear().setTable("ltx_probe").set("id", 1).set("name", "m").doInsert();
            s.clear().setTable("ltx_probe").set("id", 1).set("name", "s").doInsert();
            CountViaNewConn(_slavePath).Should().Be(0);

            m.commit();
            CountViaNewConn(_masterPath).Should().Be(1);
            CountViaNewConn(_slavePath).Should().Be(1);
            s.Executor.Should().BeNull();
        }

        [Fact]
        public void Reset_rolls_back_slave_and_clears_hub()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);

            var m = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            m.withTxn(s);
            m.beginTransaction();
            m.clear().setTable("ltx_probe").set("id", 1).set("name", "m").doInsert();
            s.clear().setTable("ltx_probe").set("id", 1).set("name", "s").doInsert();

            m.reset();

            m.InTransaction.Should().BeFalse();
            s.InTransaction.Should().BeFalse();
            CountViaNewConn(_masterPath).Should().Be(0);
            CountViaNewConn(_slavePath).Should().Be(0);
            // Hub 已 Clear，可再次登记同一从方
            m.withTxn(s);
        }

        [Fact]
        public void Executor_handoff_commit_fans_out()
        {
            var master = CreateSqlite(_masterPath);
            var slave = CreateSqlite(_slavePath);
            EnsureProbe(master);
            EnsureProbe(slave);

            var a = TestDatabaseHelper.UseSQL(master);
            var b = TestDatabaseHelper.UseSQL(master);
            var s = TestDatabaseHelper.UseSQL(slave);
            a.withTxn(s);
            a.beginTransaction();
            a.clear().setTable("ltx_probe").set("id", 1).set("name", "a").doInsert();
            s.clear().setTable("ltx_probe").set("id", 1).set("name", "s").doInsert();

            var exe = a.Executor;
            a.useTransaction(null!);
            b.useTransaction(exe!);
            b.commit();

            CountViaNewConn(_masterPath).Should().Be(1);
            CountViaNewConn(_slavePath).Should().Be(1, "经 B 提交应扇出到已登记从方");
            // 配置池跨 commit 保留：同一 ParticipantId 再登记应拒绝
            Action again = () => a.withTxn(s);
            again.Should().Throw<InvalidOperationException>().WithMessage("*ParticipantId*");
        }

        [Fact]
        public void Merge_on_useTransaction()
        {
            var slave2Path = Path.Combine(Path.GetTempPath(), $"moo_ltx_s2_{Guid.NewGuid():N}.db");
            try
            {
                var master = CreateSqlite(_masterPath);
                var slave1 = CreateSqlite(_slavePath);
                var slave2 = CreateSqlite(slave2Path);
                EnsureProbe(master);
                EnsureProbe(slave1);
                EnsureProbe(slave2);

                var a = TestDatabaseHelper.UseSQL(master);
                var b = TestDatabaseHelper.UseSQL(master);
                var s1 = TestDatabaseHelper.UseSQL(slave1);
                var s2 = TestDatabaseHelper.UseSQL(slave2);
                a.withTxn(s1);
                b.withTxn(s2);
                a.beginTransaction();
                s1.InTransaction.Should().BeTrue();
                s2.InTransaction.Should().BeFalse();

                a.clear().setTable("ltx_probe").set("id", 1).set("name", "m").doInsert();
                s1.clear().setTable("ltx_probe").set("id", 1).set("name", "s1").doInsert();

                b.useTransaction(a.Executor);
                s2.InTransaction.Should().BeTrue("合并后应被动 begin s2");
                s2.clear().setTable("ltx_probe").set("id", 1).set("name", "s2").doInsert();

                b.commit();
                CountViaNewConn(_masterPath).Should().Be(1);
                CountViaNewConn(_slavePath).Should().Be(1);
                CountViaNewConn(slave2Path).Should().Be(1);
            }
            finally
            {
                TryDelete(slave2Path);
                TryDelete(slave2Path + "-wal");
                TryDelete(slave2Path + "-shm");
            }
        }

        private void AttachLog(DBInstance db)
        {
            if (db.client != null)
                db.client.useLogger(new CaptureLog(_errors));
        }

        private static DBInstance CreateSqlite(string path)
        {
            var db = TestDatabaseHelper.CreateTestDBInstance(
                DataBaseType.SQLite,
                "Data Source=" + path + ";Mode=ReadWriteCreate");
            // WAL：写事务未提交时，其它连接仍可读已提交快照，便于跨连接可见性断言
            db.ExeNonQuery(new SQLCmd("PRAGMA journal_mode=WAL;"));
            return db;
        }

        private static void EnsureProbe(DBInstance db)
        {
            db.ExeNonQuery(new SQLCmd(
                "CREATE TABLE IF NOT EXISTS ltx_probe(id INTEGER PRIMARY KEY, name TEXT)"));
        }

        private static int Count(DBInstance db)
        {
            var dt = db.ExeQuery(new SQLCmd("SELECT COUNT(1) AS c FROM ltx_probe"));
            return Convert.ToInt32(dt.Rows[0]["c"]);
        }

        /// <summary>经 kit 当前 Executor 查询（可读未提交写入）。</summary>
        private static int CountViaKit(SQLBuilder kit)
        {
            return Convert.ToInt32(
                kit.clear().select("COUNT(1)").from("ltx_probe").queryScalar<object>());
        }

        /// <summary>独立连接读已提交快照（不共享 kit 的 Executor）。</summary>
        private static int CountViaNewConn(string path)
        {
            var db = CreateSqlite(path);
            return Count(db);
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { /* ignore */ }
        }

        private sealed class CaptureLog : IExeLog
        {
            private readonly List<string> _sink;
            public CaptureLog(List<string> sink) { _sink = sink; }
            public bool IsEnabled(LogLv level) => true;
            public void LogDebug(string msg) { }
            public void LogWarning(string v) { }
            public void LogError(string v) { _sink.Add(v); }
        }

        private class SpyLinkTransaction : ILinkTransaction
        {
            public int BeginCount { get; private set; }
            public int RollbackCount { get; private set; }
            public bool Open { get; private set; }
            public bool InTransaction => Open;
            public string ParticipantId { get; set; } = Guid.NewGuid().ToString();
            public TxnMountMode Mode { get; set; } = TxnMountMode.Pessimistic;
            public Action<TxnParticipantFault> OnFailKeepUp { get; set; } = null!;

            public ILinkTransaction beginTransaction()
            {
                BeginCount++;
                Open = true;
                return this;
            }

            public ILinkTransaction beginTransaction(IsolationLevel lv) => beginTransaction();

            public virtual void commit(bool autoRollBack = true)
            {
                if (!Open) throw new Exception("事务未开启");
                Open = false;
            }

            public void rollback()
            {
                RollbackCount++;
                Open = false;
            }

            public void Dispose() { Open = false; }
        }

        private sealed class FailingLinkTransaction : SpyLinkTransaction
        {
            public bool FailOnCommit { get; set; }

            public override void commit(bool autoRollBack = true)
            {
                if (FailOnCommit)
                    throw new InvalidOperationException("slave commit boom");
                base.commit(autoRollBack);
            }
        }
    }
}
