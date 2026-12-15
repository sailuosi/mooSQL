using System;
using System.Data;

namespace mooSQL.data
{
    /// <summary>
    /// 关联事务：可经 withTxn 登记到主 kit 的协同参与方。
    /// 含 beginTransaction / commit / rollback（不含 useTransaction）；SQLBuilder 将实现本接口。
    /// 与单连接会话接口 <c>ITransaction</c>（ExeSession）不同。
    /// </summary>
    public interface ILinkTransaction : IDisposable
    {
        ILinkTransaction beginTransaction();
        ILinkTransaction beginTransaction(IsolationLevel lv);
        void commit(bool autoRollBack = true);
        /// <summary>无活跃事务时与 commit 对称抛错（如「事务未开启」）。</summary>
        void rollback();

        /// <summary>当前是否持有活跃本地事务。协调器 G6 / 收尾 skip 以此为准。</summary>
        bool InTransaction { get; }

        /// <summary>参与方标识；默认 Guid 字符串缓存。业务可 set 覆盖。</summary>
        string ParticipantId { get; set; }
        TxnMountMode Mode { get; set; }
        /// <summary>
        /// 可注册的异常委托：从方失败被吞后回调，供自定义补偿/告警等。
        /// 协调器仍会先经 Client.Loggor 输出；委托再抛不影响主路径。
        /// </summary>
        Action<TxnParticipantFault> OnFailKeepUp { get; set; }
    }
}
