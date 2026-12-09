namespace mooSQL.data.call
{
    /// <summary>
    /// LINQ 扩展方法 ThenInclude 的调用节点。
    /// </summary>
    public class ThenIncludeCall : MethodCall
    {
        /// <summary>
        /// Accept。
        /// </summary>
        public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitThenInclude(this);

        /// <summary>
        /// 初始化 ThenIncludeCall 的新实例。
        /// </summary>
        public ThenIncludeCall() : base("ThenInclude", null) { }
    }
}
