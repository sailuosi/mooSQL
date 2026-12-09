namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.fromFormat(...)。</summary>
    public sealed class FromFormatstringobjectArrStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 131074; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.From; } }

        private readonly string _fromSQLPart;
        private readonly object[] _paras;

        /// <summary>
        /// 初始化 FromFormatstringobjectArrStep 的新实例。
        /// </summary>
        public FromFormatstringobjectArrStep(string fromSQLPart, params object[] paras)
        {
            _fromSQLPart = fromSQLPart;
            _paras = paras;
        }

        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_fromSQLPart);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            builder.Inner.fromLive(new DelayFormatSQL(_fromSQLPart, _paras));
        }
    }
}
