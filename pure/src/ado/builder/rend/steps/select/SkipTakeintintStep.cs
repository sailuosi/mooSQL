using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.skipTake(...).</summary>
    public sealed class SkipTakeintintStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65582; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.TopSkipTake; } }

        private readonly int _skip;
        private readonly int _take;

        /// <summary>
        /// 初始化 SkipTakeintintStep 的新实例。
        /// </summary>
        public SkipTakeintintStep(int skip, int take)
        {
            _skip = skip;
            _take = take;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_skip);
            hc.Add(_take);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.skipTake(_skip, _take);
    }
}
