using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereLikes(...).</summary>
    public sealed class WhereLikesEnumstringstringStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196727; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly IEnumerable<string> _keys;
        private readonly string _val;

        /// <summary>
        /// 初始化 WhereLikesEnumstringstringStep 的新实例。
        /// </summary>
        public WhereLikesEnumstringstringStep(IEnumerable<string> keys, string val)
        {
            _keys = keys;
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
                return;
            }
            var emit = PassesParaRule(paraRule, _val);
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.whereLikes(_keys, _val);
    }
}
