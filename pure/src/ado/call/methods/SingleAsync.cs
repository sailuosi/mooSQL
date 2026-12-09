namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 SingleAsync 的调用节点（SingleAsyncCall）。</summary>
public class SingleAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 SingleAsyncCall 的新实例。
    /// </summary>
    public SingleAsyncCall() : base("SingleAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitSingleAsync(this);
}
