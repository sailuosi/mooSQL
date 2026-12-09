namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 AllAsync 的调用节点（AllAsyncCall）。</summary>
public class AllAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 AllAsyncCall 的新实例。
    /// </summary>
    public AllAsyncCall() : base("AllAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitAllAsync(this);
}
