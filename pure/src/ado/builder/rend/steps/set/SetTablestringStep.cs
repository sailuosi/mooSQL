namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.setTable(...).</summary>
    public sealed class SetTablestringStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 262201; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.SetTable; } }

        /// <summary>
        /// 初始化 SetTablestringStep 的新实例。
        /// </summary>
        public SetTablestringStep(string tbName) : base(tbName) { }

        /// <summary>热路径 TargetTable 收值。</summary>
        internal string TableName { get { return Sql; } }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.setTable(Sql);
    }
}
