namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.selectUnioned(...).</summary>
    public sealed class SelectUnionedstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65578; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Select; } }

        /// <summary>
        /// 初始化 SelectUnionedstringStep 的新实例。
        /// </summary>
        public SelectUnionedstringStep(string columns) : base(columns) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.selectUnioned(Sql);
    }
}
