namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 ElementAtOrDefaultAsync 的调用节点（ElementAtOrDefaultAsyncCall）。</summary>
public class ElementAtOrDefaultAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 ElementAtOrDefaultAsyncCall 的新实例。
    /// </summary>
    public ElementAtOrDefaultAsyncCall() : base("ElementAtOrDefaultAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitElementAtOrDefaultAsync(this);
}
