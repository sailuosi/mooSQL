namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.rowNumber(...).</summary>
    public sealed class RowNumberstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65572; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.RowNumber; } }

        /// <summary>
        /// 初始化 RowNumberstringStep 的新实例。
        /// </summary>
        public RowNumberstringStep(string orderPart) : base(orderPart) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.rowNumber(Sql);
    }
}
