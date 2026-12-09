using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.ifs(...).</summary>
    public sealed class IfsboolStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 458753; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Control; } }
                private readonly bool _isPass;

        /// <summary>门控值；热路径 CollectBind 与 ContributeHash 同语义。</summary>
        internal bool IsPass { get { return _isPass; } }

        /// <summary>
        /// 初始化 IfsboolStep 的新实例。
        /// </summary>
        public IfsboolStep(bool isPass)
        {
            _isPass = isPass;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            opened = _isPass;
            hc.Add(Id);
            hc.Add(0);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.ifs(_isPass);
    }
}
