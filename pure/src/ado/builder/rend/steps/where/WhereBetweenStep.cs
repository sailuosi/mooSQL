namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereBetween(...).</summary>
    public sealed class WhereBetweenStep<T> : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196695; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly string _key;
        private readonly T _minValue;
        private readonly T _maxValue;

        /// <summary>
        /// WhereBetweenStep。
        /// </summary>
        public WhereBetweenStep(string key, T minValue, T maxValue)
        {
            _key = key;
            _minValue = minValue;
            _maxValue = maxValue;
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
            var emit = true;
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            hc.Add(_key);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.whereBetween(_key, _minValue, _maxValue);
    }

    /// <summary>对应 SQLBuilder.whereNotBetween(...).</summary>
    public sealed class WhereNotBetweenStep<T> : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196696; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly string _key;
        private readonly T _minValue;
        private readonly T _maxValue;

        /// <summary>
        /// WhereNotBetweenStep。
        /// </summary>
        public WhereNotBetweenStep(string key, T minValue, T maxValue)
        {
            _key = key;
            _minValue = minValue;
            _maxValue = maxValue;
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
            var emit = true;
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            hc.Add(_key);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.whereNotBetween(_key, _minValue, _maxValue);
    }
}
