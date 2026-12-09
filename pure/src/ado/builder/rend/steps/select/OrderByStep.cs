namespace mooSQL.data
{
    /// <summary>对应 <see cref="SQLBuilder.orderBy(string)"/>。</summary>
    public sealed class OrderByStep : StringSQLStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65568; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.OrderBy; } }

        /// <summary>
        /// 初始化 OrderByStep 的新实例。
        /// </summary>
        public OrderByStep(string part) : base(part) { }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.orderBy(Sql);
    }
}
