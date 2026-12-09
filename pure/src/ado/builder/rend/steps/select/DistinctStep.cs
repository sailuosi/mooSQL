namespace mooSQL.data
{
    /// <summary>对应 <see cref="SQLBuilder.distinct()"/>。</summary>
    public sealed class DistinctStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65564; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Distinct; } }

        /// <summary>
        /// Instance。
        /// </summary>
        public static readonly DistinctStep Instance = new DistinctStep();
        private DistinctStep() { }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
        }
        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.distinct();
    }
}
