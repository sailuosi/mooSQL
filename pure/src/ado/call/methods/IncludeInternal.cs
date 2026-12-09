namespace mooSQL.data.call
{
    /// <summary>
    /// 编译器内部 Includes 链节点。
    /// </summary>
    public class IncludeInternalCall : MethodCall
    {
        /// <summary>
        /// Accept。
        /// </summary>
        public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitIncludeInternal(this);

        /// <summary>
        /// 初始化 IncludeInternalCall 的新实例。
        /// </summary>
        public IncludeInternalCall() : base("IncludeInternal", null) { }
    }
}
