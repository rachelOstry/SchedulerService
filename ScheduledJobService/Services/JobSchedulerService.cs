using Microsoft.EntityFrameworkCore;
using ScheduledJobService.Data;
using ScheduledJobService.Models;
using ScheduledJobService.Models.Entities;

namespace ScheduledJobService.Services
{
    public class JobSchedulerService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<JobSchedulerService> _logger;

        public JobSchedulerService(
            IServiceScopeFactory scopeFactory,
            ILogger<JobSchedulerService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("JobSchedulerService started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndRunDueJobs(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while running scheduler loop");
                }

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }

            _logger.LogInformation("JobSchedulerService stopped");
        }

        private async Task CheckAndRunDueJobs(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<JobsDbContext>();

            var now = DateTime.UtcNow;

            var dueJobs = await db.Jobs.Where(j =>
                                     j.Status == JobStatus.Active &&
                                     j.NextRunTime <= now).ToListAsync(stoppingToken);

            foreach (var job in dueJobs)
            {
                JobRun? jobRun = null;

                var claimUpdated = await db.Jobs
                    .Where(j => j.Id == job.Id && j.Status == JobStatus.Active && j.IsRunning == false)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(j => j.IsRunning, true)
                        .SetProperty(j => j.LockedAt, DateTime.UtcNow),
                        stoppingToken);

                if (claimUpdated == 0)
                {
                    continue;
                }

                var jobEntity = await db.Jobs.Where(j => j.Id == job.Id).FirstOrDefaultAsync(stoppingToken);
                if (jobEntity == null)
                {
                    continue;
                }

                jobRun = new JobRun
                {
                    Id = Guid.NewGuid(),
                    JobId = job.Id,
                    StartTime = DateTime.UtcNow
                };

                db.JobRuns.Add(jobRun);
                await db.SaveChangesAsync(stoppingToken);

                try
                {
                    await RunJobAsync(jobEntity, stoppingToken);
                    jobRun!.Result = JobRunStatus.Completed;
                }
                catch (Exception ex)
                {
                    jobRun!.Result = JobRunStatus.Failed;
                    jobRun.ErrorMessage = ex.Message;
                    _logger.LogWarning(ex, "Job {JobId} failed", job.Id);
                }
                finally
                {
                    jobRun!.EndTime = DateTime.UtcNow;
                    var nextRun = DateTime.UtcNow.AddSeconds(jobEntity.Schedule);

                    await db.Jobs
                        .Where(j => j.Id == job.Id)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(j => j.IsRunning, false)
                            .SetProperty(j => j.LockedAt, (DateTime?)null)
                            .SetProperty(j => j.NextRunTime, nextRun),
                            stoppingToken);

                    await db.SaveChangesAsync(stoppingToken);
                }
            }
        }

        private async Task RunJobAsync(Job job, CancellationToken ct)
        {
            _logger.LogInformation(
                "Running job {Id} type={Type} payload={Payload}",
                job.Id, job.Type, job.Payload);

            if (job.Payload?.Contains("\"fail\": true") == true)
                throw new Exception("Simulated failure");

            // Simulate work with timeout handling
            var delayTask = Task.Delay(5000, ct);
            var workTask = Task.Delay(500, ct);

            var completed = await Task.WhenAny(workTask, delayTask);
            if (completed == delayTask)
            {
                throw new TimeoutException("Job exceeded allowed execution time");
            }

            await workTask;
        }
    }
}
