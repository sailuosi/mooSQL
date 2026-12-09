namespace mooSQL.data
{
    /// <summary>对应 <see cref="SQLBuilder.clearPage()"/>。</summary>
    public sealed class ClearPageStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 458770; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.ClearPage; } }
                /// <summary>
                /// Instance。
                /// </summary>
                public static readonly ClearPageStep Instance = new ClearPageStep();
        private ClearPageStep() { }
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
        public override void Apply(SQLBuilder builder) => builder.Inner.clearPage();
    }
}
