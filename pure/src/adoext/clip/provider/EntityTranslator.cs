using mooSQL.data.model;
using mooSQL.data.utils;
using mooSQL.utils;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using System.Text;
using System.Text.RegularExpressions;


namespace mooSQL.data
{
    /// <summary>
    /// 实体转译
    /// </summary>
    public partial class EntityTranslator
    {

        private Func<EntityInfo,string> _onParseTableName;

        private Func<EntityColumn, object> _onLoadPKValue;

        private Action<SQLBuilder, EntityInfo, EntityTranslator> _onBuildFromTable;
        private Action<SQLBuilder, EntityInfo, EntityTranslator> _onBuildFromPart;

        private event Action<SQLBuilder, object, Type, EntityInfo> _onBeforeInsertEntity;
        private event Func<SQLBuilder,string,object,  EntityInfo,bool> _onInsertField;
        private event Action<SQLBuilder, object, Type, EntityInfo> _onReadyInsertEntity;

        private event Action<SQLBuilder, object, Type, EntityInfo> _onBeforeUpdateEntity;
        private event Func<SQLBuilder, string, object , EntityInfo,bool> _onUpdateField;
        private event Action<SQLBuilder, object, Type, EntityInfo> _onReadyUpdateEntity;

        private event Action<SQLBuilder, object, Type, EntityInfo> _onBeforeDeleteEntity;
        private event Action<SQLBuilder, object, Type, EntityInfo> _onReadyDeleteEntity;

        private event Action<QueryCondition, EntityInfo, SQLBuilder> _BeforeBuildQueryCondition;
        /// <summary>
        /// 构建条件部分事件
        /// </summary>
        public event Action<SQLBuilder, EntityInfo, EntityTranslator, QueryAction> onBuildWherePart;
        private List<string> ignoreUpdateFields;

        private List<string> includeUpdateFields;

        private List<string> ignoreInsertFields;

        private List<string> includeInsertField;
        /// <summary>
        /// 实体翻页器
        /// </summary>
        public EntityTranslator()
        {
            this.ignoreUpdateFields = new List<string>();
            this.ignoreInsertFields = new List<string>();
            this.includeInsertField = new List<string>();
            this.includeUpdateFields = new List<string>();

        }

        internal EntityTranslator BeforeBuildWhere(SQLBuilder kit,EntityInfo en,QueryAction qa) { 
            if(this.onBuildWherePart != null) { 

                this.onBuildWherePart(kit,en,this,qa);
            }
            return this;
        }

        private string parseTableName(EntityInfo en) {
            if (this._onParseTableName != null) { 
                return this._onParseTableName(en);
            }
            return en.DbTableName;
        }
        /// <summary>
        /// 表名的解析
        /// </summary>
        /// <param name="en"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        protected virtual string parseTableName(EntityInfo en,object row)
        {
            if (this._onParseTableName != null)
            {
                return this._onParseTableName(en);
            }
            if (en.Shard != null && en.Shard.IsActive && row == null)
            {
                var scope = ShardScope.Current;
                if (scope != null && scope.TryGet(en.Type, out var pt))
                {
                    var strategy = en.Shard.ResolveStrategy();
                    if (strategy != null)
                    {
                        var name = strategy.ResolvePoint(en, null, pt);
                        if (!string.IsNullOrWhiteSpace(name))
                            return name;
                    }
                }
            }
            if (en.LiveName == true) {
                foreach (var cepter in en.NameParses) { 
                    var name= cepter.Value.Parse(row);
                    if (!string.IsNullOrWhiteSpace(name)) { 
                        return name;
                    }
                }
            
            }
            return en.DbTableName;
        }

        /// <summary>
        /// 表名解析：若提供 <paramref name="loadName"/> 则优先取其返回值，否则按实体配置解析（含 LiveName / 全局回调）。
        /// </summary>
        private string resolveTableName(EntityInfo en, Func<string> loadName, object row)
        {
            if (loadName != null)
                return loadName() ?? string.Empty;
            return parseTableName(en, row);
        }
        private string resolveTableName(EntityInfo en, Func<string> loadName)
        {
            if (loadName != null)
                return loadName() ?? string.Empty;
            return parseTableName(en);
        }
        /// <summary>
        /// 构建插入语句  
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="EntityType"></param>
        /// <param name="en">实体元数据，可为 null 时按类型解析。</param>
        /// <param name="loadName">可选表名解析回调。</param>
        /// <returns>执行结果。</returns>
        public StatusResult prepareInsert(SQLBuilder builder, object entity, Type EntityType,EntityInfo en=null,Func<string> loadName=null)
        {
            if (entity == null)
            {
                return new StatusResult(false, "实体为空！");
            }
            if (en == null) {
                en = builder.DBLive.client.EntityCash.getEntityInfo(EntityType);
            }

            ShardDdlHelper.EnsureTableForInsert(builder.DBLive, en, entity);
            
            if (en.Insertable == false)
            {
                return new StatusResult(false, "实体类未标记为可插入！");
            }

            //触发插入解析前钩子
            this.fireBeforeInsert(builder, entity,EntityType, en);
            

            var setTableName = this.setSaveTable(builder, entity, en, loadName);
            if (!setTableName) {
                return new StatusResult(false, "实体类表名解析失败！无法创建插入语句。");
            }
            
            foreach (var col in en.Columns)
            {
                if (col.IsIgnore || col.IsOnlyIgnoreInsert || col.PropertyInfo == null) continue;
                if (!CanPersistColumn(col, forUpdate: false)) continue;
                //未设置或者基础表字段才进行更新
                if ((col.Kind == FieldKind.Base || col.Kind == FieldKind.None) == false) continue;
                //配置为忽略时，则忽略执行
                if (this.ignoreInsertFields.Count > 0 && this.ignoreInsertFields.Contains(col.PropertyName)) {
                    continue;
                }
                //配置了包含时，则只操作包含的字段
                if (this.includeInsertField.Count > 0 && this.ignoreInsertFields.Contains(col.PropertyName) == false) {
                    continue;
                }
                if (CheckEdition(builder.DBLive,col)==false) {
                    continue;
                }
                //如果自定义了字段的设置动作，并返回true,不再执行
                var val = col.GetEntityValue(entity, builder.Client);
                if (col.IsPrimarykey && val == null && !col.IsIdentity)
                {
                    // L2：AutoKey 优先；否则钩子 OnLoadPKValue。结果必须写回实体（只判 null，见设计 §4.2）
                    object generated = null;
                    if (!string.IsNullOrWhiteSpace(col.AutoKey))
                    {
                        generated = builder.Client.ResolveAutoKey(col.AutoKey, col.PropertyInfo.PropertyType);
                    }
                    else if (col.KeyGeneratorType != null)
                    {
                        generated = builder.Client.ActivateKeyGenerator(col);
                    }
                    else
                    {
                        generated = this.loadPKValue(col);
                    }

                    if (generated != null)
                    {
                        col.SetEntityValue(entity, generated, builder.Client);
                        val = generated;
                    }
                }
                // AutoValueInsert：仅 null 时填充并写回实体
                if (val == null && !string.IsNullOrWhiteSpace(col.AutoValueInsert))
                {
                    var autoVal = builder.Client.ResolveAutoValue(col.AutoValueInsert, col.PropertyInfo.PropertyType);
                    if (autoVal != null)
                    {
                        col.SetEntityValue(entity, autoVal, builder.Client);
                        val = autoVal;
                    }
                }
                setInsertFieldValue(builder, col, val,en);
            }

            //触发插入解析后钩子
            this.fireReadyInsert(builder, entity, EntityType, en);
            return new StatusResult(true, "");
        }

