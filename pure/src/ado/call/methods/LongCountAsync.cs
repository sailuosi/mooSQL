namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 LongCountAsync 的调用节点（LongCountAsyncCall）。</summary>
public class LongCountAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 LongCountAsyncCall 的新实例。
    /// </summary>
    public LongCountAsyncCall() : base("LongCountAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitLongCountAsync(this);
}
