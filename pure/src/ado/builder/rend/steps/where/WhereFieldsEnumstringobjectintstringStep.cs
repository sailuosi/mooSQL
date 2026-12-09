using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereFields(...).</summary>
    public sealed class WhereFieldsEnumstringobjectintstringStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196698; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly IEnumerable<string> _fields;
        private readonly object _value;
        private readonly int _SinkMode;
        private readonly string _op;

        /// <summary>
        /// 初始化 WhereFieldsEnumstringobjectintstringStep 的新实例。
        /// </summary>
        public WhereFieldsEnumstringobjectintstringStep(IEnumerable<string> fields, object value, int SinkMode, string op)
        {
            _fields = fields;
            _value = value;
            _SinkMode = SinkMode;
            _op = op;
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
                hc.Add(_SinkMode);
                hc.Add(_op);
                return;
            }
            var emit = PassesParaRule(paraRule, _value);
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            hc.Add(_SinkMode);
            hc.Add(_op);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.whereFields(_fields, _value, _SinkMode, _op);
    }
}
