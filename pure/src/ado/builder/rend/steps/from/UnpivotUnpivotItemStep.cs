using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.unpivot(...).</summary>
    public sealed class UnpivotUnpivotItemStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 131083; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.PivotUnpivot; } }

        private readonly UnpivotItem _SQLString;

        /// <summary>
        /// 初始化 UnpivotUnpivotItemStep 的新实例。
        /// </summary>
        public UnpivotUnpivotItemStep(UnpivotItem SQLString)
        {
            _SQLString = SQLString;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_SQLString);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.unpivot(_SQLString);
    }
}
