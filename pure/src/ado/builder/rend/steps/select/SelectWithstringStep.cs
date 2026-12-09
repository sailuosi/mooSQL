namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.selectWith(...).</summary>
    public sealed class SelectWithstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65579; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.SelectMisc; } }

        /// <summary>
        /// 初始化 SelectWithstringStep 的新实例。
        /// </summary>
        public SelectWithstringStep(string queryOther) : base(queryOther) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.selectWith(Sql);
    }
}
