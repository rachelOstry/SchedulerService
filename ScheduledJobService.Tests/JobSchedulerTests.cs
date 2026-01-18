using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using ScheduledJobService.Data;
using ScheduledJobService.Models;
using ScheduledJobService.Models.Entities;

namespace ScheduledJobService.Tests
{
    public class JobSchedulerTests
    {
        [Fact]
        public void JobsDueTests()
        {
            var now = DateTime.UtcNow;
            var jobs = new List<Job>
        {
            new Job { Id = Guid.NewGuid(), Status = JobStatus.Active, NextRunTime = now.AddMinutes(-1) },
            new Job { Id = Guid.NewGuid(), Status = JobStatus.Active, NextRunTime = now.AddMinutes(10) },
            new Job { Id = Guid.NewGuid(), Status = JobStatus.Completed, NextRunTime = now.AddMinutes(-1) }
        };

            var dueJobs = jobs
                .Where(j => j.Status == JobStatus.Active && j.NextRunTime <= now)
                .ToList();

            Assert.Single(dueJobs); 
            Assert.Equal(JobStatus.Active, dueJobs.First().Status);
            Assert.True(dueJobs.First().NextRunTime <= now);
        }

        [Fact]
        public async Task LockingTest()
        {
            using var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();

            var options = new DbContextOptionsBuilder<JobsDbContext>()
                .UseSqlite(connection)
                .Options;

            Guid jobId;
            using (var init = new JobsDbContext(options))
            {
                init.Database.EnsureCreated();
                var job = new Job
                {
                    Id = Guid.NewGuid(),
                    Status = JobStatus.Active,
                    IsRunning = false,
                    Name = "email",
                    Type = "Send",
                    Payload = "",
                    NextRunTime = DateTime.UtcNow
                };
                init.Jobs.Add(job);
                await init.SaveChangesAsync();
                jobId = job.Id;
            }

            async Task<int> TryClaimAsync()
            {
                using var ctx = new JobsDbContext(options);
                var affected = await ctx.Jobs
                    .Where(j => j.Id == jobId && j.IsRunning == false)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(j => j.IsRunning, true)
                        .SetProperty(j => j.LockedAt, DateTime.UtcNow));
                return affected;
            }

            var t1 = TryClaimAsync();
            var t2 = TryClaimAsync();

            var results = await Task.WhenAll(t1, t2);

            Assert.Equal(1, results.Count(r => r == 1));

            connection.Close();
        }

    }
}
