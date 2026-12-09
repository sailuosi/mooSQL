namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.pin(...).</summary>
    public sealed class PinstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196686; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.WhereControl; } }

        /// <summary>
        /// ResolveEmit。
        /// </summary>
        protected override bool ResolveEmit(string paraRule) { return false; }

        /// <summary>
        /// 初始化 PinstringStep 的新实例。
        /// </summary>
        public PinstringStep(string SQL) : base(SQL) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.pin(Sql);
    }
}
