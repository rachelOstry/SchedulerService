using Microsoft.EntityFrameworkCore;
using ScheduledJobService.Models.Entities;
using System;

namespace ScheduledJobService.Data
{
    public class JobsDbContext: DbContext
    {
        public JobsDbContext(DbContextOptions<JobsDbContext> options)
        : base(options)
        {
        }

        public DbSet<Job> Jobs { get; set; }
        public DbSet<JobRun> JobRuns { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Job>()
                .HasIndex(j => new { j.Status, j.NextRunTime });

            modelBuilder.Entity<JobRun>()
                .HasIndex(r => new { r.JobId, r.EndTime });

        }
    }
}
