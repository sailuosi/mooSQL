namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereExist(...).</summary>
    public sealed class WhereExiststringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196697; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        /// <summary>
        /// 获取或设置 GateByOpened。
        /// </summary>
        protected override bool GateByOpened { get { return true; } }
        /// <summary>
        /// 获取或设置 HashSql。
        /// </summary>
        protected override bool HashSql { get { return false; } }
        /// <summary>
        /// ResolveEmit。
        /// </summary>
        protected override bool ResolveEmit(string paraRule) { return PassesParaRule(paraRule, Sql); }

        /// <summary>
        /// 初始化 WhereExiststringStep 的新实例。
        /// </summary>
        public WhereExiststringStep(string value) : base(value) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.whereExist(Sql);
    }
}
