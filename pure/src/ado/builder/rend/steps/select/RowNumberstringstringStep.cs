using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.rowNumber(...).</summary>
    public sealed class RowNumberstringstringStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 65573; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.RowNumber; } }

        private readonly string _orderPart;
        private readonly string _asName;

        /// <summary>
        /// 初始化 RowNumberstringstringStep 的新实例。
        /// </summary>
        public RowNumberstringstringStep(string orderPart, string asName)
        {
            _orderPart = orderPart;
            _asName = asName;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_orderPart);
            hc.Add(_asName);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.rowNumber(_orderPart, _asName);
    }
}