        /// <summary>
        /// 设置插入字段值逻辑
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="col"></param>
        /// <param name="val"></param>
        /// <param name="en"></param>
        protected virtual void setInsertFieldValue(SQLBuilder kit, EntityColumn col, object val, EntityInfo en) {
            bool seted = false;
            if (this._onInsertField != null)
            {
                seted = this.fireInsertField(kit, col.DbColumnName, val, en);
            }
            if (seted == false)
            {
                SetColumnValue(kit, col, val);
            }
        }

        /// <summary>
        /// 写列值：列级 TryConvert；失败抛错；成功按有效 DataFam set。
        /// </summary>
        protected virtual void SetColumnValue(SQLBuilder kit, EntityColumn col, object val)
        {
            var exp = kit.Dialect.expression;
            if (!exp.TryConvertColumnValue(col, val, out var v, out var fam))
            {
                throw new Exception(
                    $"列 {col.DbColumnName} 值无法按物理类型转换：{val}");
            }
            if (fam == DataFam.Undefined)
                kit.set(col.DbColumnName, v);
            else
                kit.set(col.DbColumnName, v, fam);
        }

        /// <summary>
        /// 乐观列转换（忽略 bool）。
        /// </summary>
        protected static object ConvertColumnValue(SQLExpression exp, EntityColumn col, object value)
            => exp.ConvertColumnValue(col, value);

        /// <summary>
        /// insert/update 前校验：空列名跳过；无公开 getter 则带属性名抛错，避免 Property Get method was not found。
        /// </summary>
        protected virtual bool CanPersistColumn(EntityColumn col, bool forUpdate)
        {
            if (col?.PropertyInfo == null)
                return false;
            if (string.IsNullOrWhiteSpace(col.DbColumnName))
                return false;
            if (col.PropertyInfo.GetGetMethod(nonPublic: false) == null
                && col.PropertyInfo.GetGetMethod(nonPublic: true) == null)
            {
                throw new InvalidOperationException(
                    "实体属性 '" + (col.PropertyName ?? col.PropertyInfo.Name)
                    + "'（列 '" + col.DbColumnName + "'）没有可用的 get 访问器，无法"
                    + (forUpdate ? "更新" : "插入") + "。请为该属性添加 getter，或使用 [SooColumn(IsColumn=false)] 忽略。");
            }
            return true;
        }
        /// <summary>
        /// 设置增删改的目标数据库表名解析部分
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="en"></param>
        /// <param name="loadName"></param>
        /// <returns></returns>
        protected virtual bool setSaveTable(SQLBuilder builder, object entity, EntityInfo en = null, Func<string> loadName = null){
            string tbname = resolveTableName(en, loadName, entity);
            if (tbname.HasText())
            {
                builder.setTable(tbname);
                return true;
            }
            return false;
        }
        /// <summary>
        /// setSaveTableByEn。
        /// </summary>
        protected virtual bool setSaveTableByEn(SQLBuilder builder, EntityInfo en, Func<string> loadName = null)
        {
            string tbname = resolveTableName(en, loadName, en);
            if (tbname.HasText())
            {
                builder.setTable(tbname);
                return true;
            }
            return false;
        }
        /// <summary>
        /// 检查是否允许修改字段
        /// </summary>
        /// <param name="DB"></param>
        /// <param name="col"></param>
        /// <returns></returns>
        protected virtual bool CheckEdition(DBInstance DB, EntityColumn col) {
            if (DB.config.edition.HasText() == false)
            {//连接位未配置版本，视为通过
                return true;
            }
            var eds = col.Editions;
            if (eds == null || eds.Count == 0 )
            {//字段未配置版本，视为全版本可用
                return true;
            }
            if (eds.Contains(DB.config.edition) == false) {
                return false;
            }
            return true;
        }
        /// <summary>
        /// 构建更新语句
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="EntityType"></param>
        /// <param name="en">实体元数据。</param>
        /// <param name="loadName">可选表名解析回调。</param>
        /// <returns>执行结果。</returns>
        public StatusResult prepareUpdate(SQLBuilder builder, object entity, Type EntityType, EntityInfo en = null,Func<string> loadName=null)
        {
            if (entity == null)
            {
                return new StatusResult(false, "实体为空！");
            }
            if (en == null)
            {
                en = builder.DBLive.client.EntityCash.getEntityInfo(EntityType);
            }
            if (en.Updatable == false)
                return new StatusResult(false, "实体类未标记为可更新！");

            //触发更新解析前钩子
            this.fireBeforeUpdate(builder, entity, EntityType, en);

            //if (string.IsNullOrWhiteSpace(en.DbTableName))
            //{
            //    return new StatusResult(false, "实体类未标记对应的数据库表！");
            //}

            var str= setSaveTable(builder,entity,en,loadName);
            string tbname = resolveTableName(en, loadName, entity);
            if (str==false)
            {
                return new StatusResult(false, "实体类无法确定目标写入表！");
            }
            bool gotWhere = false;
            foreach (var col in en.Columns)
            {
                if (col.IsIgnore || col.IsOnlyIgnoreUpdate) continue;
                if (!CanPersistColumn(col, forUpdate: true)) continue;
                //未设置或者基础表字段才进行更新
                if ((col.Kind== FieldKind.Base || col.Kind== FieldKind.None)==false) continue;
                if (CheckEdition(builder.DBLive, col) == false)
                {
                    continue;
                }
                var val = col.GetEntityValue(entity, builder.Client);
                // 主键始终参与 WHERE，不受 includeUpdate / ignoreUpdate 过滤；不套 AutoValueUpdate
                if (col.IsPrimarykey)
                {
                    val = ConvertColumnValue(builder.Dialect.expression, col, val);
                    if (val == null)
                    {
                        return new StatusResult(false, "无法更新！要更新的实体属性其where条件字段值为空！");
                    }
                    builder.where(col.DbColumnName, val);
                    gotWhere = true;
                    continue;
                }
                // AutoValueUpdate：仅 null 时填充并写回实体
                if (val == null && !string.IsNullOrWhiteSpace(col.AutoValueUpdate))
                {
                    var autoVal = builder.Client.ResolveAutoValue(col.AutoValueUpdate, col.PropertyInfo.PropertyType);
                    if (autoVal != null)
                    {
                        col.SetEntityValue(entity, autoVal, builder.Client);
                        val = autoVal;
                    }
                }
                val = ConvertColumnValue(builder.Dialect.expression, col, val);
                //配置为忽略时，则忽略执行
                if (this.ignoreUpdateFields.Count > 0 && this.ignoreUpdateFields.Contains(col.PropertyName))
                {
                    continue;
                }
                //配置了包含时，则只操作包含的字段
                if (this.includeUpdateFields.Count > 0 && this.includeUpdateFields.Contains(col.PropertyName) == false)
                {
                    continue;
                }

                //如果自定义了字段的设置动作，并返回true,不再执行
                setUpdateFieldValue(builder, col, val,en);
            }
            //触发更新解析后钩子
            this.fireReadyUpdate(builder, entity, EntityType, en);
            if (gotWhere == false && builder.ConditionCount == 0)
            {
                return new StatusResult(false, "无法更新！未找到主键或者where条件未定义！");
            }

            return new StatusResult(true, "");
        }

