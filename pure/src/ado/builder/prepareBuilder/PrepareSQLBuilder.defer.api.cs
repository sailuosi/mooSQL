using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>
    /// 自动生成：简单构�?API 的门面入队（�?tools/gen_sqlbuilder_steps.py 生成）�?
    /// 语法�?override 已迁�?<see cref="SQLBuilder.sugar.cs"/>，经 multi_enqueue 调用下列内核 Step�?
    /// </summary>
    public partial class PrepareSQLBuilder
    {
        // ---- control ----
        /// <summary>
        /// ifs。
        /// </summary>
        public override SQLBuilder ifs(bool isPass)
        {
            Opened = isPass;
            return Enqueue(new IfsboolStep(isPass));
        }


        // ---- select ----
        /// <summary>
        /// prefix。
        /// </summary>
        public override SQLBuilder prefix(string SQLString) => Enqueue(new PrefixstringStep(SQLString));

        /// <summary>
        /// subfix。
        /// </summary>
        public override SQLBuilder subfix(string SQLString) => Enqueue(new SubfixstringStep(SQLString));

        /// <summary>
        /// copyPreSelect。
        /// </summary>
        public override SQLBuilder copyPreSelect() => Enqueue(CopyPreSelectStep.Instance);

        /// <summary>
        /// copyPreFrom。
        /// </summary>
        public override SQLBuilder copyPreFrom() => Enqueue(CopyPreFromStep.Instance);

        /// <summary>
        /// copyPreWere。
        /// </summary>
        public override SQLBuilder copyPreWere() => Enqueue(CopyPreWereStep.Instance);

        /// <summary>
        /// selectWith。
        /// </summary>
        public override SQLBuilder selectWith(string queryOther) => Enqueue(new SelectWithstringStep(queryOther));

        /// <summary>
        /// selectSummary。
        /// </summary>
        public override SQLBuilder selectSummary(string queryOther) => Enqueue(new SelectSummarystringStep(queryOther));

        /// <summary>
        /// selectFormat。
        /// </summary>
        public override SQLBuilder selectFormat(string selectSQLPart, params object[] paras) => Enqueue(new SelectFormatstringobjectArrStep(selectSQLPart, paras));

        /// <summary>
        /// selectUnioned。
        /// </summary>
        public override SQLBuilder selectUnioned(string columns) => Enqueue(new SelectUnionedstringStep(columns));

        /// <summary>
        /// skipTake。
        /// </summary>
        public override SQLBuilder skipTake(int skip, int take) => Enqueue(new SkipTakeintintStep(skip, take));

        /// <summary>
        /// skip。
        /// </summary>
        public override SQLBuilder skip(int skip) => Enqueue(new SkipintStep(skip));

        /// <summary>
        /// take。
        /// </summary>
        public override SQLBuilder take(int skip) => Enqueue(new TakeintStep(skip));

        /// <summary>
        /// groupBy。
        /// </summary>
        public override SQLBuilder groupBy(string groupField) => Enqueue(new GroupBystringStep(groupField));

        /// <summary>
        /// having。
        /// </summary>
        public override SQLBuilder having(string havingStr) => Enqueue(new HavingstringStep(havingStr));

        /// <summary>
        /// rowNumber。
        /// </summary>
        public override SQLBuilder rowNumber() => Enqueue(RowNumberStep.Instance);

        /// <summary>
        /// rowNumberUse。
        /// </summary>
        public override SQLBuilder rowNumberUse(string numFieldName) => Enqueue(new RowNumberUsestringStep(numFieldName));

        /// <summary>
        /// rowNumber。
        /// </summary>
        public override SQLBuilder rowNumber(string orderPart) => Enqueue(new RowNumberstringStep(orderPart));

        /// <summary>
        /// rowNumber。
        /// </summary>
        public override SQLBuilder rowNumber(string orderPart, string asName) => Enqueue(new RowNumberstringstringStep(orderPart, asName));


        // ---- set ----
        /// <summary>
        /// setTable。
        /// </summary>
        public override SQLBuilder setTable(string tbName) => Enqueue(new SetTablestringStep(tbName));

        /// <summary>
        /// 写入基类配置，并入队以便 materialize 时同步到 Inner�?
        /// </summary>
        public override SQLBuilder configSetNull(UpdateSetNullOption option)
        {
            base.configSetNull(option);
            return Enqueue(new ConfigSetNullUpdateSetNullOptionStep(option));
        }

        /// <summary>
        /// configResultColumnName。
        /// </summary>
        public override SQLBuilder configResultColumnName(ResultColumnNameMode option)
        {
            base.configResultColumnName(option);
            return Enqueue(new ConfigResultColumnNameStep(option));
        }

        /// <summary>
        /// set。
        /// </summary>
        public override SQLBuilder set(string key, object val, bool paramed = true, Type type = null, bool updatable = true, bool insertable = true)
        {
            var step = new SetstringobjectboolTypeboolboolStep(key, val, paramed, type, updatable, insertable, DataFam.Undefined);
            step.TryAssignStaticSlot(_paraRule, ref _opened, ref _nextStaticSlot, CurrentParaSeed, CurrentSetGroupKey);
            return Enqueue(step);
        }

        /// <summary>
        /// set。
        /// </summary>
        public override SQLBuilder set(string key, object val, DataFam dataFam, bool paramed = true, Type type = null, bool updatable = true, bool insertable = true)
        {
            var step = new SetstringobjectboolTypeboolboolStep(key, val, paramed, type, updatable, insertable, dataFam);
            step.TryAssignStaticSlot(_paraRule, ref _opened, ref _nextStaticSlot, CurrentParaSeed, CurrentSetGroupKey);
            return Enqueue(step);
        }

        /// <summary>
        /// setJson。
        /// </summary>
        public override SQLBuilder setJson(string key, object val)
        {
            return set(key, val, DataFam.Json);
        }

        /// <summary>
        /// setVector。
        /// </summary>
        public override SQLBuilder setVector(string key, object val)
        {
            return set(key, SetValueNormalize.ForVector(val), DataFam.Vector);
        }

        /// <summary>
        /// setUJsonValue。
        /// </summary>
        public override SQLBuilder setUJsonValue(string key, string path, object val)
        {
            var step = new SetUJsonValuestringstringobjectStep(key, path, val);
            step.TryAssignStaticSlot(_paraRule, ref _opened, ref _nextStaticSlot, CurrentParaSeed, CurrentSetGroupKey);
            return Enqueue(step);
        }

        /// <summary>
        /// newRow。
        /// </summary>
        public override SQLBuilder newRow() => Enqueue(NewRowStep.Instance);

        /// <summary>
        /// addRow。
        /// </summary>
        public override SQLBuilder addRow() => Enqueue(AddRowStep.Instance);


        // ---- merge ----
        /// <summary>
        /// mergeAs。
        /// </summary>
        public override SQLBuilder mergeAs(string asName) => Enqueue(new MergeAsstringStep(asName));

        /// <summary>
        /// mergeOn。
        /// </summary>
        public override SQLBuilder mergeOn(string onPart) => Enqueue(new MergeOnstringStep(onPart));

        /// <summary>
        /// mergeDelete。
        /// </summary>
        public override SQLBuilder mergeDelete(bool thenDelete) => Enqueue(new MergeDeleteboolStep(thenDelete));


        // ---- union ----

        // withRecur：见 PrepareSQLBuilder.defer.b.cs（编排期展开�?

        /// <summary>
        /// withSelect。
        /// </summary>
        public override SQLBuilder withSelect(string name, string selectSQL) => Enqueue(new WithSelectstringstringStep(name, selectSQL));

        /// <summary>
        /// union。
        /// </summary>
        public override SQLBuilder union(bool isUnionAll = false, bool wrapSelect = true, string wrapAsName = "tmpunioned") => Enqueue(new UnionboolboolstringStep(isUnionAll, wrapSelect, wrapAsName));

        /// <summary>
        /// unionAs。
        /// </summary>
        public override SQLBuilder unionAs(Action<SqlGoup> dogroup) => Enqueue(new UnionAsAction_SqlGoupStep(dogroup));

        /// <summary>
        /// toggleToUnionOutor。
        /// </summary>
        public override SQLBuilder toggleToUnionOutor() => Enqueue(ToggleToUnionOutorStep.Instance);

        /// <summary>
        /// union。
        /// </summary>
        public override SQLBuilder union(Action<SQLBuilder> doUnion) => Enqueue(new UnionActStep(doUnion));


        // ---- from ----
        /// <summary>
        /// fromFormat。
        /// </summary>
        public override SQLBuilder fromFormat(string fromSQLPart, params object[] paras) => Enqueue(new FromFormatstringobjectArrStep(fromSQLPart, paras));

        /// <summary>
        /// join。
        /// </summary>
        public override SQLBuilder join(string joinSQLString) => Enqueue(new JoinstringStep(joinSQLString));

        /// <summary>
        /// join。
        /// </summary>
        public override SQLBuilder join(string targetTable, string onLeft, string onRight) => Enqueue(new JoinstringstringstringStep(targetTable, onLeft, onRight));

        /// <summary>
        /// joinFormat。
        /// </summary>
        public override SQLBuilder joinFormat(string JoinSQLPart, params object[] paras) => Enqueue(new JoinFormatstringobjectArrStep(JoinSQLPart, paras));

        /// <summary>
        /// pivot。
        /// </summary>
        public override SQLBuilder pivot(PivotItem SQLString) => Enqueue(new PivotPivotItemStep(SQLString));

        /// <summary>
        /// unpivot。
        /// </summary>
        public override SQLBuilder unpivot(UnpivotItem SQLString) => Enqueue(new UnpivotUnpivotItemStep(SQLString));

        /// <summary>
        /// pivot。
        /// </summary>
        public override SQLBuilder pivot(string aggregation, string field, List<string> values, string asName) => Enqueue(new PivotstringstringListstringstringStep(aggregation, field, values, asName));

        /// <summary>
        /// unpivot。
        /// </summary>
        public override SQLBuilder unpivot(string valueName, string fieldName, List<string> fields, string asName) => Enqueue(new UnpivotstringstringListstringstringStep(valueName, fieldName, fields, asName));


        // ---- misc ----
        /// <summary>
        /// pinLeft。
        /// </summary>
        public override SQLBuilder pinLeft() => Enqueue(PinLeftStep.Instance);

        /// <summary>
        /// pinRight。
        /// </summary>
        public override SQLBuilder pinRight() => Enqueue(PinRightStep.Instance);


        // ---- where ----
        /// <summary>
        /// where。
        /// </summary>
        public override SQLBuilder where(WhereFrag frag) => Enqueue(new WhereWhereFragStep(frag));

        /// <summary>
        /// pin。
        /// </summary>
        public override SQLBuilder pin(string SQL) => Enqueue(new PinstringStep(SQL));

        /// <summary>
        /// and。
        /// </summary>
        public override SQLBuilder and() => Enqueue(AndStep.Instance);

        /// <summary>
        /// or。
        /// </summary>
        public override SQLBuilder or() => Enqueue(OrStep.Instance);

        /// <summary>
        /// sink。
        /// </summary>
        public override SQLBuilder sink(string connector = "AND") => Enqueue(new SinkstringStep(connector));

        /// <summary>
        /// sinkNot。
        /// </summary>
        public override SQLBuilder sinkNot(string connector = "AND") => Enqueue(new SinkNotstringStep(connector));

        /// <summary>
        /// sinkOR。
        /// </summary>
        public override SQLBuilder sinkOR() => Enqueue(SinkORStep.Instance);

        /// <summary>
        /// sinkNotOR。
        /// </summary>
        public override SQLBuilder sinkNotOR() => Enqueue(SinkNotORStep.Instance);

        /// <summary>
        /// rise。
        /// </summary>
        public override SQLBuilder rise() => Enqueue(RiseStep.Instance);

        /// <summary>
        /// not。
        /// </summary>
        public override SQLBuilder not() => Enqueue(NotStep.Instance);

        /// <summary>
        /// whereLike。
        /// </summary>
        public override SQLBuilder whereLike(string key, object val) => Enqueue(new WhereLikestringobjectStep(key, val));

        /// <summary>
        /// whereLikes。
        /// </summary>
        public override SQLBuilder whereLikes(IEnumerable<string> keys, string val) => Enqueue(new WhereLikesEnumstringstringStep(keys, val));

        /// <summary>
        /// whereLikes。
        /// </summary>
        public override SQLBuilder whereLikes(string key, IEnumerable<string> vals, bool isOr = true) => Enqueue(new WhereLikesstringEnumstringboolStep(key, vals, isOr));

        /// <summary>
        /// whereLikesOr。
        /// </summary>
        public override SQLBuilder whereLikesOr(string key, params string[] vals) => Enqueue(new WhereLikesOrstringstringArrStep(key, vals));

        /// <summary>
        /// whereLikesAnd。
        /// </summary>
        public override SQLBuilder whereLikesAnd(string key, params string[] vals) => Enqueue(new WhereLikesAndstringstringArrStep(key, vals));

        /// <summary>
        /// whereLikeLeft。
        /// </summary>
        public override SQLBuilder whereLikeLeft(string key, object val) => Enqueue(new WhereLikeLeftstringobjectStep(key, val));

        /// <summary>
        /// whereNotLikeLeft。
        /// </summary>
        public override SQLBuilder whereNotLikeLeft(string key, string val) => Enqueue(new WhereNotLikeLeftstringstringStep(key, val));

        /// <summary>
        /// whereNotLikeLefts。
        /// </summary>
        public override SQLBuilder whereNotLikeLefts(string key, IEnumerable<string> vals) => Enqueue(new WhereNotLikeLeftsstringEnumstringStep(key, vals));

        /// <summary>
        /// whereNotLike。
        /// </summary>
        public override SQLBuilder whereNotLike(string key, object val) => Enqueue(new WhereNotLikestringobjectStep(key, val));

        /// <summary>
        /// whereInCore。
        /// </summary>
        protected override SQLBuilder whereInCore(string key, IEnumerable values) => Enqueue(new WhereInstringEnumStep(key, values));

        /// <summary>
        /// whereInGuid。
        /// </summary>
        public override SQLBuilder whereInGuid(string key, IEnumerable<Guid> OIDs) => Enqueue(new WhereInGuidstringEnumGuidStep(key, OIDs));

        /// <summary>
        /// whereInGuid。
        /// </summary>
        public override SQLBuilder whereInGuid(string key, IEnumerable<Guid?> OIDs) => Enqueue(new WhereInGuidstringEnumGuidNStep(key, OIDs));

        /// <summary>
        /// whereInGuid。
        /// </summary>
        public override SQLBuilder whereInGuid(string key, IEnumerable<string> OIDs) => Enqueue(new WhereInGuidstringEnumstringStep(key, OIDs));

        /// <summary>
        /// whereNotInCore。
        /// </summary>
        protected override SQLBuilder whereNotInCore(string key, IEnumerable values) => Enqueue(new WhereNotInstringEnumStep(key, values));

        /// <summary>
        /// whereFields。
        /// </summary>
        public override SQLBuilder whereFields(IEnumerable<string> fields, object value, int SinkMode = 0, string op = "=") => Enqueue(new WhereFieldsEnumstringobjectintstringStep(fields, value, SinkMode, op));

        /// <summary>
        /// where。
        /// </summary>
        public override SQLBuilder where(WhereListBag bag) => Enqueue(new WhereWhereListBagStep(bag));

        /// <summary>
        /// whereExist。
        /// </summary>
        public override SQLBuilder whereExist(string value) => Enqueue(new WhereExiststringStep(value));

        /// <summary>
        /// whereIf。
        /// </summary>
        public override SQLBuilder whereIf(bool? isTrue, string key, object val, string op = "=") => Enqueue(new WhereIfboolNstringobjectstringStep(isTrue, key, val, op));

        /// <summary>
        /// whereGuid。
        /// </summary>
        public override SQLBuilder whereGuid(string key, object val) => Enqueue(new WhereGuidstringobjectStep(key, val));

        /// <summary>
        /// where。
        /// </summary>
        public override SQLBuilder where(string key, object val, string op, bool paramed, Type t) => Enqueue(new WherestringobjectstringboolTypeStep(key, val, op, paramed, t));

        /// <summary>
        /// where。
        /// </summary>
        public override SQLBuilder where(string key, object val, string op, bool paramed, DataFam dataFam) => Enqueue(new WherestringobjectstringboolDataFamStep(key, val, op, paramed, dataFam));

        /// <summary>
        /// whereFormat。
        /// </summary>
        public override SQLBuilder whereFormat(string template, params object[] values) => Enqueue(new WhereFormatstringobjectArrStep(template, values));


    }
}
