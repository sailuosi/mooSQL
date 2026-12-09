using System;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>
    /// Prepare 专属能力在 Step 上的兼容桩。真正编排 / 模板缓存请用 usePrepareSQL。
    /// cast 重载已迁入 <see cref="SQLBuilder.sugar.cs"/>。
    /// </summary>
    public partial class StepBuilder
    {
        /// <summary>
        /// runBuild。
        /// </summary>
        public override void runBuild(bool? forceRun = null) { }

        /// <summary>
        /// useDeferred。
        /// </summary>
        public override SQLBuilder useDeferred(bool enabled = true) => this;

        /// <summary>
        /// useScriptTemplateCache。
        /// </summary>
        public override SQLBuilder useScriptTemplateCache(bool enabled = true) => this;

        /// <summary>
        /// 获取或设置 ScriptTemplateCacheHits。
        /// </summary>
        public override int ScriptTemplateCacheHits { get; }

        /// <summary>
        /// 获取或设置 ScriptTemplateCacheMisses。
        /// </summary>
        public override int ScriptTemplateCacheMisses { get; }

        /// <summary>
        /// record。
        /// </summary>
        public override SQLBuilder record()
        {
            throw new NotSupportedException("Apart record 需要 PrepareSQLBuilder，请使用 DB.usePrepareSQL()。");
        }

        /// <summary>
        /// stop。
        /// </summary>
        public override SQLApart stop()
        {
            throw new NotSupportedException("Apart stop 需要 PrepareSQLBuilder，请使用 DB.usePrepareSQL()。");
        }

        /// <summary>
        /// toApart。
        /// </summary>
        public override SQLApart toApart()
        {
            throw new NotSupportedException("toApart 需要 PrepareSQLBuilder，请使用 DB.usePrepareSQL()。");
        }

        /// <summary>
        /// addResolvedPara。
        /// </summary>
        public override SQLBuilder addResolvedPara(Parameter para)
        {
            if (para != null)
                Inner.ps.Add(para);
            return this;
        }

        /// <summary>
        /// 获取或设置 SelectFragmentCount。
        /// </summary>
        public override int SelectFragmentCount => ColumnCount;
        /// <summary>
        /// 获取或设置 FromFragmentCount。
        /// </summary>
        public override int FromFragmentCount => FromCount;
        /// <summary>
        /// 获取或设置 JoinCount。
        /// </summary>
        public override int JoinCount => 0;
        /// <summary>
        /// 获取或设置 FromTotalCount。
        /// </summary>
        public override int FromTotalCount => FromFragmentCount + JoinCount;
        /// <summary>
        /// 获取或设置 WhereConditionCount。
        /// </summary>
        public override int WhereConditionCount => ConditionCount;
        /// <summary>
        /// 获取或设置 OrderByCount。
        /// </summary>
        public override int OrderByCount => 0;
        /// <summary>
        /// 获取或设置 GroupByCount。
        /// </summary>
        public override int GroupByCount => 0;
        /// <summary>
        /// 获取或设置 HavingCount。
        /// </summary>
        public override int HavingCount => 0;
        /// <summary>
        /// 获取或设置 SetColumnCount。
        /// </summary>
        public override int SetColumnCount => 0;

        /// <summary>
        /// 获取或设置 HasSelect。
        /// </summary>
        public override bool HasSelect => SelectFragmentCount > 0;
        /// <summary>
        /// 获取或设置 HasFrom。
        /// </summary>
        public override bool HasFrom => FromTotalCount > 0;
        /// <summary>
        /// 获取或设置 HasWhere。
        /// </summary>
        public override bool HasWhere => WhereConditionCount > 0;
        /// <summary>
        /// 获取或设置 HasOrderBy。
        /// </summary>
        public override bool HasOrderBy => OrderByCount > 0;
        /// <summary>
        /// 获取或设置 HasGroupBy。
        /// </summary>
        public override bool HasGroupBy => GroupByCount > 0;
        /// <summary>
        /// 获取或设置 HasHaving。
        /// </summary>
        public override bool HasHaving => HavingCount > 0;

        /// <summary>
        /// 获取或设置 OrchestrationHash。
        /// </summary>
        public override int OrchestrationHash => 0;
    }
}
