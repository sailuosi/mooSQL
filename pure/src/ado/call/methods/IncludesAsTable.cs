namespace mooSQL.data.call
{
    /// <summary>
    /// LINQ 扩展方法 IncludesAsTable 的调用节点。
    /// </summary>
    public class IncludesAsTableCall : MethodCall
    {
        /// <summary>
        /// Accept。
        /// </summary>
        public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitIncludesAsTable(this);

        /// <summary>
        /// 初始化 IncludesAsTableCall 的新实例。
        /// </summary>
        public IncludesAsTableCall() : base("IncludesAsTable", null) { }
    }
}
