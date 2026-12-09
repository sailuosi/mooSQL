namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereIsNotNull(...).</summary>
    public sealed class WhereIsNotNullstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196715; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        /// <summary>
        /// 获取或设置 GateByOpened。
        /// </summary>
        protected override bool GateByOpened { get { return true; } }

        /// <summary>
        /// 初始化 WhereIsNotNullstringStep 的新实例。
        /// </summary>
        public WhereIsNotNullstringStep(string key) : base(key) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.whereIsNotNull(Sql);
    }
}