        /// <summary>
        /// 为 UpdateBatch 多行填值：与 <see cref="prepareUpdate"/> 相同的 SET 列规则，
        /// 但主键写入 <c>set</c>（作 ON 键），不写 WHERE。配合 <c>newRow</c> 使用。
        /// </summary>
        public StatusResult prepareUpdateBatch(SQLBuilder builder, object entity, Type EntityType, EntityInfo en = null, Func<string> loadName = null)
        {
            if (entity == null)
            {
                return new StatusResult(false, "实体为空！");
            }
            if (en == null)
            {
                en = builder.DBLive.client.EntityCash.getEntityInfo(EntityType);
            }
            if (en.Updatable == false)
                return new StatusResult(false, "实体类未标记为可更新！");

            this.fireBeforeUpdate(builder, entity, EntityType, en);

            var str = setSaveTable(builder, entity, en, loadName);
            if (str == false)
            {
                return new StatusResult(false, "实体类无法确定目标写入表！");
            }

            var gotKey = false;
            var gotSet = false;
            foreach (var col in en.Columns)
            {
                if (col.IsIgnore || col.IsOnlyIgnoreUpdate) continue;
                if (!CanPersistColumn(col, forUpdate: true)) continue;
                if ((col.Kind == FieldKind.Base || col.Kind == FieldKind.None) == false) continue;
                if (CheckEdition(builder.DBLive, col) == false)
                {
                    continue;
                }
                var val = col.GetEntityValue(entity, builder.Client);
                if (col.IsPrimarykey)
                {
                    val = ConvertColumnValue(builder.Dialect.expression, col, val);
                    if (val == null)
                    {
                        return new StatusResult(false, "无法更新！要更新的实体属性其where条件字段值为空！");
                    }
                    builder.set(col.DbColumnName, val);
                    gotKey = true;
                    continue;
                }
                // AutoValueUpdate：仅 null 时填充并写回实体
                if (val == null && !string.IsNullOrWhiteSpace(col.AutoValueUpdate))
                {
                    var autoVal = builder.Client.ResolveAutoValue(col.AutoValueUpdate, col.PropertyInfo.PropertyType);
                    if (autoVal != null)
                    {
                        col.SetEntityValue(entity, autoVal, builder.Client);
                        val = autoVal;
                    }
                }
                val = ConvertColumnValue(builder.Dialect.expression, col, val);
                if (this.ignoreUpdateFields.Count > 0 && this.ignoreUpdateFields.Contains(col.PropertyName))
                {
                    continue;
                }
                if (this.includeUpdateFields.Count > 0 && this.includeUpdateFields.Contains(col.PropertyName) == false)
                {
                    continue;
                }

                setUpdateFieldValue(builder, col, val, en);
                gotSet = true;
            }
            this.fireReadyUpdate(builder, entity, EntityType, en);
            if (!gotKey)
            {
                return new StatusResult(false, "无法更新！未找到主键！");
            }
            if (!gotSet)
            {
                return new StatusResult(false, "无有效更新字段！");
            }

            return new StatusResult(true, "");
        }

        /// <summary>
        /// 按成员字典准备 UPDATE（脏字段 / 累加）。键以 '$' 前缀表示 col = col + @delta。
        /// 主键始终从实体读取写入 WHERE；includeUpdate 临时覆盖后恢复。
        /// </summary>
        public StatusResult prepareUpdateMembers(
            SQLBuilder builder,
            object entity,
            Type entityType,
            IReadOnlyDictionary<string, object> members,
            EntityInfo en = null,
            Func<string> loadName = null)
        {
            if (entity == null)
                return new StatusResult(false, "实体为空！");
            if (members == null || members.Count == 0)
                return new StatusResult(false, "无更新字段！");
            if (en == null)
                en = builder.DBLive.client.EntityCash.getEntityInfo(entityType);
            if (en.Updatable == false)
                return new StatusResult(false, "实体类未标记为可更新！");

            this.fireBeforeUpdate(builder, entity, entityType, en);

            if (setSaveTable(builder, entity, en, loadName) == false)
                return new StatusResult(false, "实体类无法确定目标写入表！");

            bool gotWhere = false;
            var exp = builder.Dialect.expression;
            foreach (var col in en.Columns)
            {
                if (!col.IsPrimarykey) continue;
                if (col.IsIgnore) continue;
                var pkVal = ConvertColumnValue(exp, col, col.GetEntityValue(entity, builder.Client));
                if (pkVal == null)
                    return new StatusResult(false, "无法更新！要更新的实体属性其where条件字段值为空！");
                builder.where(col.DbColumnName, pkVal);
                gotWhere = true;
            }
            if (!gotWhere && builder.ConditionCount == 0)
                return new StatusResult(false, "无法更新！未找到主键或者where条件未定义！");

            int setCount = 0;
            foreach (var kv in members)
            {
                if (!TryResolveDirtyMember(en, kv.Key, out var col, out var isCumulation))
                    continue;
                if (col.IsPrimarykey || col.IsIgnore || col.IsOnlyIgnoreUpdate) continue;
                if ((col.Kind == FieldKind.Base || col.Kind == FieldKind.None) == false) continue;
                if (CheckEdition(builder.DBLive, col) == false) continue;

                var memberVal = ConvertColumnValue(exp, col, kv.Value);
                if (isCumulation)
                {
                    setCumulationFieldValue(builder, col, memberVal);
                }
                else
                {
                    setUpdateFieldValue(builder, col, memberVal, en);
                }
                setCount++;
            }

            this.fireReadyUpdate(builder, entity, entityType, en);
            if (setCount == 0)
                return new StatusResult(false, "无有效更新字段！");
            return new StatusResult(true, "");
        }

        static bool TryResolveDirtyMember(EntityInfo en, string key, out EntityColumn col, out bool isCumulation)
        {
            col = null;
            isCumulation = false;
            if (string.IsNullOrEmpty(key)) return false;
            string name = key;
            if (key[0] == '$')
            {
                isCumulation = true;
                name = key.Substring(1);
            }
            foreach (var c in en.Columns)
            {
                if (string.Equals(c.PropertyName, name, StringComparison.Ordinal))
                {
                    col = c;
                    return true;
                }
            }
            return false;
        }

