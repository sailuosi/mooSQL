namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.setI(...)。</summary>
    public sealed class SetIstringobjectStep : StepBase, IStaticSlotStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 262198; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Set; } }

        private readonly string _key;
        private readonly object _val;

        /// <summary>
        /// 初始化 SetIstringobjectStep 的新实例。
        /// </summary>
        public SetIstringobjectStep(string key, object val)
        {
            _key = key;
            _val = val;
        }

        /// <summary>
        /// 获取或设置 StaticSlotId。
        /// </summary>
        public int? StaticSlotId { get; private set; }

        /// <summary>
        /// 获取或设置 StaticSlotName。
        /// </summary>
        public string StaticSlotName { get; private set; }

        /// <summary>
        /// 获取或设置 StaticSlotValue。
        /// </summary>
        public object StaticSlotValue { get { return _val; } }

        internal void TryAssignStaticSlot(
            string paraRule,
            ref bool opened,
            ref int nextStaticSlot,
            string paraSeed,
            string groupKey)
        {
            var writes = _val != null && _val != System.DBNull.Value;
            StaticSlotId = TryAllocStaticSlotId(paraRule, _val, writes, ref opened, ref nextStaticSlot);
            if (StaticSlotId != null)
                StaticSlotName = StaticSlotMarks.FormatSetName(paraSeed, groupKey, StaticSlotId.Value);
            else
                StaticSlotName = null;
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
                hc.Add(_key);
                return;
            }
            var emit = PassesParaRule(paraRule, _val);
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            hc.Add(_key);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            if (StaticSlotId != null && !string.IsNullOrEmpty(StaticSlotName))
            {
                builder.Inner.setWithSlot(_key, _val, StaticSlotName, true, null, false, true);
                return;
            }
            builder.Inner.setI(_key, _val);
        }
    }
}
