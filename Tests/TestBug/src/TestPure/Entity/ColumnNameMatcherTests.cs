using FluentAssertions;
using mooSQL.data;
using mooSQL.data.Mapping;
using Xunit;

namespace mooSQL.Pure.Tests
{
    public class ColumnNameMatcherTests
    {
        [Theory]
        [InlineData("Kkb_Id", "kkb_id")]
        [InlineData("kkb_id", "Kkb_Id")]
        [InlineData("KkbId", "kkb_id")]
        [InlineData("user_id", "UserId")]
        [InlineData("UserId", "user_id")]
        [InlineData("process_id", "ProcessId")]
        [InlineData("CreatedAt", "created_at")]
        [InlineData("createdAt", "created_at")]
        [InlineData("Id", "id")]
        public void Equals_CrossStyle_And_Case(string left, string right)
        {
            ColumnNameMatcher.Equals(left, right, NameCaseMode.ToLower).Should().BeTrue();
            ColumnNameMatcher.Equals(left, right, NameCaseMode.Keep).Should().BeTrue();
        }

        [Theory]
        [InlineData("KKB_ID", "kkb_id", NameCaseMode.ToUpper)]
        [InlineData("KKB_ID", "kkb_id", NameCaseMode.ToLower)]
        public void Equals_NameCase_Normalize(string left, string right, NameCaseMode mode)
        {
            ColumnNameMatcher.Equals(left, right, mode).Should().BeTrue();
        }

        [Fact]
        public void Equals_Different_Columns_False()
        {
            ColumnNameMatcher.Equals("Kkb_Id", "Kkb_Name", NameCaseMode.ToLower).Should().BeFalse();
            ColumnNameMatcher.Equals("user_id", "tenant_id", NameCaseMode.Keep).Should().BeFalse();
        }

        [Fact]
        public void Fingerprint_StripsUnderscore_And_Lower()
        {
            ColumnNameMatcher.Fingerprint("Kkb_Id").Should().Be("kkbid");
            ColumnNameMatcher.Fingerprint("kkb_id").Should().Be("kkbid");
        }
    }
}
