namespace mooSQL.data.call;

/// <summary>LINQ 扩展方法 SingleOrDefaultAsync 的调用节点（SingleOrDefaultAsyncCall）。</summary>
public class SingleOrDefaultAsyncCall : MethodCall
{
    /// <summary>
    /// 初始化 SingleOrDefaultAsyncCall 的新实例。
    /// </summary>
    public SingleOrDefaultAsyncCall() : base("SingleOrDefaultAsync", null) { }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor) => visitor.VisitSingleOrDefaultAsync(this);
}
