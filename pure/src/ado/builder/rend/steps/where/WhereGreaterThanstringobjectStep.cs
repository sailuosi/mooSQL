namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereGreaterThan(...).</summary>
    public sealed class WhereGreaterThanstringobjectStep : WhereKeyCompareStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196706; } }
        /// <summary>
        /// 获取或设置 Op。
        /// </summary>
        protected override string Op { get { return ">"; } }

        /// <summary>
        /// 初始化 WhereGreaterThanstringobjectStep 的新实例。
        /// </summary>
        public WhereGreaterThanstringobjectStep(string key, object val) : base(key, val) { }
    }
}
