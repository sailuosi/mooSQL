namespace mooSQL.data
{
    /// <summary>对应 <see cref="SQLBuilder.clearWhere()"/>。</summary>
    public sealed class ClearWhereStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 458772; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.ClearWhere; } }
                /// <summary>
                /// Instance。
                /// </summary>
                public static readonly ClearWhereStep Instance = new ClearWhereStep();
        private ClearWhereStep() { }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(0);
        }
        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.clearWhere();
    }
}
