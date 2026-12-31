using System.ComponentModel.DataAnnotations;
using JobsProviderApi.Mcp;
using JobsProviderApi.Models;
using JobsProviderApi.Services;
using JobsProviderApi.Services.Indeed;
using JobsProviderApi.Services.LinkedIn;
using JobsProviderApi.Services.Stepstone;
using JobsProviderApi.Tests.Fakes;

namespace JobsProviderApi.Tests.Mcp;

public class JobSearchToolValidationTests
{
    [Theory]
    [InlineData("", 0, JobSearchQueryDescriptions.CountryCodeValidationError)]
    [InlineData("DEU", 0, JobSearchQueryDescriptions.CountryCodeValidationError)]
    [InlineData("DE", JobSearchQueryDescriptions.SearchAliasesMaxCount + 1, JobSearchQueryDescriptions.SearchAliasesValidationError)]
    public async Task InvalidQuery_IsRejectedBeforeAnyProviderCall(string country, int aliasCount, string message)
    {
        var provider = new FakeJobsProvider([]);
        string[] aliases = Enumerable.Range(0, aliasCount).Select(i => $"alias{i}").ToArray();

        foreach (var search in Searches(provider))
        {
            var error = await Assert.ThrowsAsync<ValidationException>(() => search(country, aliases));
            Assert.Equal(message, error.Message);
        }

        Assert.Equal(0, provider.CallCount);
    }

    [Fact]
    public async Task AliasesAtLimit_ReachAllThreeProviders()
    {
        var provider = new FakeJobsProvider([]);
        string[] aliases = Enumerable.Range(0, JobSearchQueryDescriptions.SearchAliasesMaxCount)
            .Select(i => $"alias{i}").ToArray();

        foreach (var search in Searches(provider))
            await search("de", aliases);

        Assert.Equal(3, provider.CallCount);
    }

    private static IEnumerable<Func<string, string[], Task<ListResponse<Job>>>> Searches(FakeJobsProvider provider)
    {
        var filter = new JobSearchFilter();
        var cache = TestFusionCache.Create();
        var options = TestCachingOptions.Default();
        var indeed = new IndeedJobsService(provider, filter, cache, options);
        var linkedIn = new LinkedInJobsService(provider, filter, cache, options);
        var stepstone = new StepstoneJobsService(provider, filter, cache, options);

        yield return (country, aliases) => IndeedJobSearchTool.SearchIndeedJobsAsync(indeed, "dev", country, aliases);
        yield return (country, aliases) => LinkedInJobSearchTool.SearchLinkedInJobsAsync(linkedIn, "dev", country, aliases);
        yield return (country, aliases) => StepstoneJobSearchTool.SearchStepstoneJobsAsync(stepstone, "dev", country, aliases);
    }
}
