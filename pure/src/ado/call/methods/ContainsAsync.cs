namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 ContainsAsync 的调用节点（ContainsAsyncCall）。</summary>
public class ContainsAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 ContainsAsyncCall 的新实例。
    /// </summary>
    public ContainsAsyncCall() : base("ContainsAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitContainsAsync(this);
}
