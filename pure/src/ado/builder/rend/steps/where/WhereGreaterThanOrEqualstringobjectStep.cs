namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereGreaterThanOrEqual(...).</summary>
    public sealed class WhereGreaterThanOrEqualstringobjectStep : WhereKeyCompareStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196705; } }
        /// <summary>
        /// 获取或设置 Op。
        /// </summary>
        protected override string Op { get { return ">="; } }

        /// <summary>
        /// 初始化 WhereGreaterThanOrEqualstringobjectStep 的新实例。
        /// </summary>
        public WhereGreaterThanOrEqualstringobjectStep(string key, object val) : base(key, val) { }
    }
}
