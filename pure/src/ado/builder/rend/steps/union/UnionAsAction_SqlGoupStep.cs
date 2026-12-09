using System;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder 编排步骤。</summary>
    public sealed class UnionAsAction_SqlGoupStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 327751; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Union; } }

        private readonly Action<SqlGoup> _dogroup;

        /// <summary>
        /// 初始化 UnionAsAction_SqlGoupStep 的新实例。
        /// </summary>
        public UnionAsAction_SqlGoupStep(Action<SqlGoup> dogroup)
        {
            _dogroup = dogroup;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.unionAs(_dogroup);
    }
}
