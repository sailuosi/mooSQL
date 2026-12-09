using System.Collections;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereNotIn(...).</summary>
    public sealed class WhereNotInstringEnumStep : WhereListStep, ILiveBindStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196733; } }

        private readonly IEnumerable _values;

        /// <summary>
        /// 初始化 WhereNotInstringEnumStep 的新实例。
        /// </summary>
        public WhereNotInstringEnumStep(string key, IEnumerable values)
            : base(key, values)
        {
            _values = values;
        }

        /// <summary>
        /// CollectLive。
        /// </summary>
        public IDelayPara CollectLive(SQLBuilder builder)
        {
            if (_values == null) return null;
            return builder.Inner.CreateDelayWhereIn(Key, " NOT IN ", () => WhereListBag.newBag(_values, builder.DBLive));
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            if (_values == null) return;
            builder.Inner.whereLiveInList(Key, " NOT IN ", () => WhereListBag.newBag(_values, builder.DBLive));
        }
    }
}
