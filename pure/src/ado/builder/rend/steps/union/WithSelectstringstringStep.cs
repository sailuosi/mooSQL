using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.withSelect(...).</summary>
    public sealed class WithSelectstringstringStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 327754; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Cte; } }

        private readonly string _name;
        private readonly string _selectSQL;

        /// <summary>
        /// 初始化 WithSelectstringstringStep 的新实例。
        /// </summary>
        public WithSelectstringstringStep(string name, string selectSQL)
        {
            _name = name;
            _selectSQL = selectSQL;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_name);
            hc.Add(_selectSQL);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.withSelect(_name, _selectSQL);
    }
}
