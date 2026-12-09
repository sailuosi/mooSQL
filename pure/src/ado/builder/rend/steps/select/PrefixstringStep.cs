namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.prefix(...).</summary>
    public sealed class PrefixstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65570; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.SelectMisc; } }

        /// <summary>
        /// 初始化 PrefixstringStep 的新实例。
        /// </summary>
        public PrefixstringStep(string SQLString) : base(SQLString) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.prefix(Sql);
    }
}
