using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.join(...).</summary>
    public sealed class JoinstringstringstringStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 131078; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Join; } }

        private readonly string _targetTable;
        private readonly string _onLeft;
        private readonly string _onRight;

        /// <summary>
        /// 初始化 JoinstringstringstringStep 的新实例。
        /// </summary>
        public JoinstringstringstringStep(string targetTable, string onLeft, string onRight)
        {
            _targetTable = targetTable;
            _onLeft = onLeft;
            _onRight = onRight;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_targetTable);
            hc.Add(_onLeft);
            hc.Add(_onRight);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.join(_targetTable, _onLeft, _onRight);
    }
}
