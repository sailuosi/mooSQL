namespace mooSQL.data
{
    /// <summary>对应 <see cref="SQLBuilder.where(string)"/>。</summary>
    public sealed class WhereRawStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196739; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        /// <summary>
        /// 获取或设置 GateByOpened。
        /// </summary>
        protected override bool GateByOpened { get { return true; } }
        /// <summary>
        /// ResolveEmit。
        /// </summary>
        protected override bool ResolveEmit(string paraRule) { return !string.IsNullOrWhiteSpace(Sql); }

        /// <summary>
        /// 初始化 WhereRawStep 的新实例。
        /// </summary>
        public WhereRawStep(string key) : base(key) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.where(Sql);
    }
}
