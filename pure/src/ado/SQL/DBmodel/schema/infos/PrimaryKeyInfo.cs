using System.Diagnostics;

namespace mooSQL.data.model
{
	/// <summary>
	/// 主键列元数据信息。
	/// </summary>
	[DebuggerDisplay("TableID = {TableID}, PrimaryKeyName = {PrimaryKeyName}, ColumnName = {ColumnName}, Ordinal = {Ordinal}")]
	public class PrimaryKeyInfo
	{
		/// <summary>
		/// 字段 TableID（string）。
		/// </summary>
		public string  TableID    = null!;
		/// <summary>
		/// 字段 PrimaryKeyName（string?）。
		/// </summary>
		public string? PrimaryKeyName;
		/// <summary>
		/// 字段 ColumnName（string）。
		/// </summary>
		public string  ColumnName = null!;
		/// <summary>
		/// 字段 Ordinal（int）。
		/// </summary>
		public int     Ordinal;
	}
}