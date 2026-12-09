namespace mooSQL.data
{
    /// <summary>
    /// 编排步骤家族；门面 <c>Enqueue</c> 按此更新计数（无 StepDelta）。
    /// </summary>
    public enum StepKind : byte
    {
        /// <summary>未知。</summary>
        Unknown = 0,

        /// <summary>SELECT 列。</summary>
        Select,
        /// <summary>DISTINCT。</summary>
        Distinct,
        /// <summary>TOP / SKIP / TAKE 分页。</summary>
        TopSkipTake,
        /// <summary>ORDER BY。</summary>
        OrderBy,
        /// <summary>GROUP BY。</summary>
        GroupBy,
        /// <summary>HAVING。</summary>
        Having,
        /// <summary>ROW_NUMBER。</summary>
        RowNumber,
        /// <summary>其它 SELECT 杂项。</summary>
        SelectMisc,

        /// <summary>FROM。</summary>
        From,
        /// <summary>JOIN。</summary>
        Join,
        /// <summary>PIVOT / UNPIVOT。</summary>
        PivotUnpivot,

        /// <summary>WHERE。</summary>
        Where,
        /// <summary>WHERE 控制。</summary>
        WhereControl,
        /// <summary>清空 WHERE。</summary>
        ClearWhere,

        /// <summary>SET。</summary>
        Set,
        /// <summary>SET 表级。</summary>
        SetTable,
        /// <summary>SET 行级。</summary>
        SetRow,
        /// <summary>清空 SELECT。</summary>
        ClearSelect,

        /// <summary>CTE。</summary>
        Cte,
        /// <summary>UNION。</summary>
        Union,
        /// <summary>MERGE。</summary>
        Merge,

        /// <summary>控制类步骤。</summary>
        Control,
        /// <summary>清空分页。</summary>
        ClearPage,
        /// <summary>其它。</summary>
        Other
    }
}
