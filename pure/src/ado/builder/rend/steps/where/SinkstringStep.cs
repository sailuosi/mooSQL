namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.sink(...).</summary>
    public sealed class SinkstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196691; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.WhereControl; } }

        /// <summary>
        /// ResolveEmit。
        /// </summary>
        protected override bool ResolveEmit(string paraRule) { return false; }

        /// <summary>
        /// 初始化 SinkstringStep 的新实例。
        /// </summary>
        public SinkstringStep(string connector) : base(connector) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.sink(Sql);
    }
}
