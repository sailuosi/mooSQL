using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.union(...).</summary>
    public sealed class UnionboolboolstringStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 327752; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Union; } }

        private readonly bool _isUnionAll;
        private readonly bool _wrapSelect;
        private readonly string _wrapAsName;

        /// <summary>
        /// 初始化 UnionboolboolstringStep 的新实例。
        /// </summary>
        public UnionboolboolstringStep(bool isUnionAll, bool wrapSelect, string wrapAsName)
        {
            _isUnionAll = isUnionAll;
            _wrapSelect = wrapSelect;
            _wrapAsName = wrapAsName;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_isUnionAll);
            hc.Add(_wrapSelect);
            hc.Add(_wrapAsName);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder) => builder.Inner.union(_isUnionAll, _wrapSelect, _wrapAsName);
    }
}
