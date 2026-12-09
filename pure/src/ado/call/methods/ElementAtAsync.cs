namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 ElementAtAsync 的调用节点（ElementAtAsyncCall）。</summary>
public class ElementAtAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 ElementAtAsyncCall 的新实例。
    /// </summary>
    public ElementAtAsyncCall() : base("ElementAtAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitElementAtAsync(this);
}
