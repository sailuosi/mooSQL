namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 FirstAsync 的调用节点（FirstAsyncCall）。</summary>
public class FirstAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 FirstAsyncCall 的新实例。
    /// </summary>
    public FirstAsyncCall() : base("FirstAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitFirstAsync(this);
}
