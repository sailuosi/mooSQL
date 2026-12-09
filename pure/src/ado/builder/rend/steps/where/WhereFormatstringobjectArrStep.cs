namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereFormat(...)。</summary>
    public sealed class WhereFormatstringobjectArrStep : StepBase, ILiveBindStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196699; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly string _template;
        private readonly object[] _values;

        /// <summary>
        /// 初始化 WhereFormatstringobjectArrStep 的新实例。
        /// </summary>
        public WhereFormatstringobjectArrStep(string template, params object[] values)
        {
            _template = template;
            _values = values;
        }

        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            if (!ConsumeOpened(ref opened))
            {
                hc.Add(Id);
                hc.Add(0);
                hc.Add(_template);
                return;
            }
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_template);
        }

        /// <summary>
        /// CollectLive。
        /// </summary>
        public IDelayPara CollectLive(SQLBuilder builder)
        {
            builder.Inner.GetLiveDialectContext(out var dbstr, out var prefix);
            return new DelayWhereFormat(_template, _values, dbstr, prefix);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            var inner = builder.Inner;
            var g = inner.current;
            var dbstr = g != null ? g.dbstr : "";
            var prefix = g != null ? g.getMyPrefixKey() : "";
            inner.whereLive(new DelayWhereFormat(_template, _values, dbstr, prefix));
        }
    }
}
