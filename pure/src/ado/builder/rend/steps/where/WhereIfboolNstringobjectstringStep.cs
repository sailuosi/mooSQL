using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereIf(...).</summary>
    public sealed class WhereIfboolNstringobjectstringStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196708; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly bool? _isTrue;
        private readonly string _key;
        private readonly object _val;
        private readonly string _op;

        /// <summary>
        /// 初始化 WhereIfboolNstringobjectstringStep 的新实例。
        /// </summary>
        public WhereIfboolNstringobjectstringStep(bool? isTrue, string key, object val, string op)
        {
            _isTrue = isTrue;
            _key = key;
            _val = val;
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
                hc.Add(_key);
                hc.Add(_op);
                return;
            }
            var emit = PassesParaRule(paraRule, _val);
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            hc.Add(_key);
            hc.Add(_op);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.whereIf(_isTrue, _key, _val, _op);
    }
}
