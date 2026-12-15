
using mooSQL.data.builder;
using mooSQL.data.model;
using mooSQL.utils;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;


namespace mooSQL.data
{
    /// <summary>
    /// SQL 语句的创建器。由于数据库方言的问题，需要注入 数据库方言的表达式类 
    /// </summary>
    public partial class StepBuilder : SQLBuilder
    {
        /// <inheritdoc />
        public override StepBuilder Inner => this;

/*****注入成员**/
        
       /// <summary>
       /// 释放资源，由于集成了事务功能，当使用事务时，需要释放资源。
       /// </summary>
        public override void Dispose()
        {
            try
            {
                linkTxn_OnDispose();
            }
            finally
            {
                if (this.Executor != null)
                {
                    this.Executor.Dispose();
                }
            }
        }
        // DBLive：架构成员在抽象 SQLBuilder 上
        /// <summary>
        /// 核心运行实例 MooClient
        /// </summary>
        public override MooClient MooClient
        {
            get {
                if (this.DBLive != null)
                {
                    return DBLive.client;
                }
                return null;
            }
        }
        /// <summary>
        /// 客户端核心实例
        /// </summary>
        public override MooClient Client
        {
            get
            {
                if (this.DBLive != null)
                {
                    return DBLive.client;
                }
                return null;
            }
        }
        /// <summary>
        /// 数据库方言处理类。
        /// </summary>
        public override Dialect Dialect
        {
            get {
                return DBLive.dialect;
            }
        }
        /// <summary>
        /// 数据库执行器,用于处理事务的逻辑
        /// </summary>
        public override DBExecutor Executor { get; protected set; }

        /// <summary>
        /// 数据库方言表达式 
        /// </summary>
        private SQLExpression _expression;
        /// <summary>
        /// 获取或设置 expression。
        /// </summary>
        public override SQLExpression expression { get { return _expression; } set { _expression = value; } }
        /// <summary>
        /// 默认 -1 此时为禁用状态。禁用状态下必须传入数据库实例 DbInstance
        /// </summary>
        private int _position= -1;
        /// <summary>
        /// 获取或设置 position。
        /// </summary>
        public override int position { get { return _position; } set { _position = value; } }

        internal ISooCache cache;

        internal int defaultCacheTimeout = 3000;


        private int _whereCount = 0;

        private SqlCTE CTECollection;
        /// <summary>
        /// 新令，在一个信令下创建的SQL，都将持有该信令
        /// </summary>
        public override string Signal { get; set; }

        /// <summary>
        /// 属性 _MakeUps（SQLMakeUps）。
        /// </summary>
        public override SQLMakeUps _MakeUps { get; set; }
        private CleanWay _AutoClearWay { get; set; }
        /// <summary>
        /// 配置自动清理方式，默认为每次执行修改或删除后清理
        /// </summary>
        /// <param name="way"></param>
        /// <returns></returns>
        public override SQLBuilder configClear(CleanWay way) { 
            this._AutoClearWay = way;
            return this;
        }
        /// <summary>
        /// 注册信令
        /// </summary>
        /// <param name="signalName"></param>
        /// <returns></returns>
        public override SQLBuilder useSignal(string signalName) {
            this.Signal = signalName;
            return this;
        }
        /// <summary>
        /// 置空信令
        /// </summary>
        /// <returns></returns>
        public override SQLBuilder resetSignal()
        {
            this.Signal = string.Empty;
            return this;
        }

        /// <summary>
        /// 设置数据库连接位
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        public override SQLBuilder setPosition(int position)
        {
            this.position = position;
            return this;
        }
        /// <summary>
        /// 当前的set配置下的字段数
        /// </summary>
        public override int ColumnCount
        {
            get { 
                return current.columns.Count;
            }
        }
        /// <summary>
        /// 检查是否已set了字段，通过字段名判断是否存在。
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        public override bool containSetColumn(string name)
        {
            return current.getFieldByKey(name)!=-1;
        }

