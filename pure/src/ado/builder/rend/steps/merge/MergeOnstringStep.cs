namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.mergeOn(...).</summary>
    public sealed class MergeOnstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 393230; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Merge; } }

        /// <summary>
        /// 初始化 MergeOnstringStep 的新实例。
        /// </summary>
        public MergeOnstringStep(string onPart) : base(onPart) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.mergeOn(Sql);
    }
}
