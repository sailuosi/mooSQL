using System;

namespace mooSQL.data
{
    /// <summary>
    /// 主 kit 内部登记的关联事务条目。
    /// </summary>
    internal sealed class LinkTxnRegistration
    {
        public ILinkTransaction Link { get; set; }
        public TxnMountMode Mode { get; set; }
        public Action<TxnParticipantFault> OnFailKeepUp { get; set; }
    }
}
