namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.rowNumberUse(...).</summary>
    public sealed class RowNumberUsestringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65574; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.RowNumber; } }

        /// <summary>
        /// 初始化 RowNumberUsestringStep 的新实例。
        /// </summary>
        public RowNumberUsestringStep(string numFieldName) : base(numFieldName) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.rowNumberUse(Sql);
    }
}
