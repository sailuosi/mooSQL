using System.Diagnostics;

namespace mooSQL.data.model
{
	using Common;

	/// <summary>
	/// SQL 参数值与数据库类型。
	/// </summary>
	[DebuggerDisplay("{ProviderValue}, {DbDataType}")]
	public class SQLParameterValue
	{
		/// <summary>
		/// 初始化 SQLParameterValue（构造）。
		/// </summary>
		public SQLParameterValue(object? providerValue, DbDataType dbDataType)
		{
			ProviderValue = providerValue;
			DbDataType    = dbDataType;
		}

		/// <summary>
		/// 属性 ProviderValue（object?）。
		/// </summary>
		public object?    ProviderValue { get; }
		/// <summary>
		/// 属性 DbDataType（DbDataType）。
		/// </summary>
		public DbDataType DbDataType    { get; }
	}
}