


using mooSQL.data.call;
using mooSQL.data.cluster;
using mooSQL.data.context;
using mooSQL.utils;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;



namespace mooSQL.data
{
    /// <summary>
    /// SQL创建工具类，子类必须重载根据连接位获取数据库的方法
    /// </summary>
    public partial class StepBuilder
    {

        /// <summary>
        /// 获取数据库实例的委托
        /// </summary>
        private Func<int, DBInstance> _loadDBInstance;
        /// <summary>
        /// 获取或设置 loadDBInstance。
        /// </summary>
        public override Func<int, DBInstance> loadDBInstance
        {
            get { return _loadDBInstance; }
            set { _loadDBInstance = value; }
        }
        /// <summary>
        /// 获取数据库实例，由初始化工厂执行调用，本身并不使用。
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public override DBInstance getDB(int position)
        {
            if (this.loadDBInstance == null)
            {
                throw new Exception("未定义数据获取方式");
            }
            return this.loadDBInstance(position);
        }

        /// <summary>
        /// 执行一次修改的SQL语句
        /// </summary>
        /// <param name="SQL"></param>
        /// <param name="para"></param>
        /// <returns></returns>
        public override int exeNonQuery(string SQL, Paras para= null)
        {
            if(para==null) para= new Paras();
            CheckDBForWrite();
            var cmd = geneCmd(SQL, para);
            return exeNonQuery(cmd);
        }

        private void CheckDB()
        {
            if (this.DBLive == null && position > -1)
            {
                this.DBLive = this.getDB(position);
            }
            if (this.DBLive == null)
            {
                throw new Exception("数据库实例未找到！");
            }
        }

        private void CheckDBForRead()
        {
            CheckDB();
            EnsureExecutionExecutor();
        }

        private void CheckDBForWrite()
        {
            CheckDB();
            var exe = EnsureExecutionExecutor();
            if (ShouldApplyDualWrite())
                exe.SkipAsyncReplication = true;
        }

        private int ResolveDualWritePosition()
        {
            if (position > -1) return position;
            if (DBLive?.config?.index != null) return DBLive.config.index.Value;
            return -1;
        }

        /// <summary>
        /// 显式 EnableDualWrite，或主从组内存在 CanDualWrite 从库时启用同步双写。
        /// 连接位未知时不双写，避免落到 0 号组。
        /// </summary>
        private bool ShouldApplyDualWrite()
        {
            if (MooClient == null) return false;
            var pos = ResolveDualWritePosition();
            if (pos < 0) return false;
            if (Executor?.RouteContext?.EnableDualWrite == true) return true;
            var group = MooClient.getGroup(pos);
            return group?.Slaves != null && group.Slaves.Any(s => s.CanDualWrite);
        }

        private int ExecuteDualWriteNonQuery(SQLCmd sql)
        {
            var pos = ResolveDualWritePosition();
            var master = DBLive ?? (pos >= 0 ? MooClient?.CashHolder?.getInstance(pos) : null);
            var slaves = pos >= 0
                ? MooClient.resolveDualWriteTargets(pos, Executor?.RouteContext)
                :new List<DBInstance>();
            var policy = MooClient.MasterSlaveOptions?.DualWriteError ?? DualWriteErrorPolicy.MasterWins;
            if (sql != null && sql.HasSegments)
            {
                var total = 0;
                foreach (var piece in sql.ExpandSegments())
                    total += WriteFanoutExecutor.ExecuteNonQuery(piece, master, slaves, Executor, policy);
                return total;
            }
            return WriteFanoutExecutor.ExecuteNonQuery(sql, master, slaves, Executor, policy);
        }

        /// <summary>
        /// 执行SQL
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public override int exeNonQuery(SQLCmd sql)
        {
            if (sql == null || sql.Empty) return 0;
            CheckDBForWrite();
            doPrintSQL(sql);
            if (ShouldApplyDualWrite())
                return ExecuteDualWriteNonQuery(sql);
            return DBLive.ExeNonQuery(sql, Executor);
        }
        /// <summary>
        /// 执行异步查询
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public override Task<int> exeNonQueryAsync(SQLCmd sql, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (sql == null || sql.Empty) return Task.FromResult(0);
            CheckDBForWrite();
            doPrintSQL(sql);
            if (ShouldApplyDualWrite())
                return Task.FromResult(ExecuteDualWriteNonQuery(sql));
            return DBLive.ExeNonQueryAsync(sql, cancellationToken, Executor);
        }
        /// <summary>
        /// 批量执行
        /// </summary>
        /// <param name="cmds"></param>
        /// <returns></returns>
        public override int exeNonQuery(IEnumerable<SQLCmd> cmds)
        {
            if (cmds==null ||cmds.Count()==0) return 0;
            if (this._printSQL)
            {
                foreach (SQLCmd cmd in cmds) {
                    printSQL(cmd.sql, cmd.para);
                }
                
            }
            return DBLive.ExeNonQuery(cmds, Executor);
        }
        /// <summary>
        /// 执行一次select查询语句
        /// </summary>
        /// <param name="SQL"></param>
        /// <param name="para"></param>
        /// <returns></returns>
        public override DataTable exeQuery(string SQL, Paras para=null)
        {
            if (para == null) para = new Paras();
            CheckDBForRead();
            if (this._printSQL)
            {
                printSQL(SQL, para);
            }
            var cmd= geneCmd(SQL, para);
            return DBLive.ExeQuery(cmd, Executor);
        }