        /// <summary>
        /// 当前的from计数
        /// </summary>
        public override int FromCount
        {
            get
            {
                return current.fromPart.Count;
            }
        }

        private bool _printSQL = false;
        private Action<string> onSQLPrint;
        /// <summary>
        /// 打印执行的SQL
        /// </summary>
        /// <param name="onPrint"></param>
        /// <returns></returns>
        public override SQLBuilder print(Action<string> onPrint)
        {
            this._printSQL = true;
            this.onSQLPrint = onPrint;
            return this;
        }
        /// <summary>
        /// 设置缓存实例
        /// </summary>
        /// <param name="cacher"></param>
        /// <returns></returns>
        public override SQLBuilder setCacheHolder(ISooCache cacher)
        {
            this.cache = cacher;
            return this;
        }

        /// <summary>
        /// 设置数据库实例，此时优先级高于position,将不会再通过position获取
        /// </summary>
        /// <param name="db"></param>
        /// <returns></returns>
        public override SQLBuilder setDBInstance(DBInstance db)
        {
            this.DBLive = db;
            this.expression = db.expression;
            return this;
        }

        /** 功能成员 **/



        internal Dictionary<String, SqlGoup> groups = new Dictionary<String, SqlGoup>();



        private SqlGoup _current;
        /// <summary>
        /// 获取或设置 current。
        /// </summary>
        public override SqlGoup current { get { return _current; } set { _current = value; } }


        internal string cacheKey = "";

        internal int cacheTimeout = 300;

        /// <summary>自动结果缓存键前缀（<see cref="useCachePrefix"/>）；显式 <see cref="setCache"/> 用户键不受影响。</summary>
        internal string cacheKeyPrefix = "";

        /**
         * 分组模式下的最终执行器。
         */
        private UnionCollection _unionHolder;
        internal override UnionCollection unionHolder { get { return _unionHolder; } set { _unionHolder = value; } }
        /**
         * 上一个信息组。
         */
        private SqlGoup _preSQL;
        /// <summary>
        /// 获取或设置 preSQL。
        /// </summary>
        public override SqlGoup preSQL { get { return _preSQL; } set { _preSQL = value; } }
        /// <summary>
        /// 参数化前缀种子，传入后将作为所有参数名的前缀。
        /// </summary>
        private string seed = string.Empty;
        /// <summary>
        /// 参数化前缀种子，传入后将作为所有参数名的前缀。
        /// </summary>
        public override string paraSeed
        {
            get
            {
                return seed;
            }
        }
        /// <summary>
        /// 层深，递归调用时增长
        /// </summary>
        private int _level= 0;
        /// <summary>
        /// 获取或设置 level。
        /// </summary>
        public override int level { get { return _level; } set { _level = value; } }
        /// <summary>
        /// 当前操作的名称，默认为空字符串。
        /// </summary>
        private string _name= "";
        /// <summary>
        /// 获取或设置 name。
        /// </summary>
        public override string name { get { return _name; } set { _name = value; } }
        /// <summary>
        /// 参数存储体
        /// </summary>
        private Paras _ps= new Paras();
        /// <summary>
        /// 获取或设置 ps。
        /// </summary>
        public override Paras ps { get { return _ps; } set { _ps = value; } }
        /// <summary>
        /// 当执行buildwhere后，缓存结果到这里，以便后续副作用使用。
        /// </summary>
        private string _preWhere= "";
        /// <summary>
        /// 获取或设置 preWhere。
        /// </summary>
        public override string preWhere { get { return _preWhere; } set { _preWhere = value; } }

        
        /// <summary>
        /// 可选 notEmpty all notNull 默认 notEmpty
        /// </summary>
         
        private string _paraRule = "notEmpty";
        /// <summary>
        /// 获取或设置 paraRule。
        /// </summary>
        public override string paraRule
        {
            get { return _paraRule; }
            set { _paraRule = string.IsNullOrEmpty(value) ? "notEmpty" : value; }
        }

