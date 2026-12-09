using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.addRow().</summary>
    public sealed class AddRowStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 262194; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.SetRow; } }
                /// <summary>
                /// Instance。
                /// </summary>
                public static readonly AddRowStep Instance = new AddRowStep();
        private AddRowStep() { }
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
        public override void Apply(SQLBuilder builder) => builder.Inner.addRow();
    }
}
