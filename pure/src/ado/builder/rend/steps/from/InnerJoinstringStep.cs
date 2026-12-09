namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.innerJoin(...).</summary>
    public sealed class InnerJoinstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 131075; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Join; } }

        /// <summary>
        /// 初始化 InnerJoinstringStep 的新实例。
        /// </summary>
        public InnerJoinstringStep(string joinSQLString) : base(joinSQLString) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.innerJoin(Sql);
    }
}