        /// <summary>
        /// 多行 INSERT … VALUES 每片最大行数；与方言 <c>paramMaxSize</c> 共同约束切片。默认 200；≤0 时仅按参数上限切。
        /// </summary>
        public int InsertValuesBatchSize { get; set; } = 200;

        private bool opened = true;

        /// <summary>
        /// 命名的SQL构建器，便于调试和追踪。
        /// </summary>
        /// <param name="name"></param>
        public StepBuilder(string name) {
            this.name = name;
            init();
        }
        /// <summary>
        /// SQL构建器。
        /// </summary>
        public StepBuilder() {
            this.name = "";
            init();
        }
        /// <summary>
        /// SQL构建器，延迟初始化。
        /// </summary>
        /// <param name="lazyInit"></param>
        public StepBuilder(bool lazyInit) {
            this.name = "";
            if (!lazyInit) {
                init();
            }
            
        }
        /// <summary>
        /// SQL构建器，传入表达式实例。
        /// </summary>
        /// <param name="expression"></param>
        public StepBuilder(SQLExpression expression) {
            this.name = "";
            this.expression = expression;
            init();
        }

        private void init() {
            this.CTECollection = new SqlCTE();
            this.unionHolder = new UnionCollection();
            this._AutoClearWay = CleanWay.AfterModify;
            this._MakeUps = new SQLMakeUps();
            this.newGroup();
        }



        /// <summary>
        /// 开启事务，此后的所有的操作在commit前都会在一个事务中
        /// </summary>
        /// <returns></returns>
        public override SQLBuilder beginTransaction() {
            if (InTransaction)
                return this;
            try
            {
                SyncPendingRouteContext();
                var prevCtx = Executor?.RouteContext?.Clone() ?? _pendingRouteContext?.Clone();
                this.Executor = new DBExecutor(this.DBLive);
                Executor.RouteContext = prevCtx;
                _pendingRouteContext = null;
                AttachOrMergeHubOntoExecutor(Executor);
                Executor.beginTransaction();
                linkTxn_OnAfterMainBegin(null);
                return this;
            }
            catch
            {
                linkTxn_OnMainFailOrRollback();
                throw;
            }
        }
        /// <summary>
        /// 启动事务，同时指定隔离级别
        /// </summary>
        /// <param name="lv"></param>
        /// <returns></returns>
        public override SQLBuilder beginTransaction(IsolationLevel lv)
        {
            if (InTransaction)
                return this;
            try
            {
                SyncPendingRouteContext();
                var prevCtx = Executor?.RouteContext?.Clone() ?? _pendingRouteContext?.Clone();
                this.Executor = new DBExecutor(this.DBLive);
                Executor.RouteContext = prevCtx;
                _pendingRouteContext = null;
                Executor.useIsolationLevel(lv);
                AttachOrMergeHubOntoExecutor(Executor);
                Executor.beginTransaction();
                linkTxn_OnAfterMainBegin(lv);
                return this;
            }
            catch
            {
                linkTxn_OnMainFailOrRollback();
                throw;
            }
        }
        /// <summary>
        /// 使用一个已开启的事务执行器，此后的所有操作都在同一个事务中。
        /// 非 null：合并本 kit 关联配置到 Executor 并被动 begin。null：仅卸下本 kit 的 Executor 引用，关联从方无动作
        /// （视为继承方/外层事务已结束，勿对从方 rollback）。
        /// </summary>
        /// <param name="executor"></param>
        /// <returns></returns>
        public override SQLBuilder useTransaction(DBExecutor executor)
        {
            if (_pendingRouteContext != null && executor != null && executor.RouteContext == null)
                executor.RouteContext = _pendingRouteContext;
            _pendingRouteContext = null;
            this.Executor = executor;
            if (executor != null)
            {
                AttachOrMergeHubOntoExecutor(executor);
                linkTxn_OnAfterMainBegin(executor.IsolationLevel);
            }
            // else: 故意不调 linkTxn_* — 从方无动作；kit Hub 配置保留
            return this;
        }
        /// <summary>
        /// 提交事务，如果autoRollBack为true则在执行出错时自动回滚
        /// </summary>
        /// <param name="autoRollBack"></param>
        /// <exception cref="Exception"></exception>
        public override void commit(bool autoRollBack = true) {
            if (!InTransaction) { 
                throw new Exception("事务未开启");
            }
            try
            {
                Executor.commit(autoRollBack);
                this.Executor = null;
                linkTxn_OnAfterMainCommitSuccess(autoRollBack);
            }
            catch
            {
                this.Executor = null;
                linkTxn_OnMainFailOrRollback();
                throw;
            }
        }

