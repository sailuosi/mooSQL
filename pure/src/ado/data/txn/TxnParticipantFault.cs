using System;

namespace mooSQL.data
{
    /// <summary>
    /// 关联事务从参与方故障上下文，供 OnFailKeepUp 使用。
    /// </summary>
    public sealed class TxnParticipantFault
    {
        public string ParticipantId { get; set; }
        public TxnMountMode Mode { get; set; }
        public TxnParticipantPhase Phase { get; set; }
        public bool MainSucceeded { get; set; }
        public Exception Exception { get; set; }
        /// <summary>可选：连接位 / 路由位。</summary>
        public int? Position { get; set; }
    }
}
