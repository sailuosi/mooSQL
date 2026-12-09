namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.joinFormat(...)。</summary>
    public sealed class JoinFormatstringobjectArrStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 131076; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Join; } }

        private readonly string _JoinSQLPart;
        private readonly object[] _paras;

        /// <summary>
        /// 初始化 JoinFormatstringobjectArrStep 的新实例。
        /// </summary>
        public JoinFormatstringobjectArrStep(string JoinSQLPart, params object[] paras)
        {
            _JoinSQLPart = JoinSQLPart;
            _paras = paras;
        }

        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_JoinSQLPart);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            builder.Inner.joinLive(new DelayFormatSQL(_JoinSQLPart, _paras));
        }
    }
}
