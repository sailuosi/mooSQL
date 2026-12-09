namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 MaxAsync 的调用节点（MaxAsyncCall）。</summary>
public class MaxAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 MaxAsyncCall 的新实例。
    /// </summary>
    public MaxAsyncCall() : base("MaxAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitMaxAsync(this);
}