        /// <summary>数值累加：SET col = col + @delta（paramed 表达式）。</summary>
        protected virtual void setCumulationFieldValue(SQLBuilder kit, EntityColumn col, object delta)
        {
            // 非参数化片段：列名 + 运算符；delta 走参数
            // 形如：Score = Score + @p  —— 用 set(key, rawExpr, paramed:false) 无法自动加参，
            // 故采用：set(col, 拼接后由方言处理较难)；简化为两次——先参数化 delta 到表达式。
            var colName = col.DbColumnName;
            delta = ConvertColumnValue(kit.Dialect.expression, col, delta);
            // 使用参数化 set 的变体：值侧写成 "col+{value}" 不成立。
            // 实践：set(colName, delta) 会变成 col=@p；累加需 raw。
            // 将 delta 作为独立参数名嵌入 raw 字符串风险高；此处用 builder.set(col, col + "+" + literal) 仅数值。
            if (delta == null)
            {
                kit.set(colName, colName, false);
                return;
            }
            if (delta is string s)
            {
                // 字符串累加：方言差异大，首期按字面拼接并参数化整体较难，退化为直接 set 新值由调用方 Cumulate 已改 CLR。
                kit.set(colName, s);
                return;
            }
            // 数值：col = col + @p —— 通过 paramed:false 注入 "col+@?" 不可靠；
            // 使用：set(colName, 表达式字符串, false)，并把数字内联（仅限数值类型，防注入）。
            if (delta is byte || delta is sbyte || delta is short || delta is ushort
                || delta is int || delta is uint || delta is long || delta is ulong
                || delta is float || delta is double || delta is decimal)
            {
                var lit = Convert.ToString(delta, System.Globalization.CultureInfo.InvariantCulture);
                kit.set(colName, colName + "+" + lit, false);
                return;
            }
            kit.set(colName, delta);
        }

        /// <summary>
        /// 设置update语句的字段解析逻辑
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="col"></param>
        /// <param name="val"></param>
        /// <param name="en"></param>
        protected virtual void setUpdateFieldValue(SQLBuilder kit, EntityColumn col, object val, EntityInfo en)
        {
            bool seted = false;
            if (this._onUpdateField != null)
            {
                seted = this.fireUpdateField(kit, col.DbColumnName, val, en);
            }
            if (seted == false)
            {
                SetColumnValue(kit, col, val);
            }
        }
        /// <summary>
        /// 设置主键条件
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="en"></param>
        /// <exception cref="Exception"></exception>
        public virtual void setPKWhere(SQLBuilder builder, object entity, EntityInfo en)
        {
            bool gotWhere = false;
            var pks = en.GetPK();
            foreach (var col in pks)
            {
                var raw = col.GetEntityValue(entity, builder.Client);
                if (raw == null)
                {
                    throw new Exception("设置主键失败！要操作的实体属性其where条件字段值为空！");
                }
                ApplyPkWhere(builder, col.DbColumnName, col, raw);
                gotWhere = true;
            }
            if (gotWhere == false && builder.ConditionCount == 0)
            {
                throw new Exception("设置主键失败！未找到主键或者where条件未定义！");
            }
        }
        /// <summary>
        /// 设置主键条件
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="entitys"></param>
        /// <param name="en"></param>
        /// <exception cref="Exception"></exception>
        public virtual void setPKWhereRange(SQLBuilder builder, IEnumerable entitys, EntityInfo en)
        {
            bool gotWhere = false;
            var pks = en.GetPK();
            var exp = builder.Dialect.expression;
            if (pks.Count == 1)
            {
                var pkValues = new List<object>();
                var pkCol = pks[0];
                foreach (var row in entitys)
                {
                    var raw = pkCol.GetEntityValue(row, builder.Client);
                    if (!exp.TryConvertColumnValue(pkCol, raw, out var val, out _))
                        continue;
                    if (val != null)
                        pkValues.Add(val);
                }
                if (pkValues.Count == 0)
                    builder.where("1=2");
                else if (pkValues.TrueForAll(x => x is Guid))
                    builder.whereInGuid(pkCol.DbColumnName, pkValues.Cast<Guid>());
                else
                    builder.whereIn(pkCol.DbColumnName, pkValues);
                gotWhere = true;
            }
            else if (pks.Count > 1) {
                //联合主键，需要用or处理
                builder.sinkOR();
                foreach (var row in entitys) {
                    builder.sink();
                    foreach (var col in pks) {
                        var raw = col.GetEntityValue(row, builder.Client);
                        if (raw != null)
                            ApplyPkWhere(builder, col.DbColumnName, col, raw);
                    }
                    builder.rise();
                }
                builder.rise();
                gotWhere = true;
            }

            if (gotWhere == false && builder.ConditionCount == 0)
            {
                throw new Exception("设置主键失败！未找到主键或者where条件未定义！");
            }
        }
        /// <summary>
        /// setPKWhereRangeByValues。
        /// </summary>
        public virtual void setPKWhereRangeByValues(SQLBuilder builder, IEnumerable vals, EntityInfo en)
        {
            bool gotWhere = false;
            var pks = en.GetPK();
            if (pks.Count == 1)
            {
                var pkCol = pks[0];
                var exp = builder.Dialect.expression;
                var pkValues = new List<object>();
                foreach (var v in vals)
                {
                    if (!exp.TryConvertColumnValue(pkCol, v, out var converted, out _))
                        continue;
                    if (converted != null)
                        pkValues.Add(converted);
                }
                if (pkValues.Count == 0)
                    builder.where("1=2");
                else if (pkValues.TrueForAll(x => x is Guid))
                    builder.whereInGuid(pkCol.DbColumnName, pkValues.Cast<Guid>());
                else
                    builder.whereIn(pkCol.DbColumnName, pkValues);
                gotWhere = true;
            }
            else if (pks.Count > 1)
            {
                //联合主键，需要用or处理
                throw new NotSupportedException("联合主键实体删除不支持按单个主键集合！");

            }

            if (gotWhere == false && builder.ConditionCount == 0)
            {
                throw new Exception("设置主键失败！未找到主键或者where条件未定义！");
            }
        }
        /// <summary>
        /// 构建删除语句
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="en"></param>
        /// <param name="loadName">可选：显式提供本次语句的物理表名，为 null 时走 <see cref="parseTableName(EntityInfo, object)"/>。</param>
        public bool prepareDelete<T>(SQLBuilder builder, T entity, EntityInfo en = null, Func<string> loadName = null)
        {
            if (entity == null)
            {
                return false;
            }
            prepareDelete(builder, (object)entity, typeof(T), loadName);
            return true;
        }
        /// <summary>
        /// 构建删除语句
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="type">实体类型。</param>
        /// <param name="loadName">可选表名解析回调。</param>
        public void prepareDelete(SQLBuilder builder, object entity, Type type, Func<string> loadName = null)
        {
            if (entity == null)
            {
                return;
            }
            var en = builder.DBLive.client.EntityCash.getEntityInfo(type);
            //触发删除解析前钩子
            this.fireBeforeDelete(builder, entity, type, en);
            string tbname = resolveTableName(en, loadName, entity);
            if (tbname.HasText())
            {
                builder.setTable(tbname);
            }
            setPKWhere(builder, entity, en);
            //触发删除解析后钩子
            this.fireReadyDelete(builder, entity, type, en);
        }
        /// <summary>
        /// 准备删除
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="en"></param>
        /// <param name="ids"></param>
        /// <param name="loadName">可选表名解析回调。</param>
        /// <exception cref="NotSupportedException"></exception>
        public void prepareDelete(SQLBuilder builder, EntityInfo en, IEnumerable ids, Func<string> loadName = null) {
            if (ids == null) {
                return;
            }
            //触发删除解析前钩子
            this.fireBeforeDelete(builder, ids, en.Type, en);
            var pks = en.GetPK();
            if (pks.Count != 1)
            {
                throw new NotSupportedException("当前实体的主键信息不匹配！");
            }
            var pk = pks[0];
            string tbname = resolveTableName(en, loadName, null);
            if (tbname.HasText())
            {
                builder.setTable(tbname);
            }
            var exp = builder.Dialect.expression;
            var converted = new List<object>();
            foreach (var id in ids)
            {
                if (id == null) continue;
                converted.Add(ConvertColumnValue(exp, pk, id));
            }
            builder.whereIn(pk.DbColumnName, converted);

            //触发删除解析后钩子
            this.fireReadyDelete(builder, ids, en.Type, en);
        }
        /// <summary>
        /// 增加尾缀T，防止参数名模糊匹配错误
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="id"></param>
        /// <param name="loadName"></param>
        public void prepareDeleteByIdT<T>(SQLBuilder builder,  object id, Func<string> loadName = null) {
            var en = builder.Client.EntityCash.getEntityInfo<T>();
             prepareDeleteById(builder,en,id,loadName);
        }
        /// <summary>
        /// prepareDeleteByIdsT<T>。
        /// </summary>
        public void prepareDeleteByIdsT<T>(SQLBuilder builder, IEnumerable id, Func<string> loadName = null)
        {
            var en = builder.Client.EntityCash.getEntityInfo<T>();
            prepareDeleteByIds(builder, en, id, loadName);
        }
        /// <summary>
        /// 按ID删除
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="en"></param>
        /// <param name="id"></param>
        /// <param name="loadName"></param>
        /// <exception cref="NotSupportedException"></exception>
        /// <exception cref="Exception"></exception>
        public void prepareDeleteById(SQLBuilder builder, EntityInfo en, object id, Func<string> loadName = null)
        {
            if (id == null)
            {
                return;
            }
            //触发删除解析前钩子
            this.fireBeforeDelete(builder, id, en.Type, en);
            var pks = en.GetPK();
            if (pks.Count != 1)
            {
                throw new NotSupportedException("当前实体的主键信息不匹配！");
            }
            var pk = pks[0];

            var str= setSaveTable(builder,id,en,loadName);
            if (str==false)
            {
                throw new Exception("实体类无法确定目标写入表！");
            }
            ApplyPkWhere(builder, pk.DbColumnName, pk, id);

            //触发删除解析后钩子
            this.fireReadyDelete(builder, id, en.Type, en);
        }

