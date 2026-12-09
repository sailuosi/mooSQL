namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 MinAsync 的调用节点（MinAsyncCall）。</summary>
public class MinAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 MinAsyncCall 的新实例。
    /// </summary>
    public MinAsyncCall() : base("MinAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitMinAsync(this);
}
