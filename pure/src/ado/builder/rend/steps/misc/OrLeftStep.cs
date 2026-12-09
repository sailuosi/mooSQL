using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.orLeft().</summary>
    public sealed class OrLeftStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 458773; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.WhereControl; } }
                /// <summary>
                /// Instance。
                /// </summary>
                public static readonly OrLeftStep Instance = new OrLeftStep();
        private OrLeftStep() { }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(0);
        }
        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.orLeft();
    }
}
