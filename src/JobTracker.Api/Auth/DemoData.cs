using JobTracker.Api.Domain;
using static JobTracker.Api.Domain.ApplicationStatus;
using static JobTracker.Api.Domain.ApplicationType;

namespace JobTracker.Api.Auth;

/// <summary>Made-up applications for the demo, dated relative to today so they never look old.</summary>
public static class DemoData
{
    private static readonly Sample[] Samples =
    [
        new("Mavi Yazılım", "Backend Developer Intern", Internship, "İstanbul", 5, [Applied]),
        new("Northlight Labs", "Junior .NET Developer", Job, "Remote", 14, [Applied, Interview]),
        new("Kuzey Teknoloji", "Full Stack Developer", Job, "Ankara", 20, [Applied]),
        new("Papertrail Studio", "Software Engineer Intern", Internship, "İzmir", 29, [Applied, Interview, Offer],
            "Second interview went well. They use C# and PostgreSQL. Reply to the offer by Friday."),
        new("Orchard Analytics", "Data Engineer", Job, "Berlin", 37, [Applied, Interview, Rejected]),
        new("Deniz Bilişim", "Backend Developer", Job, "İstanbul", 48, [Applied, Rejected]),
        new("Lumen Health", "Junior Software Engineer", Job, "Remote", 63, [Applied]),
        new("Atlas Mobility", "React Developer Intern", Internship, "Bursa", 76, [Applied, Rejected]),
        new("Fern & Co", "Web Developer", Job, "İstanbul", 97, [Applied])
    ];

    public static IEnumerable<JobApplication> CreateApplications(Guid userId, DateTimeOffset now) =>
        Samples.Select(sample =>
        {
            var appliedAt = now.AddDays(-sample.DaysAgo);
            var application = new JobApplication
            {
                UserId = userId,
                Company = sample.Company,
                Position = sample.Position,
                Type = sample.Type,
                Location = sample.Location,
                Notes = sample.Notes,
                AppliedOn = DateOnly.FromDateTime(appliedAt.UtcDateTime),
                CreatedAt = appliedAt
            };

            // Spread the steps evenly between the day of applying and today.
            for (var step = 0; step < sample.Statuses.Length; step++)
            {
                var changedAt = appliedAt.AddDays((double)sample.DaysAgo * step / sample.Statuses.Length);
                application.ChangeStatus(sample.Statuses[step], changedAt);
            }

            return application;
        });

    private record Sample(
        string Company,
        string Position,
        ApplicationType Type,
        string Location,
        int DaysAgo,
        ApplicationStatus[] Statuses,
        string? Notes = null);
}
