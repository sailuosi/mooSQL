using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.where(...).</summary>
    public sealed class WhereWhereFragStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196744; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly WhereFrag _frag;

        /// <summary>
        /// 初始化 WhereWhereFragStep 的新实例。
        /// </summary>
        public WhereWhereFragStep(WhereFrag frag)
        {
            _frag = frag;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            if (!ConsumeOpened(ref opened))
            {
                hc.Add(Id);
                hc.Add(0);
                return;
            }
            var emit = true;
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.where(_frag);
    }
}
