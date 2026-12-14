using System;
using FluentAssertions;
using mooSQL.Pure.Tests.TestHelpers;
using mooSQL.data;
using mooSQL.data.model;
using Xunit;

namespace TestMooSQL.src;

/// <summary>
/// PG 方言 GetEffectiveDataFam：基优先级之后按 CLR 补缺省（long→Long 等）。
/// </summary>
public class NpgsqlGetEffectiveDataFamTests : IDisposable
{
    const string TagId = "pg.effective.fam.tag";

    readonly DBInstance _pg;

    public NpgsqlGetEffectiveDataFamTests()
    {
        _pg = TestDatabaseHelper.CreateTestDBInstance(DataBaseType.PostgreSQL);
        _pg.RegisterColumnTypeByTag(TagId, DataFam.Guid);
    }

    public void Dispose() { }

    [SooTable("pg_eff_fam_demo")]
    class ClrDefaultEntity
    {
        [SooColumn("ff_id", IsPrimaryKey = true)]
        public long Id { get; set; }

        [SooColumn("ff_code", Length = 64)]
        public string Code { get; set; } = "";

        [SooColumn("ff_qty")]
        public int Qty { get; set; }

        [SooColumn("ff_oid")]
        public Guid Oid { get; set; }

        [SooColumn("ff_flag")]
        public bool Flag { get; set; }

        [SooColumn("ff_amt")]
        public decimal Amt { get; set; }

        [SooColumn("ff_stamp")]
        public DateTime Stamp { get; set; }
    }

    [SooTable("pg_eff_fam_override")]
    class ExplicitDataTypeEntity
    {
        [SooColumn("ff_id", IsPrimaryKey = true, DataType = DataFam.Int64)]
        public long Id { get; set; }

        [SooColumn("ff_tag_pk", Tag = TagId, Length = 64)]
        public string TagPk { get; set; } = "";
    }

    SQLExpression Exp => _pg.dialect.expression;

    [Fact]
    public void Clr_Defaults_When_DataType_Empty()
    {
        var en = _pg.Client.EntityCash.getEntityInfo<ClrDefaultEntity>();

        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ClrDefaultEntity.Id)))
            .Should().Be(DataFam.Long);
        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ClrDefaultEntity.Qty)))
            .Should().Be(DataFam.Int32);
        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ClrDefaultEntity.Oid)))
            .Should().Be(DataFam.Guid);
        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ClrDefaultEntity.Flag)))
            .Should().Be(DataFam.Boolean);
        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ClrDefaultEntity.Amt)))
            .Should().Be(DataFam.Decimal);
        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ClrDefaultEntity.Stamp)))
            .Should().Be(DataFam.DateTime2);
        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ClrDefaultEntity.Code)))
            .Should().Be(DataFam.Undefined);
    }

    [Fact]
    public void Explicit_DataType_And_Tag_Beat_Clr_Default()
    {
        var en = _pg.Client.EntityCash.getEntityInfo<ExplicitDataTypeEntity>();

        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ExplicitDataTypeEntity.Id)))
            .Should().Be(DataFam.Int64);
        Exp.GetEffectiveDataFam(en.GetColumn(nameof(ExplicitDataTypeEntity.TagPk)))
            .Should().Be(DataFam.Guid);
    }

    [Fact]
    public void TryConvertColumnValue_Long_Column_Coerces_String()
    {
        var en = _pg.Client.EntityCash.getEntityInfo<ClrDefaultEntity>();
        var col = en.GetColumn(nameof(ClrDefaultEntity.Id));

        Exp.TryConvertColumnValue(col, "123", out var v, out var fam)
            .Should().BeTrue();
        fam.Should().Be(DataFam.Long);
        v.Should().Be(123L);
    }

    [Fact]
    public void DbInstance_GetEffectiveDataFam_Unchanged_Without_Clr_Default()
    {
        var en = _pg.Client.EntityCash.getEntityInfo<ClrDefaultEntity>();
        var id = en.GetColumn(nameof(ClrDefaultEntity.Id));

        // DBInstance 保持方言中立：无 DataType/Tag/Guid 时仍为 Undefined
        _pg.GetEffectiveDataFam(id).Should().Be(DataFam.Undefined);
        Exp.GetEffectiveDataFam(id).Should().Be(DataFam.Long);
    }
}
