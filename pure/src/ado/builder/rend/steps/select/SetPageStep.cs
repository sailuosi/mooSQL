namespace mooSQL.data
{
    /// <summary>对应 <see cref="SQLBuilder.setPage(int?, int?)"/>。</summary>
    public sealed class SetPageStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65580; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.TopSkipTake; } }

        private readonly int? _size;
        private readonly int? _num;
        /// <summary>
        /// 初始化 SetPageStep 的新实例。
        /// </summary>
        public SetPageStep(int? size, int? num)
        {
            _size = size;
            _num = num;
        }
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
        public override void Apply(SQLBuilder builder) => builder.Inner.setPage(_size, _num);
    }
}
