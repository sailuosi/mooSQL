namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 FirstOrDefaultAsync 的调用节点（FirstOrDefaultAsyncCall）。</summary>
public class FirstOrDefaultAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 FirstOrDefaultAsyncCall 的新实例。
    /// </summary>
    public FirstOrDefaultAsyncCall() : base("FirstOrDefaultAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitFirstOrDefaultAsync(this);
}
