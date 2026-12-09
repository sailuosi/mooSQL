namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 CountAsync 的调用节点（CountAsyncCall）。</summary>
public class CountAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 CountAsyncCall 的新实例。
    /// </summary>
    public CountAsyncCall() : base("CountAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitCountAsync(this);
}
