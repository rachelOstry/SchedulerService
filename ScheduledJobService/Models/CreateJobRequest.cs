using System.ComponentModel.DataAnnotations;

namespace ScheduledJobService.Models
{
    public class CreateJobRequest
    {
        [Required]
        [MinLength(1)]
        public string Name { get; set; }

        [Required]
        [MinLength(1)]
        public string Type { get; set; }

        public string Payload { get; set; }

        [Range(1, int.MaxValue)]
        public int ScheduleInSeconds { get; set; }
    }
}
