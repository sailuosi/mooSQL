namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 AnyAsync 的调用节点（AnyAsyncCall）。</summary>
public class AnyAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 AnyAsyncCall 的新实例。
    /// </summary>
    public AnyAsyncCall() : base("AnyAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitAnyAsync(this);
}
