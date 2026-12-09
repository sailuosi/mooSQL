using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereNotLikeOrNull(...).</summary>
    public sealed class WhereNotLikeOrNullstringstringStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196737; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly string _key;
        private readonly string _val;

        /// <summary>
        /// 初始化 WhereNotLikeOrNullstringstringStep 的新实例。
        /// </summary>
        public WhereNotLikeOrNullstringstringStep(string key, string val)
        {
            _key = key;
            _val = val;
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
                return;
            }
            var emit = PassesParaRule(paraRule, _val);
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            hc.Add(_key);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.whereNotLikeOrNull(_key, _val);
    }
}
