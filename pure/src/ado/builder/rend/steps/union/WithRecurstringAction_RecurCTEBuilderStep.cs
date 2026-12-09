using System;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder 编排步骤。</summary>
    public sealed class WithRecurstringAction_RecurCTEBuilderStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 327753; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Cte; } }

        private readonly string _name;
        private readonly Action<RecurCTEBuilder> _buildRecur;

        /// <summary>
        /// 初始化 WithRecurstringAction_RecurCTEBuilderStep 的新实例。
        /// </summary>
        public WithRecurstringAction_RecurCTEBuilderStep(string name, Action<RecurCTEBuilder> buildRecur)
        {
            _name = name;
            _buildRecur = buildRecur;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_name);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder)
        {
            // 兼容旧 Apart / 队列中残留的本 Step：与门面 withRecur 同路径
            var rec = new RecurCTEBuilder();
            rec.setWithAsName(_name);
            rec.useBuilder(builder);
            _buildRecur(rec);
            rec.apply();
        }
    }
}