        /// <summary>
        /// exeQuery 方法（返回 DataTable）。
        /// </summary>
        public override DataTable exeQuery(SQLCmd sql)
        {
            if (sql.para == null) sql.para = new Paras();
            CheckDBForRead();
            doPrintSQL(sql);
            return DBLive.ExeQuery(sql, Executor);
        }
        /// <summary>
        /// 异步查询
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public override Task<DataTable> exeQueryAsync(SQLCmd sql, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (sql.para == null) sql.para = new Paras();
            doPrintSQL(sql);
            return DBLive.ExeQueryAsync(sql, cancellationToken, Executor);
        }

        /// <summary>
        /// 执行一次select查询语句，返回泛型集合。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="SQL"></param>
        /// <param name="para"></param>
        /// <returns></returns>
        public override IEnumerable<T> exeQuery<T>(string SQL, Paras para=null)
        {
            if (para == null) para = new Paras();
            var cmd = geneCmd(SQL, para);
            doPrintSQL(cmd);
            return DBLive.ExeQuery<T>(cmd, Executor);
        }


        /// <summary>
        /// 执行一次select查询语句，返回泛型集合。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="SQL"></param>
        /// <returns></returns>
        public override IEnumerable<T> exeQuery<T>(SQLCmd SQL)
        {
            if (SQL.para == null) SQL.para = new Paras();
            doPrintSQL(SQL);
            return DBLive.ExeQuery<T>(SQL, Executor);
        }
        /// <summary>
        /// 异步查询
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="SQL"></param>
        /// <returns></returns>
        public override Task<IEnumerable<T>> exeQueryAsync<T>(SQLCmd SQL, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (SQL.para == null) SQL.para = new Paras();
            doPrintSQL(SQL);
            return DBLive.ExeQueryAsync<T>(SQL, cancellationToken, Executor);
        }

        private void printSQL(string SQL, Paras para)
        {
            if (this._printSQL)
            {

                if (para != null && onSQLPrint != null)
                {
                    var sql = paraReplaceInto(SQL, para);
                    this.onSQLPrint(sql);
                }

            }
        }

        /// <summary>
        /// 将参数放入SQL
        /// </summary>
        /// <param name="SQL"></param>
        /// <param name="para"></param>
        /// <returns></returns>
        public override string paraReplaceInto(string SQL, Paras para)
        {
            var sql = SQL;
            foreach (var item in para.value)
            {
                sql = sql.Replace(Dialect.expression.paraPrefix + item.Key, "'" + item.Value.val.ToString() + "'");
            }
            return sql;
        }

        /// <summary>
        /// 查询第一列第一个值。没查到时返回-1
        /// </summary>
        /// <returns></returns>
        public override int exeQueryCount(SQLCmd sqlCmd)
        {
            var dt = exeQuery(sqlCmd);
            if (dt.Rows.Count > 0)
            {
                var val = dt.Rows[0][0];
                return Convert.ToInt32(val);
            }
            return -1;
        }
        /// <summary>
        /// 异步执行计数
        /// </summary>
        /// <param name="sqlCmd"></param>
        /// <returns></returns>
        public override async Task<int> exeQueryCountAsync(SQLCmd sqlCmd, CancellationToken cancellationToken = default)
        {
            var dt = await exeQueryAsync(sqlCmd, cancellationToken).ConfigureAwait(false);
            if (dt.Rows.Count > 0)
            {
                var val = dt.Rows[0][0];
                return Convert.ToInt32(val);
            }
            return -1;
        }

        /// <summary>
        /// 根据上下文创建插入语句，可以是单行插入、多行插入、select from等
        /// </summary>
        /// <returns></returns>
        public override int doInsert()
        {

            int res = exeNonQuery(toInsert());
            if (_AutoClearWay== CleanWay.AfterModify||_AutoClearWay== CleanWay.Always) clear();
            return res;
        }

        /// <inheritdoc />
        public override object doInsertReturnId(string identityColumn = null)
        {
            CheckDBForWrite();
            var cmd = toInsertReturnId(identityColumn);
            if (cmd == null || cmd.Empty)
                throw new InvalidOperationException("doInsertReturnId: insert SQL is empty.");
            doPrintSQL(cmd);
            // InsertReturnId 必须走 Scalar（结果集），禁止 exeNonQuery
            var id = DBLive.ExeQueryScalar(cmd, Executor);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always)
                clear();
            return id;
        }

        /// <inheritdoc />
        public override TKey doInsertReturnKey<TKey>(string identityColumn = null)
        {
            var id = doInsertReturnId(identityColumn);
            if (id == null || id is DBNull)
                return default(TKey);
            if (id is TKey direct)
                return direct;
            return (TKey)Convert.ChangeType(id, typeof(TKey));
        }

