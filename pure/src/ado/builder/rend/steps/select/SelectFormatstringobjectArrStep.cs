namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.selectFormat(...)。</summary>
    public sealed class SelectFormatstringobjectArrStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65575; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Select; } }

        private readonly string _selectSQLPart;
        private readonly object[] _paras;

        /// <summary>
        /// 初始化 SelectFormatstringobjectArrStep 的新实例。
        /// </summary>
        public SelectFormatstringobjectArrStep(string selectSQLPart, params object[] paras)
        {
            _selectSQLPart = selectSQLPart;
            _paras = paras;
        }

        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_selectSQLPart);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            builder.Inner.selectLive(new DelayFormatSQL(_selectSQLPart, _paras));
        }
    }
}
