using FluentAssertions;
using mooSQL.data;
using mooSQL.data.Mapping;
using Xunit;

namespace mooSQL.Pure.Tests
{
    /// <summary>
    /// PG 折叠小写列名 vs 显式 Pascal 前缀 SooColumn（如 Kkb_Id）的物化绑定。
    /// </summary>
    public class DefaultTypeMapColumnMatchTests
    {
        static MooClient CreateClient()
        {
            var client = new MooClient();
            var factory = new BaseEntityAnalyseFactory();
            factory.register(new MooEntityAnalyser());
            client.entityAnalyseFactory = factory;
            return client;
        }

        [SooTable("KnKnowledgeBase")]
        class KbEntity
        {
            [SooColumn("Kkb_Id", IsPrimaryKey = true, Length = 36)]
            public string Id { get; set; }

            [SooColumn("Kkb_Name", Length = 256)]
            public string Name { get; set; }

            [SooColumn("Kkb_SpaceId")]
            public System.Guid SpaceId { get; set; }
        }

        [Fact]
        public void GetMember_Binds_PrefixedSooColumn_To_LowerReaderName()
        {
            var client = CreateClient();
            // 触发 EntityCash 解析
            var en = client.EntityCash.getEntityInfo<KbEntity>();
            en.GetColumn(nameof(KbEntity.Id)).DbColumnName.Should().Be("Kkb_Id");

            var map = new DefaultTypeMap(typeof(KbEntity), client, matchUnderscores: true);
            var idMap = map.GetMember("kkb_id");
            idMap.Should().NotBeNull();
            idMap.Property.Should().NotBeNull();
            idMap.Property.Name.Should().Be(nameof(KbEntity.Id));

            var nameMap = map.GetMember("kkb_name");
            nameMap.Should().NotBeNull();
            nameMap.Property.Name.Should().Be(nameof(KbEntity.Name));

            var spaceMap = map.GetMember("kkb_spaceid");
            spaceMap.Should().NotBeNull();
            spaceMap.Property.Name.Should().Be(nameof(KbEntity.SpaceId));
        }

        [Fact]
        public void GetMember_PropertyFallback_IgnoreCase_StillWorks()
        {
            var client = CreateClient();
            client.EntityCash.getEntityInfo<PlainEntity>();

            var map = new DefaultTypeMap(typeof(PlainEntity), client, matchUnderscores: true);
            var m = map.GetMember("pid");
            m.Should().NotBeNull();
            m.Property.Name.Should().Be(nameof(PlainEntity.Pid));
        }

        [SooTable("Plain")]
        class PlainEntity
        {
            [SooColumn(Caption = "父Id")]
            public long Pid { get; set; }
        }
    }
}
