namespace mooSQL.data
{
    /// <summary>对应 <see cref="SQLBuilder.clearSelect()"/>。</summary>
    public sealed class ClearSelectStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 458771; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.ClearSelect; } }
                /// <summary>
                /// Instance。
                /// </summary>
                public static readonly ClearSelectStep Instance = new ClearSelectStep();
        private ClearSelectStep() { }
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
        public override void Apply(SQLBuilder builder) => builder.Inner.clearSelect();
    }
}
