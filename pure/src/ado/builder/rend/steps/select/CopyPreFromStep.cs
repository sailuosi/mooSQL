using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.copyPreFrom().</summary>
    public sealed class CopyPreFromStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65561; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.SelectMisc; } }

        /// <summary>
        /// Instance。
        /// </summary>
        public static readonly CopyPreFromStep Instance = new CopyPreFromStep();
        private CopyPreFromStep() { }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
        }
        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.copyPreFrom();
    }
}