        /// <inheritdoc />
        public override void rollback()
        {
            if (!InTransaction)
            {
                throw new Exception("事务未开启");
            }
            try
            {
                Executor.rollback();
                this.Executor = null;
            }
            finally
            {
                linkTxn_OnMainFailOrRollback();
            }
        }

        /// <summary>
        /// 清空所有配置信息到默认，相当于重新new StepBuilder
        /// </summary>
        /// <returns></returns>

        public override SQLBuilder reset()
        {
            this.groups.Clear();
            this.unionHolder.Clear();
            this.CTECollection.Clear();
            this.ps.Clear();
            this._MakeUps.clear();
            this.preWhere = "";
            this._AutoClearWay =  CleanWay.AfterModify;
            paraRule = "notEmpty";
            opened = true;
            this.name = "kitTb_0";
            this.newGroup();
            return this;
        }

        internal StepBuilder newGroup()
        {
            string tbname = this.name;
            var gpkey = string.Format("gp_{0}_{1}_{2}", seed, tbname, (groups.Count + 1));

            this.newGroup(gpkey, this.groups.Count + "");
            return this;
        }
        /// <summary>
        /// 创建一个SQL信息组，并置为当前组
        /// </summary>
        /// <param name="name"></param>
        /// <param name="key"></param>
        /// <returns></returns>
   
        private StepBuilder newGroup(string name, string key)
        {
            SqlGoup goup = new SqlGoup(name, key, this);
            goup.position = this.position;
            goup.ps = this.ps;
            
            groups.Add(name, goup);
            this.current = goup;
            return this;
        }

        /** 一些工具方法  **/


        private string replace(string src, string regx, string tar)
        {
            //src.replaceAll("(.*)google(.*)", "runoob" )
            //return Pattern.compile(regx, Pattern.CASE_INSENSITIVE).matcher(src).replaceAll(tar);
            return Regex.Replace(src, regx, tar);
        }
        /// <summary>
        /// SQL注入过滤，防止SQL注入攻击。
        /// </summary>
        /// <param name="source"></param>
        /// <param name="onlyWrite"></param>
        /// <returns></returns>
        public override string SqlFilter(string source, bool onlyWrite)
        {
            //sql注入过滤
            if (!onlyWrite)
            {
                //半角括号替换为全角括号
                source = replace(source, "[']", "'''");
                source = replace(source, "(select|from)", "");
            }

            //去除执行SQL语句的命令关键字
            source = replace(source, "(insert|update|delete|drop|truncate|declare|xp_cmdshell|exec|execute)", "");
            source = replace(source, "/add", "");
            source = replace(source, "net user", "");
            //去除系统存储过程或扩展存储过程关键字
            source = replace(source, "xp_", "x p_");
            source = replace(source, "sp_", "s p_");
            //防止16进制注入
            source = replace(source, "0x", "0 x");
            return source;
        }
        /// <summary>
        /// 返回已经包装的命名参数名，可以直接拼接再SQL中
        /// </summary>
        /// <param name="key"></param>
        /// <param name="val"></param>
        /// <returns></returns>

