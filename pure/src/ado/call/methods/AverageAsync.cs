namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 AverageAsync 的调用节点（AverageAsyncCall）。</summary>
public class AverageAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 AverageAsyncCall 的新实例。
    /// </summary>
    public AverageAsyncCall() : base("AverageAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitAverageAsync(this);
}
