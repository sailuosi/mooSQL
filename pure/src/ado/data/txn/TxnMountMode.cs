namespace mooSQL.data
{
    /// <summary>
    /// 关联事务挂载模式。
    /// </summary>
    public enum TxnMountMode
    {
        /// <summary>默认：主 commit 成功后再从 commit。（一期已实施）</summary>
        Pessimistic = 0,

        /// <summary>
        /// 主进入提交阶段即从 commit，不等待主成功确认。
        /// 一期仅占位：登记后仍按悲观执行；逻辑待业务需要后实施（TODO 波次 2）。
        /// </summary>
        Optimistic = 1
    }
}
