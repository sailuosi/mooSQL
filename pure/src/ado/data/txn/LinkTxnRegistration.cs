using System;

namespace mooSQL.data
{
    /// <summary>
    /// 关联事务登记条目（由 <see cref="LinkTxnHub"/> 持有）。
    /// </summary>
    public sealed class LinkTxnRegistration
    {
        public ILinkTransaction Link { get; set; }
        public TxnMountMode Mode { get; set; }
        public Action<TxnParticipantFault> OnFailKeepUp { get; set; }
    }
}
