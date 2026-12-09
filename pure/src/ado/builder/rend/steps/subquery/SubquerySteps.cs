using System;
using System.Collections.Generic;
using mooSQL.utils;

namespace mooSQL.data
{
    /// <summary>from (select...) as alias — 存子步骤，不存 Action。</summary>
    public sealed class FromSubqueryStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 524349; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.From; } }

        private readonly string _asName;
        private readonly IReadOnlyList<IStep> _childSteps;

        /// <summary>
        /// 初始化 FromSubqueryStep 的新实例。
        /// </summary>
        public FromSubqueryStep(string asName, IReadOnlyList<IStep> childSteps)
        {
            _asName = asName;
            _childSteps = childSteps ?? ArrayCache.Empty<IStep>();
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_asName);
            ContributeChildSteps(ref hc, _childSteps, paraRule);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder)
        {
            var bro = builder.Inner.getBrotherBuilder();
            PrepareSQLBuilder.ReplaySteps(bro.Inner, _childSteps);
            var sql = bro.toSelect().sql;
            builder.Inner.current.from(string.Format("({0}) as {1} ", sql, _asName));
        }
    }

    /// <summary>JOIN (select...) as alias。</summary>
    public sealed class JoinSubqueryStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 524350; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Join; } }

        private readonly string _joinKey;
        private readonly string _asName;
        private readonly IReadOnlyList<IStep> _childSteps;

        /// <summary>
        /// 初始化 JoinSubqueryStep 的新实例。
        /// </summary>
        public JoinSubqueryStep(string joinKey, string asName, IReadOnlyList<IStep> childSteps)
        {
            _joinKey = joinKey;
            _asName = asName;
            _childSteps = childSteps ?? ArrayCache.Empty<IStep>();
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_joinKey);
            hc.Add(_asName);
            ContributeChildSteps(ref hc, _childSteps, paraRule);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder)
        {
            var bro = builder.Inner.getBrotherBuilder();
            PrepareSQLBuilder.ReplaySteps(bro.Inner, _childSteps);
            var sql = bro.toSelect().sql;
            builder.Inner.current.fromAppend(
                string.Format(" {0} ({1}) as {2} ", _joinKey, sql, _asName));
        }
    }

    /// <summary>select (select...) as alias。</summary>
    public sealed class SelectSubqueryStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 524351; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Select; } }

        private readonly string _asName;
        private readonly IReadOnlyList<IStep> _childSteps;

        /// <summary>
        /// 初始化 SelectSubqueryStep 的新实例。
        /// </summary>
        public SelectSubqueryStep(string asName, IReadOnlyList<IStep> childSteps)
        {
            _asName = asName;
            _childSteps = childSteps ?? ArrayCache.Empty<IStep>();
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_asName);
            ContributeChildSteps(ref hc, _childSteps, paraRule);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder)
        {
            var bro = builder.Inner.getBrotherBuilder();
            PrepareSQLBuilder.ReplaySteps(bro.Inner, _childSteps);
            var sql = bro.toSelect().sql;
            builder.Inner.current.select(string.Format("({0}) as {1} ", sql, _asName));
        }
    }

    /// <summary>where key op (select...)。</summary>
    public sealed class WhereSubqueryStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 524352; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly string _key;
        private readonly string _op;
        private readonly IReadOnlyList<IStep> _childSteps;

        /// <summary>
        /// 初始化 WhereSubqueryStep 的新实例。
        /// </summary>
        public WhereSubqueryStep(string key, string op, IReadOnlyList<IStep> childSteps)
        {
            _key = key;
            _op = op;
            _childSteps = childSteps ?? ArrayCache.Empty<IStep>();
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
                ContributeChildSteps(ref hc, _childSteps, paraRule);
                return;
            }
            var emit = true;
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            hc.Add(_key);
            hc.Add(_op);
            ContributeChildSteps(ref hc, _childSteps, paraRule);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder)
        {
            var bro = builder.Inner.getBrotherBuilder();
            PrepareSQLBuilder.ReplaySteps(bro.Inner, _childSteps);
            var sql = bro.toSelect().sql;
            builder.Inner.current.where(_key, " (" + sql + ") ", _op, false);
        }
    }

    /// <summary>where ( where-fragment )</summary>
    public sealed class WhereFragmentStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 524353; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly IReadOnlyList<IStep> _childSteps;

        /// <summary>
        /// 初始化 WhereFragmentStep 的新实例。
        /// </summary>
        public WhereFragmentStep(IReadOnlyList<IStep> childSteps)
        {
            _childSteps = childSteps ?? ArrayCache.Empty<IStep>();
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
                ContributeChildSteps(ref hc, _childSteps, paraRule);
                return;
            }
            var emit = true;
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            ContributeChildSteps(ref hc, _childSteps, paraRule);
        }

                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder)
        {
            var bro = builder.Inner.getBrotherBuilder();
            PrepareSQLBuilder.ReplaySteps(bro.Inner, _childSteps);
            var content = bro.buildWhereContent();
            builder.Inner.current.where("", " (" + content + ") ", "", false);
        }
    }

    /// <summary>whereOR：先开 or 模式拼条件再并入。</summary>
    public sealed class WhereORSubqueryStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 524354; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Where; } }

        private readonly IReadOnlyList<IStep> _childSteps;

        /// <summary>
        /// 初始化 WhereORSubqueryStep 的新实例。
        /// </summary>
        public WhereORSubqueryStep(IReadOnlyList<IStep> childSteps)
        {
            _childSteps = childSteps ?? ArrayCache.Empty<IStep>();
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
                ContributeChildSteps(ref hc, _childSteps, paraRule);
                return;
            }
            var emit = true;
            hc.Add(Id);
            hc.Add(emit ? 1 : 0);
            ContributeChildSteps(ref hc, _childSteps, paraRule);
        }

                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder)
        {
            var bro = builder.Inner.getBrotherBuilder();
            bro.or();
            PrepareSQLBuilder.ReplaySteps(bro.Inner, _childSteps);
            var t = bro.buildWhereContent();
            if (!string.IsNullOrWhiteSpace(t))
            {
                builder.Inner.orLeft().where(t).orRight();
            }
        }
    }

    /// <summary>withSelect / withAs：先开上重放后挂入 CTE。</summary>
    public sealed class WithSelectSubqueryStep : StepBase {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 524355; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Cte; } }

        private readonly string _name;
        private readonly IReadOnlyList<IStep> _childSteps;

        /// <summary>
        /// 初始化 WithSelectSubqueryStep 的新实例。
        /// </summary>
        public WithSelectSubqueryStep(string name, IReadOnlyList<IStep> childSteps)
        {
            _name = name;
            _childSteps = childSteps ?? ArrayCache.Empty<IStep>();
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
            hc.Add(_name);
            ContributeChildSteps(ref hc, _childSteps, paraRule);
        }
                /// <summary>
                /// Apply。
                /// </summary>
                public override void Apply(SQLBuilder builder)
        {
            var kit = builder.Inner.getBrotherBuilder();
            PrepareSQLBuilder.ReplaySteps(kit.Inner, _childSteps);
            var item = new SqlCTEItem();
            item.builder = kit.Inner;
            item.type = SqlCTEType.Select;
            item.asName = _name;
            builder.Inner.ApartGetCte().add(item);
        }
    }
}