        public override string addPara(string key, Object val)
        {
            return this.current.addPara(key, val);
        }
        /// <summary>
        /// 添加列表参数，返回一个命名参数列表。可以直接拼接再SQL中
        /// </summary>
        /// <param name="list"></param>
        /// <param name="prefix"></param>
        /// <returns></returns>
        public override List<string> addListPara(IEnumerable<object> list, string prefix)
        {
            return this.current.addListPara(list, prefix);
        }
        /// <summary>
        /// 设置缓存键值，用于缓存查询结果。
        /// </summary>
        /// <param name="key"></param>
        /// <param name="timeout"></param>
        /// <returns></returns>
        public override SQLBuilder setCache(string key,int timeout)
        {
            this.cacheKey = key;
            this.cacheTimeout=timeout;
            this.resultCacheEnabled = true;
            return this;
        }

        /// <summary>
        /// 设置自动结果缓存键前缀，降低跨业务/跨模块指纹碰撞概率。
        /// 与 <see cref="SQLCmd.GetCacheKey"/> 组合为：<c>RC:{prefix}:{hashX8}</c>（prefix 已含 <c>RC:</c> 则不重复）。
        /// 不影响显式 <see cref="setCache(string, int)"/> 的用户键；用户 <see cref="clear"/> 会一并清除本前缀。
        /// </summary>
        /// <param name="prefix">如 <c>Shop</c>、<c>report:daily</c>；空或 null 表示仅用默认 <c>RC:</c>。</param>
        public override SQLBuilder useCachePrefix(string prefix)
        {
            this.cacheKeyPrefix = prefix ?? "";
            return this;
        }

        /// <summary>
        /// 由当前前缀 + <see cref="SQLCmd.GetCacheKey"/> 生成自动结果缓存键（供查询钩子使用）。
        /// </summary>
        internal string BuildAutoResultCacheKey(SQLCmd cmd)
        {
            if (cmd == null) return null;
            return cmd.GetCacheKey(ComposeAutoCacheKeyPrefix(cacheKeyPrefix));
        }

        /// <summary>规范化自动键前缀：保证以 <c>RC:</c> 开头、以 <c>:</c> 结尾（便于拼接 X8）。</summary>
        public static string ComposeAutoCacheKeyPrefix(string userPrefix)
        {
            if (string.IsNullOrWhiteSpace(userPrefix))
                return SQLCmd.ResultCacheKeyPrefix;

            var p = userPrefix.Trim();
            if (p.StartsWith(SQLCmd.ResultCacheKeyPrefix, StringComparison.Ordinal))
            {
                // already RC:...
            }
            else
            {
                p = SQLCmd.ResultCacheKeyPrefix + p;
            }
            if (!p.EndsWith(":", StringComparison.Ordinal))
                p = p + ":";
            return p;
        }

        /// <summary>
        /// 设置一个SQL参数前缀。
        /// </summary>
        /// <param name="seed"></param>
        /// <returns></returns>
        public override SQLBuilder setSeed(string seed) { 
            this.seed=seed;
            return this;
        }
        /// <summary>
        /// 检查一次条件，使得后续的一次 set/where/whereLike/whereFormat方法得以执行
        /// </summary>
        /// <param name="isPass"></param>
        /// <returns></returns>

        public override SQLBuilder ifs(bool isPass)
        {
            this.opened = isPass;
            return this;
        }
        /// <summary>
        /// 清空当前SQL构造器 参数体、添加列集合、选择列、from部分、翻页设置、where条件等所有信息，相当于重新获取一个SQL分组实例。
        /// 未清空的：seed,level。
        /// 同时清除结果缓存配置（setCache / useCachePrefix）。
        /// </summary>
        /// <returns></returns>

