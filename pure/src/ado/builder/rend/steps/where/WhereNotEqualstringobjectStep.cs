namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereNotEqual(...).</summary>
    public sealed class WhereNotEqualstringobjectStep : WhereKeyCompareStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196731; } }
        /// <summary>
        /// 获取或设置 Op。
        /// </summary>
        protected override string Op { get { return "<>"; } }

        /// <summary>
        /// 初始化 WhereNotEqualstringobjectStep 的新实例。
        /// </summary>
        public WhereNotEqualstringobjectStep(string key, object val) : base(key, val) { }
    }
}
