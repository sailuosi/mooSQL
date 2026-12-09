namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.sinkNot(...).</summary>
    public sealed class SinkNotstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196689; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.WhereControl; } }

        /// <summary>
        /// ResolveEmit。
        /// </summary>
        protected override bool ResolveEmit(string paraRule) { return false; }

        /// <summary>
        /// 初始化 SinkNotstringStep 的新实例。
        /// </summary>
        public SinkNotstringStep(string connector) : base(connector) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.sinkNot(Sql);
    }
}
