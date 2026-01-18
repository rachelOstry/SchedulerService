namespace ScheduledJobService.Models
{
    public class JobResponse
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public int Schedule { get; set; }
        public string Status { get; set; } 
        public DateTime NextRunTime { get; set; }
        public bool IsRunning { get; set; }
        public DateTime? LastRunTime { get; set; }
        public JobRunStatus? LastRunStatus { get; set; }
        public string? LastErrorMessage { get; set; }
    }
}
