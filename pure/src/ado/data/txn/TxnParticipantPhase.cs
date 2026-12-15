namespace mooSQL.data
{
    /// <summary>
    /// 关联事务参与方操作阶段（用于故障上下文）。
    /// </summary>
    public enum TxnParticipantPhase
    {
        BeginTransaction,
        Commit,
        Rollback
    }
}
