using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.mergeDelete(...).</summary>
    public sealed class MergeDeleteboolStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 393229; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Merge; } }

        private readonly bool _thenDelete;

        /// <summary>
        /// 初始化 MergeDeleteboolStep 的新实例。
        /// </summary>
        public MergeDeleteboolStep(bool thenDelete)
        {
            _thenDelete = thenDelete;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_thenDelete);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.mergeDelete(_thenDelete);
    }
}
