namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereNotExist(...).</summary>
    public sealed class WhereNotExiststringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196732; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        /// <summary>
        /// 获取或设置 GateByOpened。
        /// </summary>
        protected override bool GateByOpened { get { return true; } }

        /// <summary>
        /// 初始化 WhereNotExiststringStep 的新实例。
        /// </summary>
        public WhereNotExiststringStep(string selectSQL) : base(selectSQL) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.whereNotExist(Sql);
    }
}
