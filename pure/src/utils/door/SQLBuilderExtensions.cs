using mooSQL.data.clip;
using System.Collections;
using System.Diagnostics.CodeAnalysis;

using System.Linq.Expressions;

using System.Text;
using System.Xml.Linq;


namespace mooSQL.data
{
    /// <summary>
    /// 内建的SQLBuilder扩展
    /// </summary>
    public static class MooSQLBuilderExtensions
    {
        /// <summary>
        /// 直接运行SQL，SQL的格式为string.Format格式
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="SQL"></param>
        /// <param name="values"></param>
        /// <returns></returns>
        public static int exeNonQueryFmt(this SQLBuilder kit, string SQL, params object[] values)
        {
            var cmd = SQL.formatSQL(values);
            return kit.exeNonQuery(cmd);
        }

        /// <summary>
        /// 使用某个实体类
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <returns></returns>
        public static SQLBuilder<T> use<T>(this SQLBuilder builder) { 
            var tar= new SQLBuilder<T>(builder.DBLive);
            return tar;
        }
        /// <summary>
        /// 使用某个实体类的仓库类。注意！在启用事务时，将继承调用者的事务上下文。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <returns></returns>
        public static SooRepository<T> useRepo<
#if NET5_0_OR_GREATER
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
#endif
            T>(this SQLBuilder builder) where T : class, new()
        {
            var tar = builder.DBLive.useRepo<T>();
            if (builder.Executor != null) { 
                tar.useTransaction(builder.Executor);
            }
            return tar;
        }
        /// <summary>
        /// 获取或设置 useRepo<T, K>。
        /// </summary>
        public static SooRepository<T, K> useRepo<
#if NET5_0_OR_GREATER
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
#endif
            T, K>(this SQLBuilder kit) where T : class, new()
        {
            var repo = kit.DBLive.useRepo<T, K>();
            if (kit.Executor != null)
                repo.useTransaction(kit.Executor);
            return repo;
        }
        /// <summary>
        /// 创建一个批量SQL实例，并继承事务上下文（如果有的话）
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <returns></returns>
        public static BatchSQL useBatchSQL<T>(this SQLBuilder builder)
        {
            var tar = builder.DBLive.useBatchSQL();
            if (builder.Executor != null)
            {
                tar.useTrans(builder.Executor);
            }
            return tar;
        }

        /// <summary>
        /// 默认返回一个新的SQLClip，如果inherit为true则继承当前的上下文。注意！在启用事务时，将继承调用者的事务上下文。
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="inherit"></param>
        /// <returns></returns>
        public static SQLClip useClip(this SQLBuilder builder,bool inherit=false)
        {
            if (inherit)
            {
                return builder.Client.ClientFactory.useClip(builder.DBLive, builder);
            }
            else if(builder.Executor !=null){
                var kit = builder.DBLive.useSQL();
                kit.useTransaction(builder.Executor);
                return builder.Client.ClientFactory.useClip(builder.DBLive, kit);
            }
            var tar = builder.Client.ClientFactory.useClip(builder.DBLive, null);
            return tar;
        }
        /// <summary>
        /// 使用某个SQLClip，执行完毕后会自动释放。默认不会带入当前上下文。
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="clipAction"></param>
        /// <param name="inherit"></param>
        public static R useClip<R>(this SQLBuilder builder,Func<SQLClip,R> clipAction,bool inherit=false)
        {
            var clip = useClip(builder, inherit);
            return clipAction(clip);
        }
        /// <summary>
        /// 增加自定义缓存的
        /// </summary>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="cacheKey"></param>
        /// <param name="clipAction"></param>
        /// <param name="inherit"></param>
        /// <returns></returns>
        public static R useClip<R>(this SQLBuilder builder,string cacheKey, Func<SQLClip, R> clipAction, bool inherit = false)
        {
            if (builder.Client.Cache != null && builder.Client.Cache.ContainsKey(cacheKey)) { 
                return builder.Client.Cache.Get<R>(cacheKey);
            }
            var clip = useClip(builder, inherit);
            return clipAction(clip);
        }

        /// <summary>
        /// 使用某个SQLClip，执行完毕后会自动释放。默认不会带入当前上下文。
        /// </summary>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="clipAction"></param>
        /// <param name="val"></param>
        /// <param name="inherit"></param>
        /// <returns></returns>
        public static SQLBuilder useClip<R>(this SQLBuilder builder, out R val, Func<SQLClip, R> clipAction, bool inherit = false)
        {
            var clip = useClip(builder, inherit);
            val= clipAction(clip);
            return builder;
        }
        /// <summary>
        /// 获取数据库初始化工具
        /// </summary>
        /// <param name="builder"></param>
        /// <returns></returns>
        public static DBTableCreator useDBInit(this SQLBuilder builder)
        {
            var tar = new DBTableCreator()
            {
                DBLive = builder.DBLive
            };
            return tar;
        }

        /// <summary>
        /// 执行插入，返回-1时为发生异常。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int insert<T>(this SQLBuilder kit, T entity,string tbname=null) {
            var builder = kit.useSQL();
            var res= builder.Client.Translator.prepareInsert(builder, entity,typeof(T),null, tryTableNameLoader(tbname));
            if (res.Status) {
                return builder.doInsert();
            }
            builder.Client.Loggor.LogError(res.Message);
            return -1;
        }

        /// <summary>
        /// 实体插入并返回主键（回填实体属性）。
        /// Identity：库生成 Id 并回填；非自增（含 AutoKey / 已赋值应用键）：普通插入后读实体主键。
        /// </summary>
        public static object insertReturnId<T>(this SQLBuilder kit, T entity, string tbname = null)
        {
            var builder = AcquireBuilderForEntityWrite(kit);
            var en = builder.Client.EntityCash.getEntityInfo(typeof(T));
            var idCol = FindIdentityColumn(en);
            if (idCol == null)
                return InsertReturnApplicationKey(builder, en, entity, tbname);