        /// <inheritdoc />
        public override List<object> doInsertReturnIds(string identityColumn = null)
        {
            CheckDBForWrite();
            var mode = Dialect.GetInsertIdentityMode(identityColumn);
            var multiRow = current != null && current.rows != null && current.rows.Count > 0;

            if (mode == IdentityFetchMode.PostSelect && multiRow)
            {
                throw new NotSupportedException(
                    "doInsertReturnIds: PostSelect dialects cannot return all ids from a multi-row INSERT. " +
                    "Use single-row doInsertReturnId in a loop (same connection/transaction), or a RETURNING/OUTPUT dialect.");
            }

            var cmd = toInsertReturnIds(identityColumn);
            if (cmd == null || cmd.Empty)
                throw new InvalidOperationException("doInsertReturnIds: insert SQL is empty.");
            doPrintSQL(cmd);

            List<object> ids;
            if (mode == IdentityFetchMode.Returning)
            {
                ids = new List<object>();
                foreach (var v in DBLive.ExeQueryFirstField<object>(cmd, Executor))
                    ids.Add(v is DBNull ? null : v);
            }
            else
            {
                // PostSelect 单行（或未开启 Returning）
                var id = DBLive.ExeQueryScalar(cmd, Executor);
                ids = new List<object> { id is DBNull ? null : id };
            }

            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always)
                clear();
            return ids;
        }

        /// <inheritdoc />
        public override List<TKey> doInsertReturnKeys<TKey>(string identityColumn = null)
        {
            var raw = doInsertReturnIds(identityColumn);
            var list = new List<TKey>(raw.Count);
            foreach (var id in raw)
            {
                if (id == null || id is DBNull)
                {
                    list.Add(default(TKey));
                    continue;
                }
                if (id is TKey direct)
                    list.Add(direct);
                else
                    list.Add((TKey)Convert.ChangeType(id, typeof(TKey)));
            }
            return list;
        }

        /// <summary>使用已物化 SQLCmd 执行非查询（门面模板缓存热路径）。</summary>
        internal int exeNonQueryPrepared(SQLCmd sql)
        {
            var res = exeNonQuery(sql);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always)
                clear();
            return res;
        }

        /// <summary>异步：使用已物化 SQLCmd 执行非查询。</summary>
        internal Task<int> exeNonQueryPreparedAsync(SQLCmd sql) =>
            exeNonQueryPreparedAsync(sql, CancellationToken.None);

        /// <summary>异步：使用已物化 SQLCmd 执行非查询（可取消）。</summary>
        internal async Task<int> exeNonQueryPreparedAsync(SQLCmd sql, CancellationToken cancellationToken)
        {
            var res = await exeNonQueryAsync(sql, cancellationToken).ConfigureAwait(false);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always)
                clear();
            return res;
        }
        /// <summary>
        /// 异步执行插入
        /// </summary>
        /// <returns></returns>
        public override async Task<int> doInsertAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var res = await exeNonQueryAsync(toInsert(), cancellationToken).ConfigureAwait(false);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }

        /// <summary>
        /// 注意！为防止误操作，where条件项不得为空。
        /// </summary>
        /// <returns></returns>

        public override int doInsertFrom()
        {
            var sql = this.toInsertFrom();
            if (sql.Empty) return 0;

            int res = exeNonQuery(sql);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }


        /// <summary>
        /// 执行更新语句，默认会自动clear 条件不得为空，如强制更新所有，可以设置1=1
        /// </summary>
        /// <returns></returns>

        public override int doUpdate()
        {
            int res = exeNonQuery(this.toUpdate());
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }
        /// <summary>
        /// 异步执行更新
        /// </summary>
        /// <returns></returns>
        public override async Task<int> doUpdateAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var res = await exeNonQueryAsync(this.toUpdate(), cancellationToken).ConfigureAwait(false);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }

        /// <summary>
        /// 根据 tablename/from/where/set 等部分的设置，创建update from 语句
        /// </summary>
        /// <returns></returns>

        public override int doUpdateFrom()
        {
            var sql = this.toUpdateFrom();
            if (sql.Empty)
            {
                return -1;
            }

            int res = exeNonQuery(sql);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }
        /// <summary>
        /// 创建 merge into 语句并立即执行，执行后清理配置
        /// </summary>
        /// <returns></returns>
        public override int doMergeInto()
        {
            int res = exeNonQuery(this.toMergeInto());
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }
        /// <summary>
        /// 异步执行合并
        /// </summary>
        /// <returns></returns>
        public override async Task<int> doMergeIntoAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var res = await exeNonQueryAsync(this.toMergeInto(), cancellationToken).ConfigureAwait(false);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }

        /// <inheritdoc />
        public override int doUpsert(UpsertMode mode = UpsertMode.Auto)
        {
            int res = Dialect.DoUpsert(this, mode);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }

        /// <inheritdoc />
        public override async Task<int> doUpsertAsync(UpsertMode mode = UpsertMode.Auto, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var res = await Dialect.DoUpsertAsync(this, mode, cancellationToken).ConfigureAwait(false);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }

        /// <summary>
        /// 执行 delete SQL 默认完成后自动clear
        /// </summary>
        /// <returns></returns>

        public override int doDelete()
        {
            if (current.wherePart.Count == 0)
            {
                return -1;
            }

            var sql = this.toDelete();

            int res = exeNonQuery(sql);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }
        /// <summary>
        /// 异步执行删除
        /// </summary>
        /// <returns></returns>
        public override async Task<int> doDeleteAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (current.wherePart.Count == 0)
            {
                return -1;
            }

            var sql = this.toDelete();
            var res = await exeNonQueryAsync(sql, cancellationToken).ConfigureAwait(false);
            if (_AutoClearWay == CleanWay.AfterModify || _AutoClearWay == CleanWay.Always) clear();
            return res;
        }

        //    //删除之前先查询
        //    public int doDeleteBefore(){
        //        if(current.conditionsCount==0){
        //            return -1;
        //        }
        //
        //       string sql=current.buildSelect();
        //        ps.SQL =sql;
        //        int res= DBAccess.RunSQLReturnValInt(ps);
        //        if(autoClear) clear();
        //        return res;
        //    }

        /// <summary>
        /// 与 query 结果缓存同一解析：本实例 setCacheHolder → Client.Cache → 默认 HashCache。
        /// ScriptTemplate 亦经此写入/读取，不另建缓存产品。
        /// </summary>
        internal ISooCache cacheHolder
        {
            get
            {
                if (cache == null)
                {
                    if (Client != null && Client.Cache != null)
                    {
                        cache = Client.Cache;
                    }
                    else
                    {
                        cache = CacheFacory.getHashCache();
                    }

                }
                return cache;
            }
        }
        /// <summary>
        /// 根据上下文配置获取查询结果。
        /// </summary>
        /// <returns></returns>
        public override DataTable query()
        {
            var dt = doSelect("dt", cmd => exeQuery(cmd));
            dealColumnName(dt);
            return dt;
        }

        /// <summary>
        /// 使用已物化的 SQLCmd 执行 query（门面 ScriptTemplate 热路径，跳过内核 toSelect）。
        /// </summary>
        internal DataTable queryPrepared(SQLCmd sql)
        {
            var dt = doSelect("dt", sql, cmd => exeQuery(cmd));
            dealColumnName(dt);
            return dt;
        }

        /// <summary>异步：使用已物化 SQLCmd 执行 query。</summary>
        internal Task<DataTable> queryPreparedAsync(SQLCmd sql) =>
            queryPreparedAsync(sql, CancellationToken.None);

        internal async Task<DataTable> queryPreparedAsync(SQLCmd sql, CancellationToken cancellationToken)
        {
            var dt = await doSelectAsync("dt", sql, cmd => exeQueryAsync(cmd, cancellationToken)).ConfigureAwait(false);
            dealColumnName(dt);
            return dt;
        }

        /// <summary>泛型：使用已物化 SQLCmd 执行 query。</summary>
        internal IEnumerable<T> queryPrepared<T>(SQLCmd sql)
        {
            return doSelect("enum:" + typeof(T).FullName, sql, cmd => exeQuery<T>(cmd));
        }

        /// <summary>异步泛型：使用已物化 SQLCmd 执行 query。</summary>
        internal Task<IEnumerable<T>> queryPreparedAsync<T>(SQLCmd sql) =>
            queryPreparedAsync<T>(sql, CancellationToken.None);

        internal Task<IEnumerable<T>> queryPreparedAsync<T>(SQLCmd sql, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return doSelectAsync("enum:" + typeof(T).FullName, sql, cmd => exeQueryAsync<T>(cmd, cancellationToken));
        }
        /// <summary>
        /// 查询其它的
        /// </summary>
        /// <param name="queryOther"></param>
        /// <returns></returns>
        public override SQLBuilder selectWith(Action<SQLBuilder> queryOther) {
            this.clearSelect();
            if (queryOther != null)
                queryOther(this);
            return this;
        }

        /// <summary>
        /// selectWith 方法（返回 StepBuilder）。
        /// </summary>
        public override SQLBuilder selectWith(string queryOther)
        {
            this.clearSelect();
            select(queryOther);
            return this;
        }
        /// <summary>
        /// 设置汇总字段，配合分页查询使用，可以在分页查询的基础上进行汇总查询，避免重复的条件配置。
        /// </summary>
        /// <param name="queryOther"></param>
        /// <returns></returns>
        public override SQLBuilder selectSummary(string queryOther)
        {
            this._MakeUps.addSummaryField(queryOther);
            return this;
        }

        /// <summary>
        /// 异步查询
        /// </summary>
        /// <returns></returns>
        public override async Task<DataTable> queryAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var dt = await doSelectAsync("dt", cmd => exeQueryAsync(cmd, cancellationToken)).ConfigureAwait(false);
            dealColumnName(dt);
            return dt;
        }
        /// <summary>
        /// 分页查询，返回分页数据和总数。
        /// </summary>
        /// <returns></returns>
        public override PagedDataTable queryPaged() {
            var oldMode = this._AutoClearWay;
            this._AutoClearWay = CleanWay.Never;
            var dt = this.query();
            var total = this.count();
            var res = new PagedDataTable()
            {
                Items = dt,
                Total = total,
                PageNum = this.current.pageNum,
                PageSize = current.pageSize
            };
            this._AutoClearWay = oldMode;
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return res;
        }
        /// <summary>
        /// 查询翻页结果，带汇总
        /// </summary>
        /// <returns></returns>
        public override PagedSumDataTable queryPageSum(string selectCols)
        {
            var oldMode = this._AutoClearWay;
            this._AutoClearWay = CleanWay.Never;
            var dt = this.query();
            clearPage();
            this.selectWith(selectCols)
                .select("Count(*) as ToTal");
            var sumRow = this.queryRow();
            var res = new PagedSumDataTable()
            {
                Items = dt,
                PageNum = this.current.pageNum,
                PageSize = current.pageSize
            };
            if(sumRow != null)
            {
                int columnCount = sumRow.Table.Columns.Count;

                for (int i = 0; i < columnCount; i++)
                {
                    DataColumn col = sumRow.Table.Columns[i];
                    object value = sumRow[i]; // 直接通过索引访问，无查找损耗
                    //Console.WriteLine($"列索引：{i}，列名：{col.ColumnName}，值：{value}");
                    res[col.ColumnName] = value;
                }
            }
            //进行检查，如果Total无值，走原有逻辑
            if (res.Total == null) { 
                res.Total= this.count();
            }
            this._AutoClearWay = oldMode;
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return res;
        }
        /// <summary>
        /// 异步查询有汇总的分页结果，selectCols参数为汇总列的定义，如 sum(price) as TotalPrice, count(*) as TotalCount等，查询结果会放在返回对象的字典里，key为列名。
        /// </summary>
        /// <param name="selectCols"></param>
        /// <returns></returns>
        public override async Task<PagedSumDataTable> queryPageSumAsync(string selectCols, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var oldMode = this._AutoClearWay;
            this._AutoClearWay = CleanWay.Never;
            var dt = await this.queryAsync(cancellationToken).ConfigureAwait(false);
            clearPage();
            this.selectWith(selectCols)
                .select("Count(*) as ToTal");
            var res = new PagedSumDataTable()
            {
                Items = dt,
                PageNum = this.current.pageNum,
                PageSize = current.pageSize
            };
            var sumRow = await this.queryRowAsync(cancellationToken).ConfigureAwait(false);
            if(sumRow != null)
            {
                int columnCount = sumRow.Table.Columns.Count;

                for (int i = 0; i < columnCount; i++)
                {
                    DataColumn col = sumRow.Table.Columns[i];
                    object value = sumRow[i]; // 直接通过索引访问，无查找损耗
                    //Console.WriteLine($"列索引：{i}，列名：{col.ColumnName}，值：{value}");
                    res[col.ColumnName] = value;
                }
            }
            //进行检查，如果Total无值，走原有逻辑
            if (res.Total == null) { 
                res.Total= this.count();
            }
            this._AutoClearWay = oldMode;
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return res;
        }


        /// <summary>
        /// 泛型法，分页查询，返回分页数据和总数。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override PageOutput<T> queryPaged<T>()
        {
            var sumSQL = this._MakeUps.getSummaryFieldSQL();
            if (!string.IsNullOrWhiteSpace(sumSQL))
            {
                return queryPaged<T>(sumSQL);
            }
            var oldMode = this._AutoClearWay;
            this._AutoClearWay = CleanWay.Never;
            var dt = this.query<T>();
            var total = this.count();
            var res = new PageOutput<T>()
            {
                Items = dt,
                Total = total,
                PageNum = this.current.pageNum,
                PageSize = current.pageSize
            };
            this._AutoClearWay = oldMode;
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return res;
        }
        /// <summary>
        /// 翻页查询，为了不干扰现有仓储逻辑，聚合放在了子属性中的版本
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="summSQL"></param>
        /// <returns></returns>
        public override PageOutput<T> queryPaged<T>(string summSQL) {
            return this.queryPaged<T>((res) =>
            {
                var sum = this.querySummary(summSQL,true);
                res.Summary = sum;
                if (sum.TryGetValue("ToTal", out var tt))
                {
                    if (tt is int ttt)
                    {
                        res.Total = ttt;
                    }
                    else
                    {
                        res.Total = this.count();
                    }
                }
                else {
                    res.Total = this.count();
                }
            });        
        }

        /// <summary>
        /// 泛型方法 queryPaged（返回 PageOutput&lt;T&gt;）。
        /// </summary>
        public override PageOutput<T> queryPaged<T>(Action<PageOutput<T>> activeOther)
        {
            var oldMode = this._AutoClearWay;
            this._AutoClearWay = CleanWay.Never;
            var dt = this.query<T>();
            
            var res = new PageOutput<T>()
            {
                Items = dt,
                PageNum = this.current.pageNum,
                PageSize = current.pageSize
            };
            if (activeOther != null) {
                activeOther(res);
            }
            if (res.Total == 0 && dt.Count() > 0) {
                res.Total = count();
            }
            
            this._AutoClearWay = oldMode;
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return res;
        }

        /// <summary>
        /// 执行汇总 SQL 并返回键值结果（可选包含 total 列）。
        /// </summary>
        public override Dictionary<string, object> querySummary(string sumSQL,bool containToal) {
            var res = new Dictionary<string, object>();
            clearPage();
            this.selectWith(sumSQL);
            if (containToal)
            { 
                 select("Count(*) as ToTal");
            }
            var sumRow = this.queryRow();
            if (sumRow != null)
            {
                int columnCount = sumRow.Table.Columns.Count;
                for (int i = 0; i < columnCount; i++)
                {
                    DataColumn col = sumRow.Table.Columns[i];
                    object value = sumRow[i]; // 直接通过索引访问，无查找损耗
                    //Console.WriteLine($"列索引：{i}，列名：{col.ColumnName}，值：{value}");
                    res[col.ColumnName] = value;
                }
            }
            return res;
        }

        /// <summary>
        /// 查询含有汇总的分页结果，selectCols参数为汇总列的定义，如 sum(price) as TotalPrice, count(*) as TotalCount等，查询结果会放在返回对象的字典里，key为列名。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="selectCols"></param>
        /// <returns></returns>
        public override PageSumOutput<T> queryPageSum<T>(string selectCols)
        {
            var oldMode = this._AutoClearWay;
            this._AutoClearWay = CleanWay.Never;
            var dt = this.query<T>();
            var res = new PageSumOutput<T>()
            {
                Items = dt,
                PageNum = this.current.pageNum,
                PageSize = current.pageSize
            };
            clearPage();
            this.selectWith(selectCols)
                .select("Count(*) as ToTal");
            var sumRow = this.queryRow();
            if(sumRow != null)
            {
                int columnCount = sumRow.Table.Columns.Count;
                for (int i = 0; i < columnCount; i++)
                {
                    DataColumn col = sumRow.Table.Columns[i];
                    object value = sumRow[i]; // 直接通过索引访问，无查找损耗
                    //Console.WriteLine($"列索引：{i}，列名：{col.ColumnName}，值：{value}");
                    res[col.ColumnName] = value;
                }
            }


            this._AutoClearWay = oldMode;
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return res;
        }


        /// <summary>
        /// 泛型方法 queryPagedAsync（返回 Task&lt;PageOutput&lt;T&gt;&gt;）。
        /// </summary>
        public override async Task<PageOutput<T>> queryPagedAsync<T>(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var oldMode = this._AutoClearWay;
            this._AutoClearWay = CleanWay.Never;
            var dt = await this.queryAsync<T>(cancellationToken).ConfigureAwait(false);
            var total = this.count();
            var res = new PageOutput<T>()
            {
                Items = dt,
                Total = total,
                PageNum = this.current.pageNum,
                PageSize = current.pageSize
            };
            this._AutoClearWay = oldMode;
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return res;
        }
        /// <summary>
        /// 异步查询分页含有汇总的结果，selectCols参数为汇总列的定义，如 sum(price) as TotalPrice, count(*) as TotalCount等，查询结果会放在返回对象的字典里，key为列名。
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="selectCols"></param>
        /// <returns></returns>
        public override async Task<PageSumOutput<T>> queryPagedSumAsync<T>(string selectCols, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var oldMode = this._AutoClearWay;
            this._AutoClearWay = CleanWay.Never;
            var dt = await this.queryAsync<T>(cancellationToken).ConfigureAwait(false);
            var res = new PageSumOutput<T>()
            {
                Items = dt,
                PageNum = this.current.pageNum,
                PageSize = current.pageSize
            };
            clearPage();
            this.selectWith(selectCols)
                .select("Count(*) as ToTal");
            var sumRow = await this.queryRowAsync(cancellationToken).ConfigureAwait(false);
            if(sumRow != null)
            {
                int columnCount = sumRow.Table.Columns.Count;

                for (int i = 0; i < columnCount; i++)
                {
                    DataColumn col = sumRow.Table.Columns[i];
                    object value = sumRow[i]; // 直接通过索引访问，无查找损耗
                    //Console.WriteLine($"列索引：{i}，列名：{col.ColumnName}，值：{value}");
                    res[col.ColumnName] = value;
                }
            }
            this._AutoClearWay = oldMode;
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return res;
        }
        /// <summary>
        /// 泛型法，查询多行数据
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override IEnumerable<T> query<T>()
        {
            return doSelect("enum:" + typeof(T).FullName,cmd => exeQuery<T>(cmd));
        }
        /// <summary>
        /// 异步查询多行数据，返回泛型集合
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override Task<IEnumerable<T>> queryAsync<T>(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return doSelectAsync("enum:" + typeof(T).FullName, cmd => exeQueryAsync<T>(cmd, cancellationToken));
        }

        /// <summary>
        /// 查询首列的数据，并转换为某个类型
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override IEnumerable<T> queryFirstField<T>()
        {
            return doSelect("firstField:" + typeof(T).FullName, cmd =>
            {
                return DBLive.ExeQueryFirstField<T>(cmd, Executor);
            });
        }
        /// <summary>
        /// 查询单行数据，只会读取第一行，忽略后续数据
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override T queryFirst<T>()
        {
            return doSelect("first:" + typeof(T).FullName, cmd =>
            {
                return DBLive.ExeQueryRow<T>(cmd, Executor);
            });
        }


        /// <summary>
        /// 查询单行数据，查询唯一的一行数据，多行或没有都是null
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override T queryUnique<T>() {
            return queryUniqueInner<T>();
        }
        private T queryUniqueInner<T>()
        {
            return doSelect("unique:" + typeof(T).FullName, cmd =>
            {
                return DBLive.ExeQueryUniqueRow<T>(cmd, Executor);
            });
        }
        private void doPrintSQL(SQLCmd cmd)
        {
            if (!this._printSQL || cmd == null)
                return;
            if (cmd.HasSegments)
            {
                foreach (var piece in cmd.ExpandSegments())
                    printSQL(piece.sql, piece.para);
                return;
            }
            printSQL(cmd.sql, cmd.para);
        }
        /// <summary>
        /// 泛型方法 queryUniqueAsync（返回 Task&lt;T&gt;）。
        /// </summary>
        public override Task<T> queryUniqueAsync<T>(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return queryUniqueInnerAsync<T>(cancellationToken);
        }
        private Task<T> queryUniqueInnerAsync<T>(CancellationToken cancellationToken = default)
        {
            return doSelectAsync("unique:" + typeof(T).FullName, async cmd =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return await DBLive.ExeQueryUniqueRowAsync<T>(cmd, Executor).ConfigureAwait(false);
            });
        }

        /// <summary>
        /// 查询一个数据，只读第一行第一列
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override T queryScalar<T>()
        {
            return doSelect("scalar:" + typeof(T).FullName, cmd =>
            {
                return DBLive.ExeQueryScalar<T>(cmd, Executor);
            });
        }
        /// <summary>
        /// 异步查唯一值
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override Task<T> queryScalarAsync<T>(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return doSelectAsync("scalar:" + typeof(T).FullName, async cmd =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return await DBLive.ExeQueryScalarAsync<T>(cmd, Executor).ConfigureAwait(false);
            });
        }

        /// <summary>
        /// 增加泛型法
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override TResult queryAs<T, TResult>(Func<ExeContext, Type, TResult> onRuning)
        {
            return doSelect("as:" + typeof(T).FullName + ":" + typeof(TResult).FullName, cmd =>
            {
                return DBLive.ExecuteCmd(cmd, (c, cont) => onRuning(cont, typeof(T)));
            });
        }


        /// <summary>
        /// 依据自定义的行读取规则，来创建目标类的list.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="createEntity"></param>
        /// <returns></returns>
        public override List<T> query<T>(Func<DataRow, T> createEntity)
        {
            var dt = query();
            if (dt == null)
            {
                return new List<T>();
            }
            var t = new List<T>();
            foreach (DataRow row in dt.Rows)
            {
                var v = createEntity(row);
                if (v != null)
                {
                    t.Add(v);
                }
            }
            return t;
        }

        /// <summary>
        /// 按行自定义读取（DbDataReader），走 doSelect 物化，供客户端尾投影等使用。
        /// </summary>
        public override IEnumerable<T> queryReader<T>(Func<DbDataReader, T> onReadRow)
            => queryReader("reader:" + typeof(T).FullName, onReadRow);

        /// <summary>
        /// 同 <see cref="queryReader{T}(Func{DbDataReader, T})"/>，可指定结果缓存类型标签（尾投影含投影指纹）。
        /// </summary>
        public override IEnumerable<T> queryReader<T>(string resultTypeTag, Func<DbDataReader, T> onReadRow)
        {
            var tag = string.IsNullOrWhiteSpace(resultTypeTag)
                ? "reader:" + typeof(T).FullName
                : resultTypeTag;
            return doSelect(tag, cmd =>
            {
                CheckDBForRead();
                doPrintSQL(cmd);
                var runner = Executor ?? new DBExecutor(DBLive);
                return runner.ExeQuery(cmd, onReadRow);
            });
        }
        /// <summary>
        /// 查询结果为唯一一行记录的结果，非1行结果返回null
        /// </summary>
        /// <returns></returns>

        public override DataRow queryRow()
        {
            DataTable dt = this.query();
            if (dt.Rows.Count == 1)
            {
                return dt.Rows[0];
            }
            return null;
        }
        /// <summary>
        /// 异步查询唯一行
        /// </summary>
        /// <returns></returns>
        public override async Task<DataRow> queryRowAsync(CancellationToken cancellationToken = default)
        {
            DataTable dt = await this.queryAsync(cancellationToken).ConfigureAwait(false);
            if (dt.Rows.Count == 1)
            {
                return dt.Rows[0];
            }
            return null;
        }
        /// <summary>
        /// 查询唯一的一行，并转换泛型类，等效于queryUniqueT方法
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public override T queryRow<T>()
        {
            return queryUniqueInner<T>();
        }


        /// <summary>
        /// 依据自定义的行读取规则，来创建目标类的list.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="builder"></param>
        /// <returns></returns>
        public override T queryRow<T>(Func<DataRow, T> builder)
        {
            DataTable dt = this.query();
            if (dt.Rows.Count == 1)
            {
                return builder(dt.Rows[0]);
            }
            return default(T);
        }

        /// <summary>
        /// 获取第一行一列的int值结果，查询结果必须为1行，否则返回默认值。
        /// </summary>
        /// <param name="defaultVal"></param>
        /// <returns></returns>
        public override int queryRowInt(int defaultVal)
        {
            var row = queryRow();
            if (row == null)
            {
                return defaultVal;
            }
            return TypeAs.asInt(row[0], defaultVal);
        }
        /// <summary>
        /// queryRowLong 方法（返回 long）。
        /// </summary>
        public override long queryRowLong(long defaultVal)
        {
            var row = queryRow();
            if (row == null)
            {
                return defaultVal;
            }
            return TypeAs.asLong(row[0], defaultVal);
        }
        /// <summary>
        /// 返回字符串值
        /// </summary>
        /// <param name="defaultVal"></param>
        /// <returns></returns>
        public override string queryRowString(string defaultVal)
        {
            var row = queryRow();
            if (row == null)
            {
                return defaultVal;
            }
            return TypeAs.asString(row[0], defaultVal);
        }
        /// <summary>
        /// 获取第一行一列的double值结果，查询结果必须为1行，否则返回默认值。
        /// </summary>
        /// <param name="defaultVal"></param>
        /// <returns></returns>
        public override double queryRowDouble(double defaultVal)
        {
            var row = queryRow();
            if (row == null)
            {
                return defaultVal;
            }
            return TypeAs.asDouble(row[0], defaultVal);
        }

        /// <summary>
        /// 查询结果为唯一一行记录第一列的结果，非1行结果返回null
        /// </summary>
        /// <returns></returns>

        public override Object queryRowValue()
        {
            DataTable dt = this.query();
            if (dt.Rows.Count == 1)
            {
                return dt.Rows[0][0];
            }
            return null;
        }
        /// <summary>
        /// 返回查询结果的计数，使用 select count(*) 执行
        /// </summary>
        /// <returns></returns>
        public override int count()
        {
            if (TryHitUserResultCache("count", out int userHit))
                return userHit;
            var cmd = toSelectCount();
            if (cmd == null || string.IsNullOrEmpty(cmd.sql))
                return 0;
            return doSelectCore("count", cmd, c => exeQueryCount(c));
        }
        /// <summary>
        /// 执行大数据量的查询，返回long
        /// </summary>
        /// <returns></returns>
        public override long countLong()
        {
            if (TryHitUserResultCache("countLong", out long userHit))
                return userHit;
            var cmd = toSelectCount();
            if (cmd == null || string.IsNullOrEmpty(cmd.sql))
                return 0L;
            return doSelectCore("countLong", cmd, c => DBLive.ExeQueryScalar<long>(c, Executor));
        }

        /// <summary>
        /// 检查是否存在匹配记录，使用 EXISTS 优化 SQL 执行
        /// </summary>
        /// <returns></returns>
        public override bool exist()
        {
            var cmd = toSelectExist();
            if (string.IsNullOrEmpty(cmd.sql))
            {
                return false;
            }
            doPrintSQL(cmd);
            var val = DBLive.ExeQueryScalar(cmd, Executor);
            var tar = ToExistResult(val);
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return tar;
        }

        /// <summary>
        /// 异步检查是否存在匹配记录，使用 EXISTS 优化 SQL 执行
        /// </summary>
        /// <returns></returns>
        public override async Task<bool> existAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cmd = toSelectExist();
            if (string.IsNullOrEmpty(cmd.sql))
            {
                return false;
            }
            doPrintSQL(cmd);
            var val = await DBLive.ExeQueryScalarAsync(cmd, cancellationToken, Executor).ConfigureAwait(false);
            var tar = ToExistResult(val);
            if (this._AutoClearWay == CleanWay.Always)
            {
                clear();
            }
            return tar;
        }

        static bool ToExistResult(object val)
        {
            if (val == null || val == DBNull.Value)
                return false;
            if (val is bool b)
                return b;
            return Convert.ToInt32(val) != 0;
        }



        /// <summary>
        /// 翻页包裹，该方法已不再推荐使用，可直接使用setPage构建
        /// </summary>
        /// <param name="orderByPart"></param>
        /// <param name="readsql"></param>
        /// <param name="pageSize"></param>
        /// <param name="pageNum"></param>
        /// <returns></returns>
        public override DataTable exeQuery(string orderByPart, string readsql, int pageSize, int pageNum)
        {
            string sql = this.expression.wrapPageOrder(orderByPart, readsql, pageSize, pageNum);
            return exeQuery(sql, null);
        }
        /// <summary>
        /// 根据某个字段，查询是否存在记录
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <returns></returns>
        public override bool checkExistKey(string key, Object value)
        {
            return checkExistKey(key, value, this.name);
        }
        /// <summary>
        /// 根据某个字段，查询是否存在记录
        /// </summary>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="tableName"></param>
        /// <returns></returns>
        public override bool checkExistKey(string key, Object value, string tableName)
        {
            var kitTmp = this.copy();
            var exists = kitTmp.from(tableName)
                .where(key, value)
                .exist();
            kitTmp = null;
            return exists;
        }
    }
}