        public override SQLBuilder clear()
        {
            this.unionHolder.Clear();
            this.CTECollection.Clear();
            this.cacheKey = string.Empty;
            this.cacheTimeout = this.defaultCacheTimeout;
            this.resultCacheEnabled = false;
            this.cacheKeyPrefix = "";
            this.Signal = string.Empty;
            current.clear();
            if (this.groups.Count > 1) {
                this.groups.Clear();
                this.groups.Add(current.key,current);
            }
            return this;
        }

        /// <summary>
        /// 仅重置 SQL 构造现场（供门面 <c>runBuild</c> 回放步骤前使用）。
        /// 不得调用 <see cref="clear"/>，否则会清掉业务已设置的 setCache。
        /// </summary>
        internal void resetForOrchestrationReplay()
        {
            this.unionHolder.Clear();
            this.CTECollection.Clear();
            this.Signal = string.Empty;
            current.clear();
            if (this.groups.Count > 1)
            {
                this.groups.Clear();
                this.groups.Add(current.key, current);
            }
        }
        /// <summary>
        /// 清空列选择部分，保留其他信息。
        /// </summary>
        /// <returns></returns>
        public override SQLBuilder clearSelect()
        {
            this.current.selectPart.Clear();
            return this;
        }


        /// <summary>
        /// 清空 where条件构造器的所有成果。
        /// </summary>
        /// <returns></returns>

        public override SQLBuilder clearWhere()
        {
            this.current.clearWhere();
            return this;
        }

        /// <summary>
        /// 重置翻页信息为默认的不翻页。
        /// </summary>
        /// <returns></returns>
  
        public override SQLBuilder clearPage()
        {
            this.current.clearPage();
            return this;
        }


        /// <summary>
        /// 构建where条件部分，并放入到 preWhere中，然后返回条件信息。
        /// </summary>
        /// <returns></returns>

        public override string buildWhere()
        {
            string conditon = current.buildWhere();
            this.preWhere = conditon;
            return conditon;
        }
        /// <summary>
        /// 获取当前的构造器的where条件。
        /// </summary>
        /// <returns></returns>
        public override string buildWhereContent()
        {
            string conditon = current.buildWhereContent();
            return conditon;
        }

        /***一组查询功能套件***/






        /// <summary>
        /// 自定义SQL的前置SQL
        /// </summary>
        /// <param name="SQLString"></param>
        /// <returns></returns>
        public override SQLBuilder prefix(string SQLString)
        {
            current.prefix(SQLString);
            return this;
        }
        /// <summary>
        /// 配置SQL的自定义尾随部分
        /// </summary>
        /// <param name="SQLString"></param>
        /// <returns></returns>
        public override SQLBuilder subfix(string SQLString)
        {
            current.subfix(SQLString);
            return this;
        }






        /// <summary>
        /// 复制上一组SQL配置的 select 部分
        /// </summary>
        /// <returns></returns>

        public override SQLBuilder copyPreSelect()
        {
            current.copySelect(preSQL);
            return this;
        }
        /// <summary>
        /// 复制上一组SQL配置的from
        /// </summary>
        /// <returns></returns>
        public override SQLBuilder copyPreFrom()
        {
            current.copyFrom(preSQL);
            return this;
        }
        /// <summary>
        /// 复制上一组SQL配置的where
        /// </summary>
        /// <returns></returns>
        public override SQLBuilder copyPreWere()
        {
            current.copyWhere(preSQL);
            return this;
        }



        private string buildCountSQL()
        {
            string res = current.buildCountSQL();
            return res;
        }

        private string buildExistSQL()
        {
            return current.buildExistSQL();
        }
        /// <summary>
        /// 多行插入时的行索引
        /// </summary>
        public override int InsertRowIndex
        {
            get {
                return current.RowIndex;
            }
        }

        /// <summary>
        /// 当未配置时，直接返回空字符串
        /// </summary>
        /// <returns></returns>
    
        private string buildOrderBy()
        {
            return current.buildOrderBy();
        }

