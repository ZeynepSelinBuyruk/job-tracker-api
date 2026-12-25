using System.Net;
using System.Net.Http.Json;
using JobTracker.Api.Applications;
using JobTracker.Api.Domain;

namespace JobTracker.Api.Tests;

public class ApplicationTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Created_application_can_be_read_back()
    {
        var client = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/applications", new
        {
            company = "  Acme ",
            position = "Intern",
            type = "Internship",
            appliedOn = "2026-03-10",
            postingUrl = "https://example.com/jobs/1"
        }, Ct);
        var fetched = await client.GetAsync<ApplicationResponse>(response.Headers.Location!.ToString());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Acme", fetched.Company);
        Assert.Equal(ApplicationType.Internship, fetched.Type);
        Assert.Equal(ApplicationStatus.Applied, fetched.Status);
        Assert.Equal(new DateOnly(2026, 3, 10), fetched.AppliedOn);
    }

    [Theory]
    [InlineData("""{"position":"Dev","type":"Job","appliedOn":"2026-03-10"}""")]
    [InlineData("""{"company":" ","position":"Dev","type":"Job","appliedOn":"2026-03-10"}""")]
    [InlineData("""{"company":"Acme","position":"Dev","type":"Hobby","appliedOn":"2026-03-10"}""")]
    [InlineData("""{"company":"Acme","position":"Dev","type":"Job","appliedOn":"2026-02-30"}""")]
    [InlineData("""{"company":"Acme","position":"Dev","type":"Job","appliedOn":"2026-03-10","postingUrl":"javascript:alert(1)"}""")]
    public async Task Create_rejects_invalid_input(string json)
    {
        var client = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsync(
            "/api/applications", new StringContent(json, null, "application/json"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_changes_details_but_not_status()
    {
        var client = await factory.CreateSignedInClientAsync();
        var application = await client.AddApplicationAsync(status: "Interview");

        var response = await client.PutAsJsonAsync($"/api/applications/{application.Id}", new
        {
            company = "Globex",
            position = "Developer",
            type = "Job",
            appliedOn = "2026-04-01",
            status = "Offer"
        }, Ct);
        var updated = await response.ReadAsync<ApplicationResponse>();

        Assert.Equal("Globex", updated.Company);
        Assert.Equal(ApplicationStatus.Interview, updated.Status);
    }

    [Fact]
    public async Task Status_changes_are_recorded_in_order_without_duplicates()
    {
        var client = await factory.CreateSignedInClientAsync();
        var application = await client.AddApplicationAsync();

        foreach (var status in new[] { "Interview", "Interview", "Offer" })
        {
            var response = await client.PatchAsJsonAsync(
                $"/api/applications/{application.Id}/status", new { status }, Ct);
            response.EnsureSuccessStatusCode();
        }

        var history = await client.GetAsync<List<StatusChangeResponse>>(
            $"/api/applications/{application.Id}/history");

        Assert.Equal(
            [ApplicationStatus.Applied, ApplicationStatus.Interview, ApplicationStatus.Offer],
            history.Select(h => h.Status));
    }

    [Fact]
    public async Task Deleted_application_is_gone()
    {
        var client = await factory.CreateSignedInClientAsync();
        var application = await client.AddApplicationAsync();

        var delete = await client.DeleteAsync($"/api/applications/{application.Id}", Ct);
        var get = await client.GetAsync($"/api/applications/{application.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Other_users_applications_look_like_they_do_not_exist()
    {
        var owner = await factory.CreateSignedInClientAsync();
        var stranger = await factory.CreateSignedInClientAsync();
        var application = await owner.AddApplicationAsync();
        var url = $"/api/applications/{application.Id}";
        var details = new { company = "Hacked", position = "x", type = "Job", appliedOn = "2026-01-01" };

        HttpResponseMessage[] attempts =
        [
            await stranger.GetAsync(url, Ct),
            await stranger.GetAsync($"{url}/history", Ct),
            await stranger.PutAsJsonAsync(url, details, Ct),
            await stranger.PatchAsJsonAsync($"{url}/status", new { status = "Rejected" }, Ct),
            await stranger.DeleteAsync(url, Ct)
        ];
        var strangersList = await stranger.GetAsync<PagedResponse<ApplicationResponse>>("/api/applications");

        Assert.All(attempts, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Empty(strangersList.Items);
        Assert.Equal("Acme", (await owner.GetAsync<ApplicationResponse>(url)).Company);
    }

    [Theory]
    [InlineData("", "Umbrella,100% Remote,Globex")]
    [InlineData("?status=Interview", "Globex")]
    [InlineData("?type=Internship", "Umbrella")]
    [InlineData("?search=GLOB", "Globex")]
    [InlineData("?search=data", "Umbrella")]
    [InlineData("?search=%25", "100% Remote")]
    [InlineData("?appliedFrom=2026-02-01&appliedTo=2026-02-28", "100% Remote")]
    [InlineData("?type=Job&status=Applied", "100% Remote")]
    [InlineData("?sort=Oldest", "Globex,100% Remote,Umbrella")]
    [InlineData("?sort=Oldest&page=2&pageSize=2", "Umbrella")]
    public async Task List_filters_sorts_and_pages(string queryString, string expectedCompanies)
    {
        var client = await factory.CreateSignedInClientAsync();
        await client.AddApplicationAsync("Globex", appliedOn: "2026-01-15", status: "Interview");
        await client.AddApplicationAsync("100% Remote", appliedOn: "2026-02-15");
        await client.AddApplicationAsync("Umbrella", "Data Intern", "Internship", "2026-03-15");

        var page = await client.GetAsync<PagedResponse<ApplicationResponse>>($"/api/applications{queryString}");

        Assert.Equal(expectedCompanies, string.Join(',', page.Items.Select(a => a.Company)));
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=101")]
    [InlineData("?status=Unknown")]
    public async Task List_rejects_invalid_queries(string queryString)
    {
        var client = await factory.CreateSignedInClientAsync();

        var response = await client.GetAsync($"/api/applications{queryString}", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
