namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.mergeAs(...).</summary>
    public sealed class MergeAsstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 393228; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Merge; } }

        /// <summary>
        /// 初始化 MergeAsstringStep 的新实例。
        /// </summary>
        public MergeAsstringStep(string asName) : base(asName) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.mergeAs(Sql);
    }
}
