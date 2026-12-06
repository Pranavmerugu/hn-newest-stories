using HackerNews.Application.Abstractions;
using HackerNews.Application.Stories.GetAuthors;
using HackerNews.Domain;

namespace HackerNews.Application.Tests;

public class GetAuthorsHandlerTests
{
    private readonly INewestStoriesSource _source = Substitute.For<INewestStoriesSource>();

    private Task<IReadOnlyList<string>> Handle(params Story[] stories)
    {
        _source.GetNewestAsync(Arg.Any<CancellationToken>()).Returns(stories);
        return new GetAuthorsHandler(_source).HandleAsync(new GetAuthorsQuery(), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ReturnsDistinctAuthorsSortedIgnoringCase()
    {
        var authors = await Handle(
            TestStories.Make(1, author: "zed"),
            TestStories.Make(2, author: "Alice"),
            TestStories.Make(3, author: "bob"),
            TestStories.Make(4, author: "alice"),
            TestStories.Make(5, author: "zed"));

        authors.Should().Equal("Alice", "bob", "zed");
    }

    [Fact]
    public async Task NoStories_ReturnsEmptyList() =>
        (await Handle()).Should().BeEmpty();
}
