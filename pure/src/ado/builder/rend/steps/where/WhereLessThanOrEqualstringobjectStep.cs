namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereLessThanOrEqual(...).</summary>
    public sealed class WhereLessThanOrEqualstringobjectStep : WhereKeyCompareStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196721; } }
        /// <summary>
        /// 获取或设置 Op。
        /// </summary>
        protected override string Op { get { return "<="; } }

        /// <summary>
        /// 初始化 WhereLessThanOrEqualstringobjectStep 的新实例。
        /// </summary>
        public WhereLessThanOrEqualstringobjectStep(string key, object val) : base(key, val) { }
    }
}
