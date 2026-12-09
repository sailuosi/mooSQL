using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.utils;

namespace mooSQL.data
{
    /// <summary>窗口函数 OVER 子句中间表示（Phase F P1）。Extension Token 链迁移目标。</summary>
    public sealed class WindowOverClause
    {
        /// <summary>
        /// 获取或设置 PartitionExpressions。
        /// </summary>
        public IReadOnlyList<string> PartitionExpressions { get; set; } = ArrayCache.Empty<string>();
        /// <summary>
        /// 获取或设置 OrderItems。
        /// </summary>
        public IReadOnlyList<WindowOrderItem> OrderItems { get; set; } = ArrayCache.Empty<WindowOrderItem>();
        /// <summary>
        /// 获取或设置 FrameClause。
        /// </summary>
        public string? FrameClause { get; set; }

        /// <summary>渲染 OVER 括号内正文（不含 OVER 关键字）。</summary>
        public string RenderBody()
        {
            var parts = new List<string>();
            if (PartitionExpressions.Count > 0)
                parts.Add("PARTITION BY " + string.Join(", ", PartitionExpressions));
            if (OrderItems.Count > 0)
            {
                var order = string.Join(", ", OrderItems.Select(i => i.Render()));
                parts.Add("ORDER BY " + order);
            }
            if (!string.IsNullOrEmpty(FrameClause))
                parts.Add(FrameClause!);
            return string.Join(" ", parts);
        }

        /// <summary>
        /// RenderWithFunction。
        /// </summary>
        public string RenderWithFunction(string functionSql, SQLExpression expression)
            => expression.windowOver(functionSql, RenderBody());
    }

    /// <summary>ORDER BY 项（含 NULLS FIRST/LAST）。</summary>
    public struct WindowOrderItem
    {
        /// <summary>
        /// 获取或设置 Expression。
        /// </summary>
        public string Expression { get; set; }
        /// <summary>
        /// 获取或设置 Descending。
        /// </summary>
        public bool Descending { get; set; }
        /// <summary>
        /// 获取或设置 NullsPosition。
        /// </summary>
        public string? NullsPosition { get; set; }

        /// <summary>
        /// Render。
        /// </summary>
        public string Render()
        {
            var s = Descending ? $"{Expression} DESC" : Expression;
            if (NullsPosition != null)
                s += " NULLS " + NullsPosition;
            return s;
        }
    }
}
