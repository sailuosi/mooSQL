using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace mooSQL.data.model
{
	using Common;


	using mooSQL.data;
    using mooSQL.data.Mapping;
    using mooSQL.data.model;
	/// <summary>
	/// 代表某个实体类对应的表，含有实体映射信息。
	/// </summary>
	public class TableWord : ExpWordBase,ITableNode
	{
        /// <inheritdoc />
        public override Clause Accept(ClauseVisitor visitor)
        {
            return visitor.VisitTableWord(this);
        }
        #region Init

        /// <summary>按对象类型、可选源 Id 与表名初始化表节点。</summary>
        public TableWord(Type objectType, int? sourceId, SqlObjectName tableName, Type type = null) : base(ClauseType.SqlTable, type)
        {
			SourceID   = sourceId ?? Interlocked.Increment(ref SelectQueryClause.SourceIDCounter);
			ObjectType = objectType;
			TableName  = tableName;
			_all       = FieldWord.All(this);
		}

		/// <summary>按完整表元数据初始化表节点。</summary>
		public TableWord(
			int                      id,
			string?                  expression,
			string                   alias,
			SqlObjectName            tableName,
			Type                     objectType,
			SequenceNameAttribute[]? sequenceAttributes,
			IEnumerable<FieldWord>    fields,
			SqlTableType             sqlTableType,
			IExpWord[]?        tableArguments,
			TableOptions             tableOptions,
			string?                  tableID)
			: this(objectType, id, tableName)
		{
			Expression         = expression;
			Alias              = alias;
			SequenceAttributes = sequenceAttributes;
			ID                 = tableID;

			AddRange(fields);

			SqlTableType   = sqlTableType;
			TableArguments = tableArguments;
			TableOptions   = tableOptions;

			_all ??= FieldWord.All(this);
		}

		#endregion

		#region Init from type

		/// <summary>按 <see cref="EntityInfo"/> 初始化表节点。</summary>
		public TableWord(EntityInfo entityDescriptor, string? physicalName = null)
			: this(entityDescriptor.Type, (int?)null, new(string.Empty))
		{
			var bl=physicalName != null && entityDescriptor.DbTableName != physicalName;
			TableName = new SqlObjectName(entityDescriptor.DbTableName,entityDescriptor.ServerName,entityDescriptor.DatabaseName,entityDescriptor.SchemaName);

            if (bl)
			{

				entityDescriptor.DbTableName = physicalName;

			}


			//TableOptions = entityDescriptor.TableOptions;

			foreach (var column in entityDescriptor.Columns)
			{
				var field = new FieldWord(this,column.DbColumnName);
				field.ColumnDescriptor = column;
				Add(field);

				if (field.Type.DataType == DataFam.Undefined)
				{
					//var dataType = entityDescriptor.MappingSchema.GetDataType(field.Type.SystemType);

					//if (dataType.Type.DataType == DataType.Undefined)
					//{
					//	dataType = entityDescriptor.MappingSchema.GetUnderlyingDataType(field.Type.SystemType, out var canBeNull);

					//	if (canBeNull)
					//		field.CanBeNull = true;
					//}

					//field.Type = field.Type.WithDataType(dataType.Type.DataType);

					//// try to get type from converter
					//if (field.Type.DataType == DataType.Undefined)
					//{
					//	try
					//	{
					//		var converter = entityDescriptor.MappingSchema.GetConverter(
					//			field.Type,
					//			new DbDataType(typeof(DataParameter)),
					//			true,
					//			ConversionType.ToDatabase);

					//		var parameter = converter?.ConvertValueToParameter(DefaultValue.GetValue(field.Type.SystemType, entityDescriptor.MappingSchema));
					//		if (parameter != null)
					//			field.Type = field.Type.WithDataType(parameter.DataType);
					//	}
					//	catch
					//	{
					//		// converter cannot handle default value?
					//	}
					//}

					if (field.Type.Length    == null) field.Type = field.Type.WithLength   (column.Length);
					if (field.Type.Precision == null) field.Type = field.Type.WithPrecision(column.Precision);
					if (field.Type.Scale     == null) field.Type = field.Type.WithScale    (column.Scale);
				}
			}

			var identityField = GetIdentityField();

			if (identityField != null)
			{
				var cd = entityDescriptor.FieldMap[identityField.Name]!;
				//SequenceAttributes = cd.SequenceName == null ? null : new[] { cd.SequenceName };
			}

			_all ??= FieldWord.All(this);
		}

		#endregion

		#region Init from Table

		/// <summary>复制已有表节点。</summary>
		public TableWord(TableWord table)
			: this(table.ObjectType, null, table.TableName)
		{
			Alias              = table.Alias;
			SequenceAttributes = table.SequenceAttributes;

			foreach (var field in table.Fields)
				Add(new FieldWord(field));

			SqlTableType       = table.SqlTableType;
			SqlQueryExtensions = table.SqlQueryExtensions;

			Expression         = table.Expression;
			TableArguments     = table.TableArguments;

			_all ??= FieldWord.All(this);
		}

		/// <summary>复制表节点并替换字段与参数。</summary>
		public TableWord(TableWord table, IEnumerable<FieldWord> fields, IExpWord[] tableArguments)
			: this(table.ObjectType, null, table.TableName)
		{
			Alias              = table.Alias;
			Expression         = table.Expression;
			SequenceAttributes = table.SequenceAttributes;
			TableOptions       = table.TableOptions;

			AddRange(fields);

			SqlTableType       = table.SqlTableType;
			TableArguments     = tableArguments;
			SqlQueryExtensions = table.SqlQueryExtensions;

			_all ??= FieldWord.All(this);
		}

		#endregion

		#region Overrides

		/// <inheritdoc />
		public override ClauseType NodeType => ClauseType.SqlTable;



		/// <inheritdoc />
		public override bool Equals(IExpWord? other, Func<IExpWord, IExpWord, bool> comparer)
		{
			if (ReferenceEquals(this, other))
				return true;

			if (other is not TableWord otherTable)
				return false;

			return ObjectType == otherTable.ObjectType &&
			       TableName  == otherTable.TableName  &&
			       Alias      == otherTable.Alias;
		}

		//public override bool CanBeNullable(NullabilityContext nullability) => CanBeNull;

		/// <inheritdoc />
		public override int Precedence => PrecedenceLv.Primary;
		//public override Type SystemType => ObjectType;
		
		#endregion

		#region Public Members

		/// <summary>
		/// Search for table field by mapping class member name.
		/// </summary>
		/// <param name="memberName">Mapping class member name.</param>
		public FieldWord? FindFieldByMemberName(string memberName)
		{
			_fieldsLookup.TryGetValue(memberName, out var field);
			return field;
		}

		/// <summary>表别名。</summary>
		public         string?           Alias          { get; set; }
		/// <summary>表名或物理对象名。</summary>
		public virtual SqlObjectName     TableName      { get; set; }
		/// <summary>映射 CLR 类型。</summary>
		public         Type              ObjectType     { get; protected internal set; }
		/// <summary>SQL 表类型。</summary>
		public virtual SqlTableType      SqlTableType   { get; set; }
		/// <summary>表选项与提示。</summary>
		public         TableOptions      TableOptions   { get; set; }
		/// <summary>表标识。</summary>
		public virtual string?           ID             { get; set; }

		/// <summary>是否可空。</summary>
		public bool CanBeNull { get; set; } = true;

		/// <summary>
		/// Custom SQL expression format string (used together with <see cref="TableArguments"/>) to
		/// transform <see cref="TableWord"/> to custom table expression.
		/// Arguments:
		/// <list type="bullet">
		/// <item>{0}: <see cref="TableName"/></item>
		/// <item>{1}: <see cref="Alias"/></item>
		/// <item>{2+}: arguments from <see cref="TableArguments"/> (with index adjusted by 2)</item>
		/// </list>
		/// </summary>
		public string?           Expression     { get; set; }
		/// <summary><see cref="Expression"/> 的参数列表。</summary>
		public IExpWord[]? TableArguments { get; set; }

        /// <summary>日志用表名。</summary>
        public string NameForLogging => Expression ?? TableName.Name;

		// list user to preserve order of fields in queries
		internal readonly List<FieldWord>              _orderedFields = new();
		readonly          Dictionary<string,FieldWord> _fieldsLookup  = new();

		/// <summary>字段列表。</summary>
		public           List<FieldWord> Fields => _orderedFields;
		/// <summary>查询 hint 扩展。</summary>
		public List<QueryExtension>? SqlQueryExtensions { get; set; }

		// identity fields cached, as it is most used fields filter
		private readonly List<FieldWord>                  _identityFields = new ();
		/// <summary>标识列集合。</summary>
		public IReadOnlyList<FieldWord> IdentityFields => _identityFields;

		internal void ClearFields()
		{
			_fieldsLookup  .Clear();
			_orderedFields .Clear();
			_identityFields.Clear();
		}

		/// <summary>序列或自增特性。</summary>
		public SequenceNameAttribute[]? SequenceAttributes { get; protected set; }

		FieldWord?       _all;
		/// <summary><c>*</c> 全字段。</summary>
		public FieldWord All => _all!;

		/// <summary>获取标识列；无标识列时回退到单列主键。</summary>
		public FieldWord? GetIdentityField()
		{
			foreach (var field in Fields)
				if (field.IsIdentity)
					return field;

			var keys = GetKeys(true);

			if (keys?.Count == 1)
				return (FieldWord)keys[0];

			return null;
		}

		/// <summary>添加字段到表节点。</summary>
		public void Add(FieldWord field)
		{
			//if (field.Table != null) throw new InvalidOperationException("Invalid parent table.");

			field.Table = this;

			if (field.Name == "*")
				_all = field;
			else if(field.Name != null)
			{
				_fieldsLookup.Add(field.Name, field);
				_orderedFields.Add(field);

				if (field.IsIdentity)
					_identityFields.Add(field);
			}
		}

		/// <summary>批量 <see cref="Add"/>。</summary>
		public void AddRange(IEnumerable<FieldWord> collection)
		{
			foreach (var item in collection)
				Add(item);
		}

		#endregion

		#region ISqlTableSource Members

		/// <inheritdoc />
		public int SourceID { get; }

        /// <inheritdoc />
        public string Name => TableName.Name;

        List<IExpWord>? _keyFields;
        /// <inheritdoc />
        public override Type SystemType => ObjectType;
        /// <inheritdoc />
        public virtual IList<IExpWord>? GetKeys(bool allIfEmpty)
		{
			_keyFields ??=
			(
				from f in Fields
				where f.IsPrimaryKey
				orderby f.PrimaryKeyOrder
				select f as IExpWord
			)
			.ToList();

			if (_keyFields.Count == 0 && allIfEmpty)
				return Fields.Select(f => f as IExpWord).ToList();

			return _keyFields;
		}

		#endregion

		#region System tables

		/// <summary>OUTPUT 上下文中的 INSERTED 伪表。</summary>
		public static TableWord Inserted(EntityInfo entityDescriptor)
			=> new (entityDescriptor)
			{
				TableName    = new ("INSERTED"),
				SqlTableType = SqlTableType.SystemTable,
			};

        /// <summary>OUTPUT 上下文中的 DELETED 伪表。</summary>
        public static TableWord Deleted(EntityInfo entityDescriptor)
			=> new (entityDescriptor)
			{
				TableName    = new ("DELETED"),
				SqlTableType = SqlTableType.SystemTable,
			};

		#endregion



	}
}
