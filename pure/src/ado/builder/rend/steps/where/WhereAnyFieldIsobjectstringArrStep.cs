using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereAnyFieldIs(...).</summary>
    public sealed class WhereAnyFieldIsobjectstringArrStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196694; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly object _value;
        private readonly string[] _fields;

        /// <summary>
        /// 初始化 WhereAnyFieldIsobjectstringArrStep 的新实例。
        /// </summary>
        public WhereAnyFieldIsobjectstringArrStep(object value, params string[] fields)
        {
            _value = value;
            _fields = fields;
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
            var emit = PassesParaRule(paraRule, _value);
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.whereAnyFieldIs(_value, _fields);
    }
}
