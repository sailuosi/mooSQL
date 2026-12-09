namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereLessThan(...).</summary>
    public sealed class WhereLessThanstringobjectStep : WhereKeyCompareStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196722; } }
        /// <summary>
        /// 获取或设置 Op。
        /// </summary>
        protected override string Op { get { return "<"; } }

        /// <summary>
        /// 初始化 WhereLessThanstringobjectStep 的新实例。
        /// </summary>
        public WhereLessThanstringobjectStep(string key, object val) : base(key, val) { }
    }
}
