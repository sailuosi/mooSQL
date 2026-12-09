namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.setToNull(...).</summary>
    public sealed class SetToNullstringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 262202; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Set; } }

        /// <summary>
        /// 获取或设置 GateByOpened。
        /// </summary>
        protected override bool GateByOpened { get { return true; } }

        /// <summary>
        /// 初始化 SetToNullstringStep 的新实例。
        /// </summary>
        public SetToNullstringStep(string fieldName) : base(fieldName) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.setToNull(Sql);
    }
}
