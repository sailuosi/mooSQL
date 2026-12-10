using System;
using FluentAssertions;
using mooSQL.data;
using mooSQL.data.Mapping;
using Xunit;

namespace mooSQL.Pure.Tests
{
    public class EntityTableFmtTests
    {
        [Fact]
        public void Fmt_SnakeCase_Converts_Implicit_Table_And_Columns()
        {
            var factory = new BaseEntityAnalyseFactory();
            factory.register(new MooEntityAnalyser());

            var info = factory.doAnalyse(typeof(FmtSnakeEntity));
            info.DbTableName.Should().Be("fmt_snake_entity");
            info.GetColumn(nameof(FmtSnakeEntity.CreatedAt)).DbColumnName.Should().Be("created_at");
            info.GetColumn(nameof(FmtSnakeEntity.ExplicitCol)).DbColumnName.Should().Be("keep_me");
        }

        [Fact]
        public void Explicit_Table_Name_Skips_Fmt_Columns_Still_Convert()
        {
            var factory = new BaseEntityAnalyseFactory();
            factory.register(new MooEntityAnalyser());

            var info = factory.doAnalyse(typeof(FmtExplicitTableEntity));
            info.DbTableName.Should().Be("Orders");
            info.GetColumn(nameof(FmtExplicitTableEntity.CreatedAt)).DbColumnName.Should().Be("created_at");
        }

        [Fact]
        public void Fmt_CamelCase_And_PascalCase()
        {
            var factory = new BaseEntityAnalyseFactory();
            factory.register(new MooEntityAnalyser());

            var camel = factory.doAnalyse(typeof(FmtCamelEntity));
            camel.DbTableName.Should().Be("fmtCamelEntity");
            camel.GetColumn(nameof(FmtCamelEntity.CreatedAt)).DbColumnName.Should().Be("createdAt");

            var pascal = factory.doAnalyse(typeof(FmtPascalEntity));
            pascal.DbTableName.Should().Be("FmtPascalEntity");
            pascal.GetColumn(nameof(FmtPascalEntity.created_at)).DbColumnName.Should().Be("CreatedAt");
        }

        [Fact]
        public void FmtKey_Custom_And_Unregistered_Throws()
        {
            EntityNameConvert.Register("acme_test_fmt", s => "t_" + EntityNameConvert.ToSnakeCase(s));

            var factory = new BaseEntityAnalyseFactory();
            factory.register(new MooEntityAnalyser());

            var info = factory.doAnalyse(typeof(FmtKeyAcmeEntity));
            info.DbTableName.Should().Be("t_fmt_key_acme_entity");
            info.GetColumn(nameof(FmtKeyAcmeEntity.CreatedAt)).DbColumnName.Should().Be("t_created_at");

            Action act = () => factory.doAnalyse(typeof(FmtKeyMissingEntity));
            act.Should().Throw<InvalidOperationException>()
                .WithMessage("*missing_fmt_key_xyz*");
        }

        [Fact]
        public void FmtKey_Wins_Over_Fmt()
        {
            EntityNameConvert.Register("fmtkey_over_fmt", EntityNameConvert.ToCamelCase);

            var factory = new BaseEntityAnalyseFactory();
            factory.register(new MooEntityAnalyser());

            var info = factory.doAnalyse(typeof(FmtKeyOverFmtEntity));
            info.DbTableName.Should().Be("fmtKeyOverFmtEntity");
            info.GetColumn(nameof(FmtKeyOverFmtEntity.CreatedAt)).DbColumnName.Should().Be("createdAt");
        }

        [Fact]
        public void Table_Fmt_Overrides_Global_Convert()
        {
            var analyser = new MooEntityAnalyser();
            analyser.TableNameConvert = EntityNameConvert.ToPascalCase;
            analyser.ColumnNameConvert = EntityNameConvert.ToPascalCase;
            var factory = new BaseEntityAnalyseFactory();
            factory.register(analyser);

            var snake = factory.doAnalyse(typeof(FmtSnakeEntity));
            snake.DbTableName.Should().Be("fmt_snake_entity");
            snake.GetColumn(nameof(FmtSnakeEntity.CreatedAt)).DbColumnName.Should().Be("created_at");

            var plain = factory.doAnalyse(typeof(NoFmtEntity));
            plain.DbTableName.Should().Be("NoFmtEntity");
            plain.GetColumn(nameof(NoFmtEntity.CreatedAt)).DbColumnName.Should().Be("CreatedAt");
        }

        [Fact]
        public void RegisterNameFmt_Via_MooClient_Facade()
        {
            var client = new MooClient();
            client.RegisterNameFmt("client_fmt_probe", s => "c_" + s.ToLowerInvariant());

            EntityNameConvert.TryResolve("client_fmt_probe", out var convert).Should().BeTrue();
            convert("AbC").Should().Be("c_abc");
        }

        [SooTable(Fmt = EntityNameFmt.SnakeCase)]
        class FmtSnakeEntity
        {
            [SooColumn]
            public DateTime CreatedAt { get; set; }

            [SooColumn("keep_me")]
            public string ExplicitCol { get; set; }
        }

        [SooTable("Orders", Fmt = EntityNameFmt.SnakeCase)]
        class FmtExplicitTableEntity
        {
            [SooColumn]
            public DateTime CreatedAt { get; set; }
        }

        [SooTable(Fmt = EntityNameFmt.CamelCase)]
        class FmtCamelEntity
        {
            [SooColumn]
            public DateTime CreatedAt { get; set; }
        }

        [SooTable(Fmt = EntityNameFmt.PascalCase)]
        class FmtPascalEntity
        {
            [SooColumn]
            public DateTime created_at { get; set; }
        }

        [SooTable(FmtKey = "acme_test_fmt")]
        class FmtKeyAcmeEntity
        {
            [SooColumn]
            public DateTime CreatedAt { get; set; }
        }

        [SooTable(FmtKey = "missing_fmt_key_xyz")]
        class FmtKeyMissingEntity
        {
            [SooColumn]
            public DateTime CreatedAt { get; set; }
        }

        [SooTable(Fmt = EntityNameFmt.SnakeCase, FmtKey = "fmtkey_over_fmt")]
        class FmtKeyOverFmtEntity
        {
            [SooColumn]
            public DateTime CreatedAt { get; set; }
        }

        [SooTable]
        class NoFmtEntity
        {
            [SooColumn]
            public DateTime CreatedAt { get; set; }
        }
    }
}
