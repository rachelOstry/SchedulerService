namespace ScheduledJobService.Models.Entities
{
    public class JobRun
    {
        public Guid Id { get; set; }

        public Guid JobId { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }

        public JobRunStatus Result { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
