using System.ComponentModel.DataAnnotations;

namespace ScheduledJobService.Models.Entities
{
    public class Job
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string Payload { get; set; }
        public int Schedule { get; set; }
        public DateTime NextRunTime { get; set; }
        public JobStatus Status { get; set; }
        public bool IsRunning { get; set; }
        public DateTime? LockedAt { get; set; }

    }
}
