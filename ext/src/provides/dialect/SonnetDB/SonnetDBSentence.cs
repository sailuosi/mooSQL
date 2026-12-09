#if NET10_0_OR_GREATER
using System;
using System.Collections.Generic;
using System.Linq;

namespace mooSQL.data
{
    /// <summary>
    /// SonnetDB 元数据 / 探活 SQL（information_schema + SHOW TABLES）。
    /// </summary>
    public class SonnetDBSentence : SQLSentence
    {
        /// <summary>
        /// 初始化 SonnetDBSentence 的新实例。
        /// </summary>
        public SonnetDBSentence(Dialect dia) : base(dia) { }

        /// <summary>
        /// getTableColumns。
        /// </summary>
        public override SQLBuilder getTableColumns(string tableName, SQLBuilder builder)
        {
            builder.from("t", t =>
            {
                t.select("co.column_name as columnName, co.data_type as columnType, co.character_maximum_length as columnLen, '' as columnDesc ")
                    .from("information_schema.columns co")
                    .where("table_name", tableName);
            });
            return builder;
        }

        /// <summary>
        /// GetDataBaseSql。
        /// </summary>
        public override string GetDataBaseSql => "SELECT current_database() AS Name";

        /// <summary>
        /// 获取或设置 GetColumnInfosByTableNameSql。
        /// </summary>
        public override string GetColumnInfosByTableNameSql =>
            "SELECT column_name AS Name, data_type AS DbTypeText, " +
            "character_maximum_length AS MaxLength, numeric_scale AS Scale, " +
            "column_default AS DefaultValue, '' AS Comment, " +
            "false AS IsPrimary, " +
            "CASE WHEN UPPER(CAST(column_default AS STRING)) LIKE '%AUTO_INCREMENT%' OR UPPER(CAST(extra AS STRING)) LIKE '%AUTO_INCREMENT%' THEN true ELSE false END AS IsIdentity, " +
            "CASE WHEN is_nullable = 'YES' THEN true ELSE false END AS IsNullable, " +
            "ordinal_position AS Position " +
            "FROM information_schema.columns WHERE table_name = '{0}' ORDER BY ordinal_position";

        /// <summary>
        /// GetDbColumnCaptionsByTableName。
        /// </summary>
        public override List<DbColumnCaption> GetDbColumnCaptionsByTableName(string tableName)
        {
            try
            {
                return DBLive.useSQL()
                    .select("column_name AS Name, '' AS Caption")
                    .from("information_schema.columns")
                    .where("table_name", tableName)
                    .query<DbColumnCaption>()
                    .ToList();
            }
            catch
            {
                return new List<DbColumnCaption>();
            }
        }

        /// <summary>
        /// 获取或设置 GetTableInfoListSql。
        /// </summary>
        public override string GetTableInfoListSql =>
            "SELECT table_name AS Name, '' AS Comment FROM information_schema.tables WHERE table_type = 'BASE TABLE'";

        /// <summary>
        /// 获取或设置 GetViewInfoListSql。
        /// </summary>
        public override string GetViewInfoListSql =>
            "SELECT table_name AS Name, '' AS Description FROM information_schema.tables WHERE table_type = 'VIEW'";

        /// <summary>
        /// GetDbTableListAll。
        /// </summary>
        public override List<DbTableInfo> GetDbTableListAll(GetDbTableListOptions options = null)
        {
            var list = GetDbTableList() ?? new List<DbTableInfo>();
            string db = null;
            try
            {
                db = DBLive.ExeQueryScalar<string>("SELECT current_database()", null);
            }
            catch { /* ignore */ }
            foreach (var t in list)
            {
                if (string.IsNullOrEmpty(t.Schema))
                    t.Schema = db ?? "main";
            }
            return FinalizeDbTableListAll(list, options);
        }

        /// <summary>
        /// GetDbSchemaList。
        /// </summary>
        public override List<DbSchemaInfo> GetDbSchemaList(GetDbSchemaListOptions options = null)
        {
            string db = null;
            try { db = DBLive.ExeQueryScalar<string>("SELECT current_database()", null); }
            catch { /* ignore */ }
            db ??= "main";
            if (options != null)
            {
                options.CurrentDatabaseName ??= db;
                if (options.HasDatabaseScope && !options.ShouldIncludeDatabase(db))
                    return new List<DbSchemaInfo>();
            }
            return new List<DbSchemaInfo>
            {
                new DbSchemaInfo { Database = db, Name = "main", IsDefault = true }
            };
        }

        /// <summary>
        /// buildHasTable。
        /// </summary>
        public override SQLCmd buildHasTable(string TableName)
        {
            // SHOW TABLES 为引擎原生；information_schema.tables 亦列出关系表
            return DBLive.useSQL()
                .select("count(1)")
                .from("information_schema.tables")
                .where("table_name", TableName)
                .toSelect();
        }

        /// <summary>
        /// GetTablePKName。
        /// </summary>
        public override string GetTablePKName(string table) => string.Empty;

        /// <summary>
        /// IsView。
        /// </summary>
        public override bool? IsView(string tabelOrViewName, string dbName = null)
        {
            if (string.IsNullOrWhiteSpace(tabelOrViewName)) return null;
            try
            {
                var type = DBLive.useSQL()
                    .select("table_type")
                    .from("information_schema.tables")
                    .where("table_name", tabelOrViewName)
                    .queryRowString(null);
                if (string.IsNullOrEmpty(type)) return false;
                return string.Equals(type, "VIEW", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// IsExitsTableCol。
        /// </summary>
        public override bool? IsExitsTableCol(string table, string col)
        {
            if (string.IsNullOrWhiteSpace(table) || string.IsNullOrWhiteSpace(col)) return null;
            try
            {
                var c = DBLive.useSQL()
                    .from("information_schema.columns")
                    .where("table_name", table)
                    .where("column_name", col)
                    .count();
                return c > 0;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// IsExitsTableIndex。
        /// </summary>
        public override bool IsExitsTableIndex(string table, string indexName)
        {
            if (string.IsNullOrWhiteSpace(table) || string.IsNullOrWhiteSpace(indexName)) return false;
            try
            {
                var c = DBLive.useSQL()
                    .from("information_schema.statistics")
                    .where("table_name", table)
                    .where("index_name", indexName)
                    .count();
                return c > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// IsConnectionLost。
        /// </summary>
        public override bool IsConnectionLost(Exception ex)
        {
            if (ex == null) return false;
            return MatchMessage(ex,
                "connection was closed",
                "Connection was closed",
                "database is already closed",
                "SndbServerException",
                "transport",
                "unauthorized");
        }
    }
}
#endif