        /// <summary>
        /// prepareDeleteByIds。
        /// </summary>
        public void prepareDeleteByIds(SQLBuilder builder, EntityInfo en, IEnumerable vals, Func<string> loadName = null)
        {
            if (vals == null)
            {
                return;
            }
            //触发删除解析前钩子
            this.fireBeforeDelete(builder, vals, en.Type, en);
            var pks = en.GetPK();
            if (pks.Count != 1)
            {
                throw new NotSupportedException("当前实体的主键信息不匹配！");
            }
            var pk = pks[0];

            var str = setSaveTableByEn(builder, en, loadName);
            if (str == false)
            {
                throw new Exception("实体类无法确定目标写入表！");
            }
            setPKWhereRangeByValues(builder, vals,en);

            //触发删除解析后钩子
            this.fireReadyDelete(builder, vals, en.Type, en);
        }

        /// <summary>
        /// 执行更新
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="updateKey"></param>
        /// <param name="loadName">可选：显式提供本次语句的物理表名，为 null 时走 <see cref="parseTableName(EntityInfo, object)"/>。</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public int updateByFieild<T>(SQLBuilder builder, T entity, string updateKey, Func<string> loadName = null)
        {
            if(entity==null) return 0;
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));

            //触发更新解析前钩子
            this.fireBeforeUpdate(builder, entity, en.Type, en);

            //解析表名
            var str= setSaveTable(builder,entity,en,loadName);
            if (str==false)
            {
                throw new Exception("实体类无法确定目标写入表！");
            }

