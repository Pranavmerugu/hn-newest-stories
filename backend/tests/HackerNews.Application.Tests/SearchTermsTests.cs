using HackerNews.Application.Stories.Search;

namespace HackerNews.Application.Tests;

public class SearchTermsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Parse_Blank_IsEmpty(string? query) =>
        SearchTerms.Parse(query).IsEmpty.Should().BeTrue();

    [Fact]
    public void Parse_SplitsOnAnyWhitespace_AndDropsDuplicates() =>
        SearchTerms.Parse("  rust\tDB  rust ").Words.Should().Equal("rust", "DB");

    [Theory]
    [InlineData("Rust embedded database", "rust database", true)]   // any order
    [InlineData("Rust embedded database", "DATAB", true)]           // partial word, any case
    [InlineData("Rust embedded database", "Rust embedded database", true)] // exact title
    [InlineData("Rust embedded database", "rust python", false)]    // every word must match
    [InlineData("C++ tips", "c++", true)]                            // symbols are literal, not syntax
    [InlineData("Say \"hi\" now", "\"hi\"", true)]
    public void IsMatch(string title, string query, bool expected) =>
        SearchTerms.Parse(query).IsMatch(title).Should().Be(expected);
}
