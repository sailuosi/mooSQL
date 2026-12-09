namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 SumAsync 的调用节点（SumAsyncCall）。</summary>
public class SumAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 SumAsyncCall 的新实例。
    /// </summary>
    public SumAsyncCall() : base("SumAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitSumAsync(this);
}