            // SkipOnInsert=false 且已赋值：普通插入，返回实体已有 Id，不二次回填
            if (!idCol.IsOnlyIgnoreInsert && idCol.PropertyInfo != null)
            {
                var existing = idCol.GetEntityValue(entity, builder.Client);
                if (existing != null)
                {
                    var resAssigned = builder.Client.Translator.prepareInsert(
                        builder, entity, typeof(T), en, tryTableNameLoader(tbname));
                    if (!resAssigned.Status)
                    {
                        builder.Client.Loggor.LogError(resAssigned.Message);
                        throw new InvalidOperationException(resAssigned.Message ?? "prepareInsert failed.");
                    }
                    builder.doInsert();
                    return existing;
                }
            }

            var res = builder.Client.Translator.prepareInsert(builder, entity, typeof(T), en, tryTableNameLoader(tbname));
            if (!res.Status)
            {
                builder.Client.Loggor.LogError(res.Message);
                throw new InvalidOperationException(res.Message ?? "prepareInsert failed.");
            }

            var id = builder.doInsertReturnId(idCol.DbColumnName);
            if (idCol.PropertyInfo != null && id != null && !(id is DBNull))
            {
                var pt = idCol.PropertyInfo.PropertyType;
                var target = Nullable.GetUnderlyingType(pt) ?? pt;
                var converted = target.IsInstanceOfType(id) ? id : Convert.ChangeType(id, target);
                idCol.SetEntityValue(entity, converted, builder.Client);
            }
            return id;
        }

        /// <summary>强类型 <see cref="insertReturnId{T}"/>。</summary>
        public static TKey insertReturnId<T, TKey>(this SQLBuilder kit, T entity, string tbname = null)
        {
            var id = insertReturnId(kit, entity, tbname);
            if (id == null || id is DBNull)
                throw new InvalidOperationException("insertReturnId returned no primary key value.");
            if (id is TKey direct)
                return direct;
            return (TKey)Convert.ChangeType(id, typeof(TKey));
        }

        /// <summary>
        /// 批量实体插入取 Id。Identity 且方言支持时 Returning/OUTPUT 多行一次；否则逐行 <see cref="insertReturnId{T}"/>。
        /// </summary>
        public static List<object> insertReturnIds<T>(this SQLBuilder kit, IEnumerable<T> entities, string tbname = null)
        {
            var list = new List<object>();
            if (entities == null)
                return list;

            var arr = entities as IList<T> ?? entities.ToList();
            if (arr.Count == 0)
                return list;

            var en = kit.Client.EntityCash.getEntityInfo(typeof(T));
            var idCol = FindIdentityColumn(en);
            if (idCol == null)
            {
                foreach (var e in arr)
                    list.Add(insertReturnId(kit, e, tbname));
                return list;
            }

            var canBatch = arr.Count > 1
                && kit.Dialect.SupportsMultiRowInsertReturnId(idCol.DbColumnName);

            if (!canBatch)
            {
                foreach (var e in arr)
                    list.Add(insertReturnId(kit, e, tbname));
                return list;
            }

            var builder = AcquireBuilderForEntityWrite(kit);
            builder.clear();
            var first = true;
            foreach (var e in arr)
            {
                if (e == null)
                    throw new ArgumentNullException(nameof(entities));
                if (!first)
                    builder.newRow();
                first = false;
                var res = builder.Client.Translator.prepareInsert(
                    builder, e, typeof(T), en, tryTableNameLoader(tbname));
                if (!res.Status)
                {
                    builder.Client.Loggor.LogError(res.Message);
                    throw new InvalidOperationException(res.Message ?? "prepareInsert failed.");
                }
            }

            var ids = builder.doInsertReturnIds(idCol.DbColumnName);
            if (ids.Count != arr.Count)
                throw new InvalidOperationException(
                    "insertReturnIds: expected " + arr.Count + " ids, got " + ids.Count + ".");

            for (var i = 0; i < arr.Count; i++)
            {
                var id = ids[i];
                if (idCol.PropertyInfo != null && id != null && !(id is DBNull))
                {
                    var pt = idCol.PropertyInfo.PropertyType;
                    var target = Nullable.GetUnderlyingType(pt) ?? pt;
                    var converted = target.IsInstanceOfType(id) ? id : Convert.ChangeType(id, target);
                    idCol.SetEntityValue(arr[i], converted, builder.Client);
                }
                list.Add(id);
            }
            return list;
        }

        /// <summary>强类型 <see cref="insertReturnIds{T}"/>。</summary>
        public static List<TKey> insertReturnIds<T, TKey>(this SQLBuilder kit, IEnumerable<T> entities, string tbname = null)
        {
            var raw = insertReturnIds(kit, entities, tbname);
            var list = new List<TKey>(raw.Count);
            foreach (var id in raw)
            {
                if (id == null || id is DBNull)
                    throw new InvalidOperationException("insertReturnIds returned no primary key value.");
                if (id is TKey direct)
                    list.Add(direct);
                else
                    list.Add((TKey)Convert.ChangeType(id, typeof(TKey)));
            }
            return list;
        }

        static SQLBuilder AcquireBuilderForEntityWrite(SQLBuilder kit)
        {
            // 独立 Builder，但必须继承调用方事务，避免取 Id 跨连接
            var builder = kit.useSQL();
            if (kit.Executor != null)
                builder.useTransaction(kit.Executor);
            return builder;
        }