        #region 秋天的收获 ---SQL的最终生成，以 to开头的一组方法
        private SQLCmd geneCmd(string sql, Paras ps) {
            return geneCmd(sql, ps, QueryType.Unknown);
        }

        private SQLCmd geneCmd(string sql, Paras ps, QueryType statementType) {
            var cmd = new SQLCmd(sql, ps);
            cmd.type = statementType;
            cmd.TargetTable = current != null ? (current.tableName ?? "") : "";
            cmd.signal = this.Signal;
            return cmd;
        }
        /// <summary>
        /// 创建 select 语句
        /// </summary>
        /// <returns></returns>
        public override SQLCmd toSelect()
        {
            string sql = "";
            if (this.unionHolder.Count == 0)
            {
                sql = current.buildSelect();
            }
            else
            {
                sql = unionHolder.build();
            }

            if (!CTECollection.Empty) {
                //创建CTE表达式
                var cte = Dialect.expression.buildCET(CTECollection);
                if (!string.IsNullOrWhiteSpace(cte)) { 
                    sql = cte+" "+sql;
                }
            }

            return geneCmd(sql, ps, QueryType.Select);
        }



        /// <summary>
        ///  创建 select count(*) from ... 语句
        /// </summary>
        /// <returns></returns>
        public override SQLCmd toSelectCount()
        {
            if (this.unionHolder.Count == 0)
            {
                string cksql = this.buildCountSQL();
                return geneCmd(cksql, ps, QueryType.Select);
            }
            else
            {
                string sql = unionHolder.buildCount();
                return geneCmd(sql, ps, QueryType.Select);
            }
        }

        /// <summary>
        /// 创建存在性检查 select exists(...) / case when exists(...) 语句
        /// </summary>
        /// <returns></returns>
        public override SQLCmd toSelectExist()
        {
            string sql;
            if (this.unionHolder.Count == 0)
            {
                sql = this.buildExistSQL();
            }
            else
            {
                sql = unionHolder.buildExist();
            }

            if (!CTECollection.Empty)
            {
                var cte = Dialect.expression.buildCET(CTECollection);
                if (!string.IsNullOrWhiteSpace(cte))
                {
                    sql = cte + " " + sql;
                }
            }

            return geneCmd(sql, ps, QueryType.Select);
        }

        /// <summary>
        /// 构建 insert/update 前检查是否已 setTable。
        /// 未设置时写 Client.Loggor 错误日志并返回 false，调用方应跳过后续 SQL 构建。
        /// </summary>
        private bool EnsureWriteTableName(string buildKind)
        {
            if (current != null && !string.IsNullOrWhiteSpace(current.tableName))
                return true;
            var log = Client?.Loggor;
            if (log != null && log.IsEnabled(LogLv.Error))
            {
                log.LogError(
                    $"StepBuilder.{buildKind}: 未设置表名，请先调用 setTable(...)。已跳过 SQL 构建。");
            }
            return false;
        }

        private SQLCmd EmptyWriteCmd(QueryType statementType)
        {
            var empty = new SQLCmd();
            empty.type = statementType;
            empty.TargetTable = current != null ? (current.tableName ?? "") : "";
            empty.signal = this.Signal;
            return empty;
        }

        /// <summary>
        /// 创建包含参数信息的 插入语句。
        /// 多行 VALUES 时由方言直接扫当前分组 set 状态，按 <see cref="InsertValuesBatchSize"/> 与 paramMaxSize 切片为多个 <see cref="SQLSeg"/>，仍返回一个 <see cref="SQLCmd"/>。
        /// </summary>
        /// <returns></returns>
        public override SQLCmd toInsert() {
            if (!EnsureWriteTableName(nameof(toInsert)))
                return EmptyWriteCmd(QueryType.Insert);

            var cmd = Dialect.BuildInsertCmd(current, ps, InsertValuesBatchSize);
            if (cmd == null || cmd.Empty)
                return EmptyWriteCmd(QueryType.Insert);

            cmd.type = QueryType.Insert;
            if (string.IsNullOrEmpty(cmd.TargetTable))
                cmd.TargetTable = current.tableName ?? "";
            if (string.IsNullOrEmpty(cmd.signal))
                cmd.signal = this.Signal;
            return cmd;
        }

