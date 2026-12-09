namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.having(...).</summary>
    public sealed class HavingstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65567; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Having; } }

        /// <summary>
        /// 初始化 HavingstringStep 的新实例。
        /// </summary>
        public HavingstringStep(string havingStr) : base(havingStr) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.having(Sql);
    }
}