        /// <summary>非 Identity：prepareInsert（含 AutoKey 发号）+ doInsert，再读实体主键。</summary>
        static object InsertReturnApplicationKey(SQLBuilder builder, EntityInfo en, object entity, string tbname)
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));
            var pkCol = FindPrimaryKeyColumn(en);
            if (pkCol == null)
                throw new InvalidOperationException(
                    "insertReturnId requires a primary key column when the entity has no Identity.");

            var res = builder.Client.Translator.prepareInsert(
                builder, entity, entity.GetType(), en, tryTableNameLoader(tbname));
            if (!res.Status)
            {
                builder.Client.Loggor.LogError(res.Message);
                throw new InvalidOperationException(res.Message ?? "prepareInsert failed.");
            }

            var rows = builder.doInsert();
            if (rows <= 0)
                throw new InvalidOperationException("insertReturnId failed: insert affected 0 rows.");

            var id = pkCol.GetEntityValue(entity, builder.Client);
            if (id == null || id is DBNull)
                throw new InvalidOperationException(
                    "insertReturnId returned no primary key value after insert (assign Id or configure AutoKey).");
            return id;
        }

        static EntityColumn FindIdentityColumn(EntityInfo en)
        {
            if (en?.Columns == null)
                return null;
            EntityColumn fallback = null;
            foreach (var col in en.Columns)
            {
                if (!col.IsIdentity)
                    continue;
                if (col.IsPrimarykey)
                    return col;
                if (fallback == null)
                    fallback = col;
            }
            return fallback;
        }

        static EntityColumn FindPrimaryKeyColumn(EntityInfo en)
        {
            if (en == null)
                return null;
            var pks = en.GetPK();
            if (pks == null || pks.Count != 1)
                return null;
            return pks[0];
        }
        /// <summary>
        /// 执行批量插入，通过BulkBase实现。注意！在启用事务时，将继承调用者的事务上下文。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <returns></returns>
        public static int insertList<T>(this SQLBuilder builder,IEnumerable<T> entity)
        {
            var bk= builder.DBLive.useBulk();
            if (builder.Executor != null) { 
                bk.useTransaction(builder.Executor);
            }
            bk.addList(entity);
            return bk.doInsert();
        }
        /// <summary>
        /// 按指定物理表名执行批量插入，通过BulkBase实现。用于个性化分表等场景。注意！在启用事务时，将继承调用者的事务上下文。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int insertList<T>(this SQLBuilder builder, IEnumerable<T> entity, string tbname)
        {
            var bk = builder.DBLive.useBulk();
            if (builder.Executor != null)
            {
                bk.useTransaction(builder.Executor);
            }
            bk.setTable(tbname);
            bk.addList(entity);
            return bk.doInsert();
        }
        /// <summary>
        /// 按照指定的实体类型执行插入，返回-1时为发生异常。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="EntityType"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int insertByType(this SQLBuilder kit, object entity,Type EntityType, string tbname = null)
        {
            var builder = kit.useSQL();
            var res = builder.Client.Translator.prepareInsert(builder, entity, EntityType, null, tryTableNameLoader(tbname));
            if (res.Status)
            {
                return builder.doInsert();
            }
            builder.Client.Loggor.LogError(res.Message);
            return -1;
        }
        /// <summary>
        /// 创建插入命令,独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static SQLCmd toInsert<T>(this SQLBuilder kit, T entity, string tbname = null)
        {
            var builder = kit.useSQL();
            var res= builder.Client.Translator.prepareInsert(builder, entity,typeof(T), null, tryTableNameLoader(tbname));
            if (res.Status)
                return builder.toInsert();
            builder.Client.Loggor.LogError(res.Message);
            return null;
        }

        /// <summary>
        /// 自动使用主键作为update条件,返回-1时为发生异常。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int update<T>(this SQLBuilder kit, T entity, string tbname = null)
        {
            var builder = kit.useSQL();
            var res= builder.Client.Translator.prepareUpdate(builder, entity,typeof(T), null, tryTableNameLoader(tbname));
            if (res.Status) {
                return builder.doUpdate();
            }
            builder.Client.Loggor.LogError(res.Message);
            return -1;
        }
        /// <summary>
        /// 按照指定的实体类型执行更新，返回-1时为发生异常。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="EntityType"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int updateByType(this SQLBuilder kit, object entity,Type EntityType, string tbname = null)
        {
            var builder = kit.useSQL();
            var res = builder.Client.Translator.prepareUpdate(builder, entity,EntityType, null, tryTableNameLoader(tbname));
            if (res.Status)
            {
                return builder.doUpdate();
            }
            builder.Client.Loggor.LogError(res.Message);
            return -1;
        }
        /// <summary>
        /// 按照指定的实体属性更新，独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static SQLCmd toUpdate<T>(this SQLBuilder kit, T entity, string tbname = null)
        {
            var builder = kit.useSQL();
            var res= builder.Client.Translator. prepareUpdate(builder, entity,typeof(T), null, tryTableNameLoader(tbname));
            if (res.Status)
            {
                return builder.toUpdate();
            }
            builder.Client.Loggor.LogError(res.Message);
            return null;
        }

        /// <summary>
        /// 自动使用主键作为update条件，独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="Name">作为更新条件的字段名。</param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int updateBy<T>(this SQLBuilder kit, T entity,string Name, string tbname = null)
        {
            var builder = kit.useSQL();
            return builder.Client.Translator.updateByFieild(builder, entity, Name, tryTableNameLoader(tbname));
        }
        /// <summary>
        /// 按照指定的实体属性更新，独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="updateKey"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int updateBy<T,R>(this SQLBuilder kit, T entity, Expression<Func<T,R>> updateKey, string tbname = null)
        {
            var builder = kit.useSQL();
            var name = loadMemberName(updateKey.Body);

            return builder.Client.Translator.updateByFieild(builder, entity, name, tryTableNameLoader(tbname));
        }



        private static string loadMemberName(Expression expression) { 
            if(expression is MemberExpression member)
            {
                return member.Member.Name;
            }
            return null;
        }

        private static Func<string> tryTableNameLoader(string tbname)
        {
            if (!tbname.HasText())
                return null;
            return () => tbname;
        }
        /// <summary>
        /// 按照指定的属性名，执行保存。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="Name"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int saveBy<T>(this SQLBuilder kit, T entity, string Name, string tbname = null)
        {
            var builder = kit.useSQL();
            var cash = builder.DBLive.client.EntityCash;

            var field= cash.getField(typeof(T),Name);
            var val= builder.Dialect.expression.ConvertColumnValue(field, field.GetEntityValue(entity, builder.Client));
            if (val == null) { 
                throw new Exception("实体的属性对应数据库字段信息未找到！");
            }
            var existTable = tbname.HasText() ? tbname : field.DbTableName;
            var has= builder.checkExistKey(field.DbColumnName,val, existTable);
            if (has)
            {
                return builder.Client.Translator.updateByFieild(builder, entity, Name, tryTableNameLoader(tbname));
            }
            else {
                return insert(builder, entity, tbname);
            }

        }
        /// <summary>
        /// 按照指定的属性名，执行保存
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="updateKey"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int saveBy<T, R>(this SQLBuilder builder, T entity, Expression<Func<T, R>> updateKey, string tbname = null)
        {

            var name = loadMemberName(updateKey.Body);

            return saveBy(builder, entity, name, tbname);
        }

        /// <summary>
        /// 保存。当禁止更新，则直接插入。当禁止插入，则直接更新。禁止保存时，直接返回0。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int save<T>(this SQLBuilder builder, T entity, string tbname = null) {
            //增加兼容性判定，如果传入的是列表，则内部转为列表的调用
            //IEnumerable<T>

            var cmd = toSave(builder, entity, tbname);
            if (cmd != null) { 
                return builder.exeNonQuery(cmd);
            }
            return 0;
        }

        /// <summary>
        /// 保存语句生成，不执行。独立执行环境，不干扰调用者环境，空时返回null
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <returns></returns>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <exception cref="Exception"></exception>
        public static SQLCmd toSave<T>(this SQLBuilder builder, T entity, string tbname = null)
        {
            if (entity == null) {
                return null;
            }
            var en = builder.Client.EntityCash.getEntityInfo<T>();

            if (en.Insertable == false && en.Updatable == false)
            {
                return null;
            }
            //主键短路检测，未设置主键的，直接插入
            var pks = en.GetPK();
            if (pks.Count == 0)
            {
                throw new Exception("无主键定义时，无法自动保存！");
            }
            foreach (var pk in pks)
            {
                if (pk.IsEntityValueNull(entity, builder.Client))
                {
                    return toInsert(builder, entity, tbname);
                }
            }
            //检查是否存在
            var ck = builder.DBLive.useSQL();
            ck.from(tbname.HasText() ? tbname : en.DbTableName);
            builder.Client.Translator.setPKWhere(ck, entity, en);
            var cc = ck.count();
            if (cc > 0 && en.Updatable != false)
            {
                return toUpdate(builder, entity, tbname);
            }
            else if(en.Insertable !=false)
            {
                return toInsert(builder, entity, tbname);
            }
            return null;
        }
        /// <summary>
        /// 转为保存语句。返回值不为null，空时为空列表
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public static List<SQLCmd> toSaveList<T>(this SQLBuilder builder, IEnumerable<T> entity, string tbname = null)
        {
            var cmds = new List<SQLCmd>();
            if (entity == null)
                return cmds;

            var list = new List<T>();
            foreach (var row in entity)
            {
                if (row != null)
                    list.Add(row);
            }
            if (list.Count == 0)
                return cmds;

            var en = builder.Client.EntityCash.getEntityInfo<T>();
            if (en.Insertable == false && en.Updatable == false)
                return cmds;

            Func<string> tableLoader = null;
            if (tbname.HasText())
                tableLoader = () => tbname;

            var ck = builder.DBLive.useSQL();
            var split = EntityBatchWriter.SplitSaveByExistence(
                ck, builder.Client.Translator, en, list, tableLoader, 200);

            foreach (var row in split.ToInsert)
                cmds.Add(toInsert(builder, row, tbname));
            foreach (var row in split.ToUpdate)
                cmds.Add(toUpdate(builder, row, tbname));

            return cmds;
        }

        /// <summary>
        /// 批量保存
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int saveList<T>(this SQLBuilder builder, IEnumerable<T> entity, string tbname = null) {
            var cmds = toSaveList(builder, entity, tbname);
            if (cmds.Count > 0) {
                return builder.exeNonQuery(cmds);
            }
            return 0;
        }


        /// <summary>
        /// 按照主键执行删除,独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public static int delete<T>(this SQLBuilder kit, T entity, string tbname = null)
        {
            var builder = kit.useSQL();
            builder.Client.Translator.prepareDelete<T>(builder, entity, null, tryTableNameLoader(tbname));
            return builder.doDelete();
        }
        /// <summary>
        /// 表示 deleteById<T>。
        /// </summary>
        public static int deleteById<T>(this SQLBuilder builder, object PK, string tbname=null) where T : class
        {
            var kit = builder.useSQL();
            kit.Client.Translator.prepareDeleteByIdT<T>(kit, PK, tryTableNameLoader(tbname));
            return kit.doDelete();
        }
        /// <summary>
        /// 表示 deleteByIds<T>。
        /// </summary>
        public static int deleteByIds<T>(this SQLBuilder builder, object PK, string tbname = null) where T : class
        {
            var kit = builder.useSQL();
            kit.Client.Translator.prepareDeleteByIdT<T>(kit, PK, tryTableNameLoader(tbname));
            return kit.doDelete();
        }
        /// <summary>
        /// 返回删除命令，但不执行.独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static SQLCmd toDelete<T>(this SQLBuilder kit, T entity, string tbname = null)
        {
            var builder = kit.useSQL();
            builder.Client.Translator.prepareDelete<T>(builder, entity, null, tryTableNameLoader(tbname));
            return builder.toDelete();
        }
        /// <summary>
        /// 按照类型执行删除，但不执行。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="type"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static SQLCmd toDeleteByType(this SQLBuilder kit, object entity,Type type, string tbname = null)
        {
            var builder = kit.useSQL();
            builder.Client.Translator.prepareDelete(builder, entity,type, tryTableNameLoader(tbname));
            return builder.toDelete();
        }
        /// <summary>
        /// 按照类型执行删除。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <param name="kit"></param>
        /// <param name="entity"></param>
        /// <param name="type"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int deleteByType(this SQLBuilder kit, object entity, Type type, string tbname = null)
        {
            var builder = kit.useSQL();
            builder.Client.Translator.prepareDelete(builder, entity, type, tryTableNameLoader(tbname));
            return builder.doDelete();
        }
        /// <summary>
        /// 批量删除的命令，如果联合主键，返回多个SQL，否则返回一个SQL。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entitys"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public static List<SQLCmd> toDelete<T>(this SQLBuilder kit, IEnumerable<T> entitys, string tbname = null)
        {
            var builder = kit.useSQL();
            var res = new List<SQLCmd>();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            var pks = en.GetPK();
            if (pks.Count == 0)
            {
                throw new Exception("无法删除！未找到主键！");
            }
            if (pks.Count == 1)
            {
                var pk = pks[0];
                var ids = new List<object>();
                foreach (var row in entitys)
                {
                    var val = pk.GetEntityValue(row, builder.Client);
                    if (val != null)
                    {
                        ids.Add(val);
                    }
                }
                builder.Client.Translator.prepareDelete(builder, en, ids, tryTableNameLoader(tbname));
                res.Add(builder.toDelete());
                return res;
            }

            foreach (var row in entitys)
            {
                var complete = true;
                foreach (var k in pks)
                {
                    if (k.IsEntityValueNull(row, builder.Client))
                    {
                        complete = false;
                        break;
                    }
                }
                if (!complete)
                {
                    continue;
                }
                builder.clear();
                builder.Client.Translator.prepareDelete(builder, row, typeof(T), tryTableNameLoader(tbname));
                res.Add(builder.toDelete());
            }
            return res;
        }
        /// <summary>
        /// 批量删除。独立执行环境，不干扰调用者环境
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="entitys"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public static int delete<T>(this SQLBuilder kit, IEnumerable<T> entitys, string tbname = null)
        {
            var builder = kit.useSQL();
            //联合主键的情况
            var bsql = builder.Client.ClientFactory.useBatchSQL(builder.DBLive);
            var sql=toDelete(builder, entitys, tbname);
            bsql.addSQLs(sql);
            return bsql.exeNonQuery();

        }


        #region 快捷的查询方法扩展
        /// <summary>
        /// 快速查询某个对象，按主键查询，借用仓储实现
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="ids"></param>
        /// <returns></returns>
        public static List<T> findListByIds<T>(this SQLBuilder builder, IEnumerable ids) where T : class, new()
        {
            var tow= builder.DBLive.useRepo<T>().GetByIds(ids);
            return tow.ToList();
        }
        /// <summary>
        /// 快速查询某个对象，按主键查询
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="K"></typeparam>
        /// <param name="builder"></param>
        /// <param name="ids"></param>
        /// <returns></returns>
        public static List<T> findListByIds<T, K>(this SQLBuilder builder, params K[] ids) where T : class, new()
        { 
            return findListByIds<T>(builder, ids);
        }

        /// <summary>
        /// 查询全部数据
        /// </summary>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static List<T> findList<T>(this SQLBuilder builder, string tbname = null)
        {
            var kit = builder.useSQL();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            builder.Client.Translator.BuildSelectFrom(kit, en, tryTableNameLoader(tbname));
            builder.Client.Translator.BeforeBuildWhere(kit, en, QueryAction.QueryList);
            var tow = kit.query<T>();
            return tow.ToList();
        }
        /// <summary>
        /// 查询前N条数据
        /// </summary>
        /// <param name="builder">查询构造器。</param>
        /// <param name="top">最大行数。</param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static List<T> findList<T>(this SQLBuilder builder,int top, string tbname = null)
        {
            var kit = builder.useSQL();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            builder.Client.Translator.BuildSelectFrom(kit, en, tryTableNameLoader(tbname));
            builder.Client.Translator.BeforeBuildWhere(kit, en, QueryAction.QueryList);
            var tow = kit.top(top)
                .query<T>();
            return tow.ToList();
        }

        /// <summary>
        /// 快速查询单个对象
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static List<T> findList<T>(this SQLBuilder builder, Action<SQLClip,T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            doClipFilting(clip, t);
            return clip.select(t)
                .queryList()
                .ToList();
        }
        /// <summary>
        /// 以某个单个where条件查询一个列表，为findList的简化版
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="fieldSelector"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public static List<T> findListWhere<T>(this SQLBuilder builder, Expression<Func<T,object>> fieldSelector, object value) where T : class, new()
        {

            var feildName = builder.DBLive.FindFieldName(fieldSelector);
            var clip = builder.useSQL();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            var tbname = builder.DBLive.client.EntityCash.getTableName(typeof(T));
            clip.from(tbname);
            clip.where(feildName, value);
            return clip.query<T>().ToList();
        }
        /// <summary>
        /// 按单个条件查询出字段集合
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="fieldSelector"></param>
        /// <param name="value"></param>
        /// <param name="selectfieldSelector"></param>
        /// <returns></returns>
        public static List<R> findFieldsWhere<T,R>(this SQLBuilder builder, Expression<Func<T, object>> fieldSelector, object value, Expression<Func<T, R>> selectfieldSelector) where T : class, new()
        {

            var feildName = builder.DBLive.FindFieldName(fieldSelector);
            var clip = builder.useSQL();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            var tbname = builder.DBLive.client.EntityCash.getTableName(typeof(T));
            clip.from(tbname);
            clip.where(feildName, value);
            var sfeildName = builder.DBLive.FindFieldName(selectfieldSelector);
            clip.select(sfeildName);
            return clip.queryFirstField<R>().ToList();
        }
        /// <summary>
        /// 查询出单个值
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="fieldSelector"></param>
        /// <param name="value"></param>
        /// <param name="selectfieldSelector"></param>
        /// <returns></returns>
        public static R findFieldWhere<T, R>(this SQLBuilder builder, Expression<Func<T, object>> fieldSelector, object value, Expression<Func<T, R>> selectfieldSelector) where T : class, new()
        {

            var feildName = builder.DBLive.FindFieldName(fieldSelector);
            var clip = builder.useSQL();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            var tbname = builder.DBLive.client.EntityCash.getTableName(typeof(T));
            clip.from(tbname);
            clip.where(feildName, value);
            var sfeildName = builder.DBLive.FindFieldName(selectfieldSelector);
            clip.select(sfeildName);
            return clip.queryScalar<R>();
        }
        /// <summary>
        /// 查询唯一的一行
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="fieldSelector"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public static T findRowWhere<T>(this SQLBuilder builder, Expression<Func<T, object>> fieldSelector, object value) where T : class, new()
        {

            var feildName = builder.DBLive.FindFieldName(fieldSelector);
            var clip = builder.useSQL();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            var tbname = builder.DBLive.client.EntityCash.getTableName(typeof(T));
            clip.from(tbname);
            clip.where(feildName, value);
            return clip.queryRow<T>();
        }
        /// <summary>
        /// 设置2个条件
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="fieldSelector"></param>
        /// <param name="value"></param>
        /// <param name="fieldSelector2"></param>
        /// <param name="value2"></param>
        /// <returns></returns>
        public static T findRowWhere<T>(this SQLBuilder builder, Expression<Func<T, object>> fieldSelector, object value, Expression<Func<T, object>> fieldSelector2, object value2) where T : class, new()
        {

            var feildName = builder.DBLive.FindFieldName(fieldSelector);
            var clip = builder.useSQL();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            var tbname = builder.DBLive.client.EntityCash.getTableName(typeof(T));
            clip.from(tbname);
            clip.where(feildName, value);
            var feildName2 = builder.DBLive.FindFieldName(fieldSelector2);
            clip.where(feildName2, value2);
            return clip.queryRow<T>();
        }
        /// <summary>
        /// 快速查询使用，手动指定表名，用于动态分表时使用。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="tableName"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static List<T> findList<T>(this SQLBuilder builder,string tableName, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(tableName,out var t);
            doClipFilting(clip, t);
            return clip.select(t)
                .queryList()
                .ToList();
        }
        /// <summary>
        /// 快速查询某个对象
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static List<R> findList<T,R>(this SQLBuilder builder, Func<SQLClip, T, SQLClip<R>> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            var tar= doClipFilting(clip, t);
            return tar
                .queryList()
                .ToList();
        }

        /// <summary>
        /// 快速查询某个对象，分页查询。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="pageSize"></param>
        /// <param name="pageNum"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static PageOutput<T> findPageList<T>(this SQLBuilder builder,int pageSize,int pageNum, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            doClipFilting(clip, t);
            return clip.select(t)
                .setPage(pageSize, pageNum)
                .queryPage();
        }
        /// <summary>
        /// 快速查询某个对象，分页查询。手动指定表名，用于动态分表时使用。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="pageSize"></param>
        /// <param name="pageNum"></param>
        /// <param name="tableName"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static PageOutput<T> findPageList<T>(this SQLBuilder builder, int pageSize, int pageNum, string tableName, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(tableName, out var t);
            doClipFilting(clip, t);
            return clip.select(t)
                .setPage(pageSize, pageNum)
                .queryPage();
        }
        /// <summary>
        /// 快速查询某个对象，分页查询。手动指定表名，用于动态分表时使用。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="pageSize"></param>
        /// <param name="pageNum"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static PageOutput<R> findPageList<T, R>(this SQLBuilder builder, int pageSize, int pageNum, Func<SQLClip, T, SQLClip<R>> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            var tar = doClipFilting(clip, t);
            return tar
                .setPage(pageSize, pageNum)
                .queryPage();
        }
        /// <summary>
        /// 根据主键快速查询，借用仓储实现
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="PK"></param>
        /// <returns></returns>
        public static T findRowById<T>(this SQLBuilder builder, object PK) where T : class, new()
        {
            var kit = builder.useSQL();
            kit.Client.Translator.BuildPKFromWhere<T>(kit, PK);
            return kit.queryRow<T>();
        }
        /// <summary>
        /// 按主键查找，并支持定义表名
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="PK"></param>
        /// <param name="tbname"></param>
        /// <returns></returns>
        public static T findRowById<T>(this SQLBuilder builder, object PK,string tbname) where T : class
        {
            var kit = builder.useSQL();
            kit.Client.Translator.BuildPKFromWhere<T>(kit, PK, tryTableNameLoader(tbname));
            return kit.queryRow<T>();
        }
        /// <summary>
        /// 按主键检查是否存在记录。独立上下文
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="PK"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        /// <exception cref="NotSupportedException"></exception>
        public static bool findIsExist<T>(this SQLBuilder builder, object PK, string tbname = null) 
        {
            var kit = builder.useSQL();
            kit.Client.Translator.BuildPKFromWhere<T>(kit, PK, tryTableNameLoader(tbname));
            return kit.exist();
        }

        /// <summary>
        /// 按自定义条件检查是否存在记录。独立上下文，委托内写 where 等条件。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static bool findIsExist<T>(this SQLBuilder builder, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            doClipFilting(clip, t);
            return clip.exist();
        }

        /// <summary>
        /// 按自定义条件检查是否存在记录。手动指定表名，用于动态分表。独立上下文。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="tableName"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static bool findIsExist<T>(this SQLBuilder builder, string tableName, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(tableName, out var t);
            doClipFilting(clip, t);
            return clip.exist();
        }

        /// <summary>
        /// 快速查询某个实体，不唯一时返回null
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static T findRow<T>(this SQLBuilder builder, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            doClipFilting(clip, t);
            return clip.select(t)
                .queryUnique();
        }
        /// <summary>
        /// 快速查询某个实体，并获取自定义的结果，不唯一时返回null。注意：使用本方法时，Func请写全变量类型，则可以不用写泛型参数，如findField((SQLClip c, SysMapdata w) =&gt;c.where(() =&gt; w.No, No).select(() =&gt; w.VSTOExcelFile));
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static R findField<T,R>(this SQLBuilder builder, Func<SQLClip, T,SQLClip<R>> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            var tar= doClipFilting(clip, t);
            return tar.queryUnique();
        }

        /// <summary>
        /// 根据主键值，查找某个字段的值。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="PKValue"></param>
        /// <param name="doClipSelect"></param>
        /// <returns></returns>
        public static R findFieldValue<T, R>(this SQLBuilder builder,object PKValue, Func<SQLClip, T, SQLClip<R>> doClipSelect) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            clip.setFromAsName("t");
            clip.wherePKIs<T>(PKValue);
            var tar = doClipSelect(clip, t);
            return tar.queryUnique();
        }
        /// <summary>
        /// 自定义执行条件和字段选择，返回列表值
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static List<R> findFieldValues<T, R>(this SQLBuilder builder, Func<SQLClip, T, SQLClip<R>> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            var tar = doClipFilting(clip, t);
            return tar.queryList().ToList();
        }
        /// <summary>
        /// 快速查询某个实体的数量，自定义条件
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static int countBy<T>(this SQLBuilder builder, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            doClipFilting(clip, t);
            return clip.count();
        }

        /// <summary>
        /// 与 <c>countBy&lt;T&gt;</c> 相同，方法名强调通过 <see cref="SQLClip"/> 条件计数。
        /// </summary>
        public static int countByClip<T>(this SQLBuilder builder, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t);
            doClipFilting(clip, t);
            return clip.count();
        }
        /// <summary>
        /// 按照一个条件计数
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="fieldSelector"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public static int countByWhere<T>(this SQLBuilder builder, Expression<Func<T,object>> fieldSelector, object value) where T : class, new()
        {
            var feildName=builder.DBLive.FindFieldName(fieldSelector);
            var clip = builder.useSQL();
            var en = builder.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            var tbname = builder.DBLive.client.EntityCash.getTableName(typeof(T));
            clip.from(tbname);
            clip.where(feildName, value);
            return clip.count();
        }

        

        /// <summary>
        /// 计数、所有记录数量
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <returns></returns>
        public static int countBy<T>(this SQLBuilder builder) where T : class, new()
        {
            var clip = builder.useClip();
            clip.from<T>(out var t)
                .setFromAsName("t");
            return clip.count();
        }
        /// <summary>
        /// 快速修改实体，按照自定义条件，需要手写set、where部分。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static int modifyBy<T>(this SQLBuilder builder, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.setTable<T>(out var t);
            doClipFilting(clip, t);
            return clip.doUpdate();
        }
        /// <summary>
        /// 快速删除实体，按照自定义条件，需要手写where部分。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="doClipFilting"></param>
        /// <returns></returns>
        public static int removeBy<T>(this SQLBuilder builder, Action<SQLClip, T> doClipFilting) where T : class, new()
        {
            var clip = builder.useClip();
            clip.setTable<T>(out var t);
            doClipFilting(clip, t);
            return clip.doDelete();
        }
        /// <summary>
        /// 按主键删除
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <param name="ids"></param>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        /// <returns></returns>
        public static int removeByIds<T>(this SQLBuilder builder, IEnumerable ids, string tbname = null) where T : class, new()
        {
            var b = builder.useSQL();
            var en = builder.Client.EntityCash.getEntityInfo<T>();
            builder.Client.Translator.prepareDelete(b, en,ids, tryTableNameLoader(tbname));
            return b.doDelete();
        }
        /// <summary>
        /// 按主键单条删除。
        /// </summary>
        /// <param name="tbname">可选物理表名，用于动态分表等场景。</param>
        public static int removeById<T>(this SQLBuilder builder, object id, string tbname = null) where T : class, new()
        {
            var b = builder.useSQL();
            var en = builder.Client.EntityCash.getEntityInfo<T>();
            builder.Client.Translator.prepareDeleteById(b, en, id, tryTableNameLoader(tbname));
            return b.doDelete();
        }
        /// <summary>
        /// 批量实体更新，传递事务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        public static EnUpdatable<T> updatable<T>(this SQLBuilder kit, T row) {
            var tool = new EnUpdatable<T>(kit.DBLive);
            if (kit.Executor != null) {
                tool.useTransaction(kit.Executor);
            }
            tool.useEntity(row);
            return tool;
        }

        /// <summary>
        /// 批量实体更新，传递事务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        public static EnUpdatable<T> updatable<T>(this SQLBuilder kit,IEnumerable<T> row)
        {
            var tool = new EnUpdatable<T>(kit.DBLive);
            if (kit.Executor != null)
            {
                tool.useTransaction(kit.Executor);
            }
            tool.useEntitys(row);
            return tool;
        }

        /// <summary>
        /// 批量实体插入，传递事务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        public static EnInsertable<T> insertable<T>(this SQLBuilder kit, T row)
        {
            var tool = new EnInsertable<T>(kit.DBLive);
            if (kit.Executor != null)
            {
                tool.useTransaction(kit.Executor);
            }
            tool.useEntity(row);
            return tool;
        }

        /// <summary>
        /// 批量实体插入，传递事务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        public static EnInsertable<T> insertable<T>(this SQLBuilder kit, IEnumerable<T> row)
        {
            var tool = new EnInsertable<T>(kit.DBLive);
            if (kit.Executor != null)
            {
                tool.useTransaction(kit.Executor);
            }
            tool.useEntitys(row);
            return tool;
        }

        /// <summary>
        /// 批量实体删除，传递事务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        public static EnDeletable<T> deletable<T>(this SQLBuilder kit, T row)
        {
            var tool = new EnDeletable<T>(kit.DBLive);
            if (kit.Executor != null)
            {
                tool.useTransaction(kit.Executor);
            }
            tool.useEntity(row);
            return tool;
        }

        /// <summary>
        /// 批量实体删除，传递事务
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="kit"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        public static EnDeletable<T> deletable<T>(this SQLBuilder kit, IEnumerable<T> row)
        {
            var tool = new EnDeletable<T>(kit.DBLive);
            if (kit.Executor != null)
            {
                tool.useTransaction(kit.Executor);
            }
            tool.useEntitys(row);
            return tool;
        }
        /// <summary>
        /// 查找字段值，按主键查找 
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="R"></typeparam>
        /// <param name="srcKIt"></param>
        /// <param name="id"></param>
        /// <param name="fieldselector"></param>
        /// <returns></returns>
        /// <exception cref="NotSupportedException"></exception>
        public static R findFieldValue<T,R>(this SQLBuilder srcKIt, object id, Expression<Func<T, R>> fieldselector)
        {

            var kit = srcKIt.useSQL();
            var en = kit.DBLive.client.EntityCash.getEntityInfo(typeof(T));
            var tbname = kit.DBLive.client.EntityCash.getTableName(typeof(T));
            kit.from(tbname);
            var pks = en.GetPK();
            if (pks.Count != 1)
            {
                throw new NotSupportedException("当前实体的主键信息缺失或存在多个，只有唯一主键时可用本方法！");
            }
            var pk = pks[0];
            var pkname = pk.DbColumnName;
            kit.where(pkname, id);

            //var cont = new FastCompileContext();
            //cont.EntityType = typeof(T);
            //cont.initByBuilder(kit);
            //var fiedv = new FieldVisitor(cont, false);
            //var fid = fiedv.FindField(fieldselector);
            var fid = kit.DBLive.FindFieldName(fieldselector);
            if (string.IsNullOrWhiteSpace(fid))
            {
                throw new NotSupportedException("未找到属性对应的数据库字段！请检查实体和字段信息");
            }

            kit.select(fid);
            var res = kit.queryScalar<R>();
            return res;

        }

        #endregion

        #region 导航扩展
        /// <summary>
        /// 加载子表集合的原始方法，自定义主表主键获取，主表子表集合选择，子表外键选择，子表过滤条件
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="K"></typeparam>
        /// <typeparam name="Child"></typeparam>
        /// <param name="kit"></param>
        /// <param name="list"></param>
        /// <param name="findListPKValue"></param>
        /// <param name="childSelector"></param>
        /// <param name="childFKSelector"></param>
        /// <param name="childFilter"></param>
        /// <exception cref="Exception"></exception>
        public static NavQueryGuide<T, Child> includeHis<T, Child, K>(this SQLBuilder kit, IEnumerable<T> list, Func<T, ICollection<Child>> childSelector, Func<T, K> findListPKValue, Expression<Func<Child, K>> childFKSelector, Action<SQLBuilder> childFilter = null)
        {
            var fk = kit.DBLive.FindFieldName(childFKSelector);
            var childFunc = childFKSelector.Compile();
            return includeHis<T, Child, K>(kit, list, childSelector, findListPKValue, childFunc, fk, childFilter);
        }
        /// <summary>
        /// 核心的加载子表集合方法
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <typeparam name="Child"></typeparam>
        /// <typeparam name="K"></typeparam>
        /// <param name="kit"></param>
        /// <param name="list"></param>
        /// <param name="childSelector"></param>
        /// <param name="findListPKValue"></param>
        /// <param name="childFKSelector"></param>
        /// <param name="childFKName"></param>
        /// <param name="childFilter"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public static NavQueryGuide<T, Child> includeHis<T, Child, K>(this SQLBuilder kit, IEnumerable<T> list, Func<T, ICollection<Child>> childSelector, Func<T, K> findListPKValue, Func<Child, K> childFKSelector, string childFKName, Action<SQLBuilder> childFilter)
        {
            return includeHis(kit, list, childSelector, findListPKValue, childFKSelector, childFKName, childFilter, null);
        }

        /// <summary>核心加载子表集合（可传 <see cref="NavIncludeOptions"/>）。</summary>
        public static NavQueryGuide<T, Child> includeHis<T, Child, K>(
            this SQLBuilder kit,
            IEnumerable<T> list,
            Func<T, ICollection<Child>> childSelector,
            Func<T, K> findListPKValue,
            Func<Child, K> childFKSelector,
            string childFKName,
            Action<SQLBuilder> childFilter,
            NavIncludeOptions options)
        {
            var gide = new NavQueryGuide<T, Child>(kit, list)
            {
                Options = options,
                Depth = 1
            };
            return gide.include<K>(childSelector, findListPKValue, childFKSelector, childFKName, childFilter);
        }

        /// <summary>
        /// 按导航特性进行加载子集合
        /// </summary>
        public static NavQueryGuide<T, Child> includeNav<T, Child>(this SQLBuilder builder, IEnumerable<T> list, Expression<Func<T, ICollection<Child>>> childSelector, Action<SQLBuilder> childFilter = null)
        {
            return includeNav(builder, list, childSelector, childFilter, null);
        }

        /// <summary>按导航特性加载子集合（可传限流选项）。</summary>
        public static NavQueryGuide<T, Child> includeNav<T, Child>(
            this SQLBuilder builder,
            IEnumerable<T> list,
            Expression<Func<T, ICollection<Child>>> childSelector,
            Action<SQLBuilder> childFilter,
            NavIncludeOptions options)
        {
            var gide = new NavQueryGuide<T, Child>(builder, list)
            {
                Options = options,
                Depth = 1
            };
            return gide.includeNav(childSelector, childFilter);
        }
        /// <summary>
        /// 对单条实体启用导航保存（包装为单元素列表）。
        /// </summary>
        public static NavGuideSave<T> useNavSave<T>(this SQLBuilder builder, T row)
        {
            var list = new List<T>() { row };
            return new NavGuideSave<T>(builder, list);
        }

        /// <summary>
        /// 对实体列表启用导航保存（与 <see cref="useNavSave{T}(SQLBuilder, T)"/> 分名，避免 List/数组误匹配单实体重载）。
        /// </summary>
        public static NavGuideSave<T> useNavSaveRange<T>(this SQLBuilder builder, IEnumerable<T> list)
        {
            return new NavGuideSave<T>(builder, list);
        }
        #endregion


        #region 表创建

        #endregion
    }
}
