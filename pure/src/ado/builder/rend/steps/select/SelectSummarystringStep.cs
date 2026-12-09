namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.selectSummary(...).</summary>
    public sealed class SelectSummarystringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65577; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.SelectMisc; } }

        /// <summary>
        /// 初始化 SelectSummarystringStep 的新实例。
        /// </summary>
        public SelectSummarystringStep(string queryOther) : base(queryOther) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.selectSummary(Sql);
    }
}
