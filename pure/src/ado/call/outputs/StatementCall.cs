using System.Linq.Expressions;

namespace mooSQL.data.call;

/// <summary>
/// 将语句产物 <see cref="Expression"/> 回传到表达式访问器链（对齐 <see cref="ExpressionCall"/>）。
/// </summary>
public class StatementCall : MethodCall
{
    /// <summary>
    /// 初始化 StatementCall 的新实例。
    /// </summary>
    public StatementCall() : base("Statement", null)
    {
    }

    /// <summary>
    /// 获取或设置 Value。
    /// </summary>
    public Expression? Value { get; set; }

    /// <summary>
    /// Accept。
    /// </summary>
    public override MethodCall Accept(MethodVisitor visitor)
        => visitor.VisitStatement(this);
}