            bool gotWhere = false;
            var exp = builder.Dialect.expression;
            foreach (var col in en.Columns)
            {
                if (col.IsIgnore || col.IsOnlyIgnoreUpdate) continue;
                //未设置或者基础表字段才进行更新
                if ((col.Kind == FieldKind.Base || col.Kind == FieldKind.None) == false) continue;
                var val = ConvertColumnValue(exp, col, col.GetEntityValue(entity, builder.Client));
                if (col.PropertyName == updateKey)
                {
                    if (val == null)
                    {
                        throw new Exception("无法更新！要更新的实体属性其where条件字段值为空！");
                    }
                    builder.where(col.DbColumnName, val);
                    gotWhere = true;
                    continue;
                }
                //配置为忽略时，则忽略执行
                if (this.ignoreUpdateFields.Count > 0 && this.ignoreUpdateFields.Contains(col.PropertyName))
                {
                    continue;
                }
                //配置了包含时，则只操作包含的字段
                if (this.includeUpdateFields.Count > 0 && this.includeUpdateFields.Contains(col.PropertyName) == false)
                {
                    continue;
                }
                if (CheckEdition(builder.DBLive, col) == false)
                {
                    continue;
                }
                setUpdateFieldValue(builder, col, val, en);
            }
            //触发更新解析后钩子
            this.fireReadyUpdate(builder, entity, en.Type, en);
            if (gotWhere == false && builder.ConditionCount == 0)
            {
                throw new Exception("无法更新！未找到指定的实体属性或者where条件未定义！");
            }
            return builder.doUpdate();
        }

        /// <summary>
        /// 执行from部分的构建
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="en">实体元数据。</param>
        /// <param name="loadName">可选表名解析回调。</param>
        private void BuildFromInner(SQLBuilder kit, EntityInfo en, Func<string> loadName = null)
        {
            if (this._onBuildFromPart != null)
            {
                this._onBuildFromPart(kit, en, this);
                return;
            }
            if (this._onBuildFromTable != null)
            {
                this._onBuildFromTable(kit, en, this);
                //接着进行join构建
            }
            else if (string.IsNullOrWhiteSpace(en.Alias))
            {
                //直接使用表名，无别名
                kit.from(resolveTableName(en, loadName, null));
            }
            else
            {
                kit.from(string.Format("{0} as {1}", resolveTableName(en, loadName, null), en.Alias));
            }
            if (en.Joins != null) {
                //构建join
                var joins = en.Joins.toValueList();
                joins.Sort((a,b)=>a.Idx.CompareTo(b.Idx));
                foreach (var jo in joins)
                {
                    var joinStr = BuildJoinType(jo.Type);
                    var t = new StringBuilder();
                    t.Append(joinStr);
                    t.Append(" ");
                    t.Append(jo.To);
                    t.Append(" ");
                    if (!string.IsNullOrWhiteSpace(jo.As))
                    {
                        t.Append(" as ");
                        t.Append(jo.As);
                    }
                    if (!string.IsNullOrWhiteSpace(jo.OnA) && !string.IsNullOrWhiteSpace(jo.OnB))
                    {
                        t.Append(" on ");
                        t.Append(jo.OnA);
                        t.Append("=");
                        t.Append(jo.OnB);
                    }
                    else if (!string.IsNullOrWhiteSpace(jo.On))
                    {
                        t.Append(" on ");
                        t.Append(jo.On);
                    }
                    if (t.Length > 0)
                        kit.join(t.ToString());
                }            
            }

        }
        /// <summary>
        /// 创建实体的基础select和from部分
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="en"></param>
        /// <param name="loadName">可选：显式提供本次查询的物理表名，为 null 时走 <see cref="parseTableName(EntityInfo)"/> / 行无关解析。</param>
        /// <returns></returns>
        public SQLBuilder BuildSelectFrom(SQLBuilder kit, EntityInfo en, Func<string> loadName = null)
        {
            var exp = kit.Dialect.expression;
            if (en.DType == DBTableType.Table)
            {
                BuildFromInner(kit, en, loadName);
                return kit;
            }
            if (en.DType == DBTableType.Select)
            {
                //复合查询表，则需要获取所有的字段，并构建基础from 

                var nick = en.Alias;
                if (string.IsNullOrWhiteSpace(nick))
                {
                    nick = resolveTableName(en, loadName, null);
                }
                nick = exp.wrapTable(nick);

                foreach (var field in en.Columns)
                {
                    //
                    if (CheckEdition(kit.DBLive, field) == false)
                    {
                        continue;
                    }
                    var fAlias = field.Alias;
                    if (!string.IsNullOrWhiteSpace(fAlias)) { 
                        fAlias=exp.wrapField(fAlias);
                    }
                    if (field.Kind == model.FieldKind.Base)
                    {
                        var fie = string.Format("{0}.{1}", nick,exp.wrapField(field.DbColumnName));
                        if (!string.IsNullOrWhiteSpace(fAlias))
                        {
                            fie = string.Format("{0} as {1}", fie, fAlias);
                        }
                        kit.select(fie);
                    }
                    else if (field.Kind == model.FieldKind.Join)
                    {
                        
                        //如果字段为空，则忽略该字段
                        if (string.IsNullOrWhiteSpace(field.SrcField))
                        {
                            continue;
                        }
                        var fie = exp.wrapField(field.SrcField);
                        if (!string.IsNullOrWhiteSpace(field.SrcTable))
                        {
                            fie = string.Format("{0}.{1}", field.SrcTable, fie);
                        }

                        if (!string.IsNullOrWhiteSpace(fAlias))
                            fie = string.Format("{0} as {1}", fie, fAlias);
                        kit.select(fie);
                    }
                    else if (field.Kind == model.FieldKind.Free)
                    {
                        var fie = field.FreeSQL;
                        if (!string.IsNullOrWhiteSpace(fAlias))
                            fie = string.Format("{0} as {1}", fie, fAlias);
                        kit.select(fie);
                    }
                }

                //构建from
                BuildFromInner(kit, en, loadName);


                return kit;

            }

            if (en.DType == DBTableType.View)
            {
                kit.from(resolveTableName(en, loadName, null));
                return kit;

            }

            return kit;
        }
        /// <summary>
        /// 构建查询的from部分，主要用于复杂查询表，普通表和视图的from部分构建可以直接使用BuildSelectFrom方法。该方法主要用于在BuildSelectFrom方法构建基础查询后，对复杂查询表的from部分进行二次构建，以满足特殊需求。
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="en"></param>
        /// <param name="loadName">可选：显式提供本次查询的物理表名，为 null 时走 <see cref="parseTableName(EntityInfo)"/>。</param>
        /// <returns></returns>
        public SQLBuilder BuildFromPart(SQLBuilder kit, EntityInfo en, Func<string> loadName = null)
        {
            var exp = kit.Dialect.expression;
            if (en.DType == DBTableType.Table)
            {
                BuildFromInner(kit, en, loadName);
                return kit;
            }
            if (en.DType == DBTableType.Select)
            {
                //构建from
                BuildFromInner(kit, en, loadName);
                return kit;

            }

            if (en.DType == DBTableType.View)
            {
                kit.from(resolveTableName(en, loadName, null));
                return kit;

            }

            return kit;
        }

        private string BuildJoinType(model.JoinKind joinType)
        {
            switch (joinType)
            {
                case model.JoinKind.Right:
                    return "right join";
                case model.JoinKind.RightApply:
                    return "right apply";
                case model.JoinKind.Inner:
                    return "inner join";
                case model.JoinKind.Left:
                    return "left join";
                case model.JoinKind.Full:
                    return "full join";
                case model.JoinKind.FullApply:
                    return "full apply";
                case model.JoinKind.Cross:
                    return "cross join";
                case model.JoinKind.CrossApply:
                    return "cross apply";
                default:
                    return "join";
            }
        }
        /// <summary>
        /// 将参数中的聚合配置，转换为SQL语句片段，并返回。该方法仅转换聚合部分，不构建完整SQL语句。调用时需要将返回的字符串放入select部分，并配合BuildSelectFrom方法构建基础查询语句。
        /// </summary>
        /// <param name="para"></param>
        /// <param name="kit"></param>
        /// <param name="en">实体元数据。</param>
        /// <param name="loadName">可选表名解析回调。</param>
        /// <returns>聚合 SQL 片段。</returns>
        public string PatchSummarySQLByQueryPara(QueryPara para, SQLBuilder kit, EntityInfo en, Func<string> loadName = null) {
            if (para.sumFields != null)
            {

                //对参数进行排序
                para.sumFields = para.sumFields.OrderBy(x => x.idx).ToList();
                var innerModes= new List<string> { "count", "sum", "avg", "min", "max" };
                var res = new List<string>();
                foreach (var ob in para.sumFields)
                {
                    var field = this.MatchQueryField(en, ob.field, kit, loadName);
                    if (field == null)
                    {
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(ob.mode)) {
                        continue;
                    }
                    var mode= ob.mode.Trim().ToLower();
                    var asName = ob.asName;
                    if(string.IsNullOrWhiteSpace(asName)) { 
                        asName= field.Replace(".","_")+"_"+mode;
                    }
                    var func = string.Format("{0}({1}) as {2}", mode, field, asName);

                    res.Add(func);
                    continue;
                }

                return string.Join(",", res);
            }
            return string.Empty;
        }
        /// <summary>
        /// 根据查询参数，构建SQL语句
        /// </summary>
        /// <param name="para"></param>
        /// <param name="kit"></param>
        /// <param name="en">实体元数据。</param>
        /// <param name="loadName">可选表名解析回调。</param>
        public void PatchSQLByQueryPara(QueryPara para, SQLBuilder kit, EntityInfo en, Func<string> loadName = null)
        {
            BuildSelectFrom(kit, en, loadName);
            BeforeBuildWhere(kit, en, QueryAction.QueryList);

            para.fireBuildSQL(kit);

            if (para.pageSize != null && para.pageNum != null)
            {
                kit.setPage(para.pageSize.Value, para.pageNum.Value);
            }
            //放入条件部分
            this.BuildQueryCondition(en, kit, para, loadName);

            //处理排序部分
            var usedOrders = new List<string>();
            if (para.orderBy != null)
            {

                //对参数进行排序
                para.orderBy = para.orderBy.OrderBy(x => x.idx).ToList();

                foreach (var ob in para.orderBy)
                {
                    var field = this.MatchQueryField(en, ob.field, kit, loadName);
                    if (field == null)
                    {
                        continue;
                    }
                    usedOrders.Add(field);
                    if (string.IsNullOrWhiteSpace(ob.order))
                    {
                        //默认升序排序
                        kit.orderBy(field + " ASC ");
                        continue;
                    }
                    var des = ob.order.Trim().ToLower();
                    if (des == "desc")
                    {
                        kit.orderBy(field + " DESC ");
                        continue;
                    }
                    kit.orderBy(field + " ASC ");
                    continue;
                }


            }
            //除了参数排序外，还需对实体中定义的排序字段进行排序
            if (en.OrderBy != null)
            {
                foreach (var ob in en.OrderBy)
                {
                    var fie = ob.Field;
                    if (string.IsNullOrWhiteSpace(fie))
                    {
                        continue;
                    }
                    if (!string.IsNullOrWhiteSpace(ob.Nick))
                    {
                        fie = ob.Nick + "." + fie;
                    }
                    //如果已经使用了该字段，则不再重复使用
                    if (usedOrders.Contains(fie))
                    {
                        continue;
                    }
                    if (ob.OType == OrderType.None)
                    {
                        continue;
                    }
                    else if (ob.OType == OrderType.ASC)
                    {
                        kit.orderBy(fie + " ASC ");
                    }
                    else if (ob.OType == OrderType.DESC)
                    {
                        kit.orderBy(fie + " DESC ");
                    }
                }
            }
            //处理汇总  
            var sumSQL = PatchSummarySQLByQueryPara(para, kit, en, loadName);
            if (!string.IsNullOrWhiteSpace(sumSQL))
            {
                kit.selectSummary(sumSQL);
            }
        }

        /// <summary>
        /// 构建查询条件部分，支持简单条件和in条件。不支持复杂条件（如：a=b and c&gt;d）
        /// </summary>
        /// <param name="en"></param>
        /// <param name="kit"></param>
        /// <param name="para">查询参数。</param>
        /// <param name="loadName">可选表名解析回调。</param>
        public void BuildQueryCondition(EntityInfo en, SQLBuilder kit, QueryPara para, Func<string> loadName = null)
        {
            if (para.conditions == null)
            {
                return;
            }
            //放入条件部分

            var mtb = en.Alias;
            if (string.IsNullOrWhiteSpace(mtb))
            {
                mtb = resolveTableName(en, loadName, null);
            }

            if (para.suckWheres != null)
            {
                foreach (var wh in para.suckWheres)
                {
                    //此处由服务端定义，信赖其可靠性，不做强校验
                    if (wh.Sink != null)
                    {
                        this.PatchSink(wh.Sink.Value, kit);
                    }
                    //写入条件

                    this.PatchEnWhere(wh, en, kit);

                    //处理右开关符
                    if (wh.Rise == true)
                    {
                        kit.rise();
                    }
                }
            }

            if (para.conditions != null)
            {
                foreach (var cond in para.conditions)
                {
                    //处理左开关符
                    if (cond.sink != null && Enum.IsDefined(typeof(SinkType), cond.sink.Value))
                    {
                        var st = (SinkType)cond.sink;
                        PatchSink(st, kit);
                    }

                    //特殊处理，字段名必须在查询实体的字段中，否则忽略
                    this.PatchConditionWhere(cond, en, kit, loadName);

                    //处理右开关符
                    if (cond.rise == true)
                    {
                        kit.rise();
                    }
                }
            }


        }
        /// <summary>
        /// 处理实体条件
        /// </summary>
        /// <param name="wh"></param>
        /// <param name="en"></param>
        /// <param name="kit"></param>
        public void PatchEnWhere(EntityWhere wh, EntityInfo en, SQLBuilder kit)
        {
            //自由WHERE
            if (wh.IsFree == true && wh.OnBuildFree != null)
            {
                var sql = wh.OnBuildFree(kit);
                if (!string.IsNullOrWhiteSpace(sql))
                {
                    kit.where(sql);
                    return;
                }
            }
            //函数取值
            if (wh.IsFuncVal == true)
            {
                var val = wh.OnLoadValue();
                if (val != null)
                {
                    var op = wh.Op;
                    if (!string.IsNullOrWhiteSpace(op))
                    {
                        kit.where(wh.Field, val, op);
                        return;
                    }
                    kit.where(wh.Field, val);
                }
                return;
            }
            //普通取值 固定值
            //特殊处理，没有操作符时，如果字段内容不为空，则直接当作条件使用。否则，必须同时存在操作符、字段、值。
            if (string.IsNullOrWhiteSpace(wh.Op) && !string.IsNullOrWhiteSpace(wh.Field))
            {
                kit.where(wh.Field);
                return;
            }
            if (string.IsNullOrWhiteSpace(wh.Op) || string.IsNullOrWhiteSpace(wh.Field))
            {
                return;
            }
            var fie = wh.Field;
            if (!string.IsNullOrWhiteSpace(wh.Bind))
            {
                fie = wh.Bind + "." + wh.Field;
            }
            kit.where(fie, wh.Value, wh.Op);
        }
        /// <summary>
        /// 解析边界符
        /// </summary>
        /// <param name="st"></param>
        /// <param name="kit"></param>
        public void PatchSink(SinkType st, SQLBuilder kit)
        {
            switch (st)
            {
                case SinkType.And:
                    kit.sink(); break;
                case SinkType.Or:
                    kit.sinkOR(); break;
                case SinkType.AndNot:
                    kit.sink("AND NOT"); break;
                case SinkType.OrNot:
                    kit.sink("OR NOT"); break;
                case SinkType.NotAnd:
                    kit.sinkNot(); break;
                case SinkType.NotOr:
                    kit.sinkNotOR(); break;
            }
        }
        /// <summary>
        /// 解析操作符，写入where
        /// </summary>
        /// <param name="cond"></param>
        /// <param name="en"></param>
        /// <param name="kit">SQL 构建器。</param>
        /// <param name="loadName">可选表名解析回调。</param>
        /// <returns>写入的条件条数。</returns>
        public int PatchConditionWhere(QueryCondition cond, EntityInfo en, SQLBuilder kit, Func<string> loadName = null)
        {
            var cc = 0;
            var simpleOps = new List<string> {
                "=",
                "<>",
                ">",
                "<",
                ">=",
                "<="
            };
            if (this._BeforeBuildQueryCondition != null) { 
                this._BeforeBuildQueryCondition(cond, en, kit);
            }
            //特殊处理，字段名必须在查询实体的字段中，否则忽略
            if (string.IsNullOrWhiteSpace(cond.op) || cond.value == null || string.IsNullOrWhiteSpace(cond.field))
            {
                return cc;
            }
            var field = MatchQueryFieldTyped(en, cond.field, kit, loadName, out var dataFam);
            if (field == null) { return cc; }

            //解析子条件范围参数


            var op = cond.op.Trim().ToLower();

            if (simpleOps.Contains(cond.op))
            {
                kit.where(field, cond.value, cond.op, dataFam);
                cc++;
            }
            else
            {
                switch (op)
                {
                    case "in":
                    {
                        if (cond.value is string valstr)
                        {
                            kit.whereIn(field, Regex.Split(valstr, @"[,;|]"), dataFam);
                        }
                        else if (cond.value is IEnumerable<string> vals)
                        {
                            kit.whereIn(field, vals, dataFam);
                        }
                        else if (cond.value is IEnumerable vals2)
                        {
                            kit.whereIn(field, vals2, dataFam);
                        }
                        return cc;
                    }
                    case "notin":
                    {
                        if (cond.value is string valstr)
                        {
                            kit.whereNotIn(field, Regex.Split(valstr, @"[,;|]"), dataFam);
                        }
                        else if (cond.value is IEnumerable<string> vals)
                        {
                            kit.whereNotIn(field, vals, dataFam);
                        }
                        else if (cond.value is IEnumerable vals2)
                        {
                            kit.whereNotIn(field, vals2, dataFam);
                        }
                        return cc;
                    }
                    case "like":
                    {
                        //只支持字符型值参数
                        if (cond.value is string valstr)
                        {
                            kit.whereLike(field, valstr);
                        }
                        return cc;
                    }
                    //多元like的组合
                    case "likes":
                    {
                        if (cond.value is string valstr)
                        {
                            kit.whereLikes(field, Regex.Split(valstr, @"[,;|]"));
                        }
                        else if (cond.value is IEnumerable<string> vals)
                        {
                            kit.whereLikes(field, vals);
                        }
                        return cc;
                    }
                    case "notlike":
                    {
                        if (cond.value is string valstr)
                        {
                            kit.whereNotLike(field, valstr);
                        }
                        return cc;
                    }
                    case "likeleft":
                    {
                        //只支持字符型值参数
                        if (cond.value is string valstr)
                        {
                            kit.whereLikeLeft(field, valstr);
                        }
                        return cc;
                    }
                    case "likelefts":
                    {
                        if (cond.value is string valstr)
                        {
                            kit.whereLikeLefts(field, Regex.Split(valstr, @"[,;|]"));
                        }
                        else if (cond.value is IEnumerable<string> vals)
                        {
                            kit.whereLikeLefts(field, vals);
                        }
                        return cc;
                    }
                    case "isnull":
                    {
                        kit.whereIsNull(field);
                        return cc;
                    }
                    case "notnull":
                    {
                        kit.whereIsNotNull(field);
                        return cc;
                    }
                    case "between":
                    {
                        if (cond.value is string valstr)
                        {
                            var vals = Regex.Split(valstr, @"[,;|]");
                            if (vals.Length > 1) {
                                kit.whereBetween(field, vals[0], vals[1], dataFam);
                            }

                        }
                        else if (cond.value is IEnumerable<string> vals && vals.Count()>1)
                        {
                            var t = vals.ToList();
                            kit.whereBetween(field, t[0], t[1], dataFam);
                        }
                        return cc;
                    }
                }
            }
            return cc;
        }

        /// <summary>
        /// 匹配QueryField。
        /// </summary>
        public string MatchQueryField(EntityInfo en, string field,SQLBuilder kit, Func<string> loadName = null)
        {
            var mtb = en.Alias;
            if (string.IsNullOrWhiteSpace(mtb))
            {
                mtb = resolveTableName(en, loadName, null);
            }
            foreach (var x in en.Columns)
            {
                if (CheckEdition(kit.DBLive, x) == false)
                {
                    continue;
                }
                if (x.Kind == model.FieldKind.Base)
                {
                    // PropertyName：前端 PageQueryDto 惯例传属性名（如 Kind）；
                    // Cap 等前缀列 DbColumnName=Kcci_Kind，仅比列名/Alias 会导致条件静默失效。
                    if (x.DbColumnName == field || x.Alias == field || x.PropertyName == field)
                    {
                        return string.Format("{0}.{1}", mtb, x.DbColumnName);
                    }
                }
                else if (x.Kind == model.FieldKind.Join)
                {
                    if (x.Alias == field)
                    {
                        if (string.IsNullOrWhiteSpace(x.SrcTable))
                        {
                            return x.SrcField;
                        }
                        return string.Format("{0}.{1}", x.SrcTable, x.SrcField);
                    }
                }
                else if (x.Kind == model.FieldKind.Free && x.Alias == field)
                {
                    return x.FreeSQL;
                }

            }
            return null;
        }

        /// <summary>
        /// 匹配 QueryField，并输出列有效 <see cref="DataFam"/>（供 where 强类型绑参，尤其 PG）。
        /// </summary>
        public string MatchQueryFieldTyped(EntityInfo en, string field, SQLBuilder kit, Func<string> loadName, out DataFam dataFam)
        {
            dataFam = DataFam.Undefined;
            var mtb = en.Alias;
            if (string.IsNullOrWhiteSpace(mtb))
            {
                mtb = resolveTableName(en, loadName, null);
            }
            foreach (var x in en.Columns)
            {
                if (CheckEdition(kit.DBLive, x) == false)
                {
                    continue;
                }
                string sql = null;
                if (x.Kind == model.FieldKind.Base)
                {
                    // PropertyName：前端 PageQueryDto 惯例传属性名（如 Kind）；
                    // Cap 等前缀列 DbColumnName=Kcci_Kind，仅比列名/Alias 会导致条件静默失效。
                    if (x.DbColumnName == field || x.Alias == field || x.PropertyName == field)
                    {
                        sql = string.Format("{0}.{1}", mtb, x.DbColumnName);
                    }
                }
                else if (x.Kind == model.FieldKind.Join)
                {
                    if (x.Alias == field)
                    {
                        if (string.IsNullOrWhiteSpace(x.SrcTable))
                            sql = x.SrcField;
                        else
                            sql = string.Format("{0}.{1}", x.SrcTable, x.SrcField);
                    }
                }
                else if (x.Kind == model.FieldKind.Free && x.Alias == field)
                {
                    sql = x.FreeSQL;
                }

                if (sql == null)
                    continue;

                dataFam = ResolveQueryFieldDataFam(kit, x);
                return sql;
            }
            return null;
        }

        static DataFam ResolveQueryFieldDataFam(SQLBuilder kit, EntityColumn col)
        {
            var exp = kit?.Dialect?.expression;
            if (exp != null)
                return exp.GetEffectiveDataFam(col);
            if (col == null)
                return DataFam.Undefined;
            if (col.DataType != DataFam.Undefined)
                return col.DataType;
            var under = col.UnderType;
            if (under == typeof(Guid) || under == typeof(Guid?))
                return DataFam.Guid;
            return DataFam.Undefined;
        }
    }
}