        /// <inheritdoc />
        public override SQLCmd toInsertReturnId(string identityColumn = null)
        {
            if (!EnsureWriteTableName(nameof(toInsertReturnId)))
                return EmptyWriteCmd(QueryType.InsertReturnId);
            var insert = toInsert();
            if (insert == null || insert.Empty)
                return EmptyWriteCmd(QueryType.InsertReturnId);
            return Dialect.BuildInsertReturnIdCmd(insert, identityColumn);
        }

        /// <inheritdoc />
        public override SQLCmd toInsertReturnIds(string identityColumn = null)
            => toInsertReturnId(identityColumn);

        /// <summary>
        /// INSERT … ON DUPLICATE KEY UPDATE / UPSERT 等方言 upsert 语句。
        /// </summary>
        public override SQLCmd toInsertWithDuplicateUpdate(string duplicateUpdateKeyword)
        {
            if (!EnsureWriteTableName(nameof(toInsertWithDuplicateUpdate)))
                return EmptyWriteCmd(QueryType.InsertOrUpdate);
            var sql = current.buildInsert();
            var setPart = current.buildSetPart();
            if (!string.IsNullOrWhiteSpace(setPart))
                sql += " " + duplicateUpdateKeyword + " " + setPart;
            return geneCmd(sql, ps, QueryType.InsertOrUpdate);
        }
        /// <summary>
        /// 创建 insert from语句
        /// </summary>
        /// <returns></returns>
        public override SQLCmd toInsertFrom()
        {
            if (!EnsureWriteTableName(nameof(toInsertFrom)))
                return EmptyWriteCmd(QueryType.Insert);
            var sql =  current.buildInsertFrom();
            return geneCmd(sql, ps, QueryType.Insert); 
        }
        /// <summary>
        /// 创建update 语句
        /// </summary>
        /// <returns></returns>
        public override SQLCmd toUpdate()
        {
            if (!EnsureWriteTableName(nameof(toUpdate)))
                return EmptyWriteCmd(QueryType.Update);
            var sql=string.Empty;

            sql = current.buildUpdate();
                
            
            return geneCmd(sql, ps, QueryType.Update);

        }
        /// <summary>
        /// 创建update from 语句
        /// </summary>
        /// <returns></returns>
        public override SQLCmd toUpdateFrom()
        {
            if (!EnsureWriteTableName(nameof(toUpdateFrom)))
                return EmptyWriteCmd(QueryType.Update);
            if (current.wherePart.Count == 0)
            {
                return EmptyWriteCmd(QueryType.Update);
            }

            string sql = current.buildUpdateFrom();
            return geneCmd(sql, ps, QueryType.Update);
        }
        /// <summary>
        /// 创建 delete from 语句
        /// </summary>
        /// <returns></returns>

        public override SQLCmd toDelete()
        {
            string sql = current.buildDelete();
            return geneCmd(sql, ps, QueryType.Delete);
        }
        /// <summary>
        /// 创建 merge into语句
        /// </summary>
        /// <returns></returns>
        public override SQLCmd toMergeInto()
        {
            string sql = current.buildMerge();
            return geneCmd(sql, ps, QueryType.Merge);
        }

        #endregion


 

        #region 独立SQL生成方法，与上下文无关的
        /// <summary>
        /// 获取 select * from table where 1=2 
        /// </summary>
        /// <param name="tableName"></param>
        /// <returns></returns>
        public override string getEmptySelect(string tableName) {
            return string.Format("select * from {0} where 1=2 ", tableName);
        }


        #endregion
    }
}