using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScheduledJobService.Data;
using ScheduledJobService.Models;
using ScheduledJobService.Models.Entities;

namespace ScheduledJobService.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class JobsController : ControllerBase
    {
        private readonly JobsDbContext _db;

        public JobsController(JobsDbContext db)
        {
            _db = db;
        }

        [HttpPost]
        public async Task<IActionResult> CreateJob([FromBody] CreateJobRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (request.ScheduleInSeconds <= 0)
                return BadRequest("Schedule must be greater than zero");
            try
            {
                var job = new Job
                {
                    Id = Guid.NewGuid(),
                    Name = request.Name,
                    Type = request.Type,
                    Payload = request.Payload,
                    Schedule = request.ScheduleInSeconds,
                    Status = JobStatus.Active,
                    NextRunTime = DateTime.UtcNow.AddSeconds(request.ScheduleInSeconds),
                    IsRunning = false,
                };

                _db.Jobs.Add(job);
                await _db.SaveChangesAsync();

                return Ok(new
                {
                    jobId = job.Id,
                    status = job.Status
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Internal server error");
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetJobs()
        {
            var jobsWithLastRun = await _db.Jobs
            .Select(job => new
            {
                job.Id,
                job.Name,
                job.Type,
                job.Schedule,
                Status = job.Status.ToString(),

                LastRun = _db.JobRuns
                    .Where(r => r.JobId == job.Id)
                    .OrderByDescending(r => r.EndTime)
                    .Select(r => new { r.EndTime, r.Result, r.ErrorMessage })
                    .FirstOrDefault()
            })
            .ToListAsync();

            var response = jobsWithLastRun.Select(j => new JobResponse
            {
                Id = j.Id,
                Name = j.Name,
                Type = j.Type,
                Schedule = j.Schedule,
                Status = j.Status,
                LastRunTime = j.LastRun != null ? j.LastRun.EndTime : null,
                LastRunStatus = j.LastRun != null ? (JobRunStatus?)j.LastRun.Result : null,
                LastErrorMessage = j.LastRun != null ? j.LastRun.ErrorMessage : null
            }).ToList();

            return Ok(response);
        }

        [HttpPost("{id}/pause")]
        public async Task<IActionResult> PauseJob(Guid id)
        {
            var job = await _db.Jobs.FindAsync(id);
            if (job == null)
                return NotFound();

            if (job.Status == JobStatus.Paused)
                return BadRequest("Job is already paused");

            job.Status = JobStatus.Paused;
            await _db.SaveChangesAsync();

            return Ok(new { jobId = job.Id, status = job.Status });
        }

        [HttpPost("{id}/resume")]
        public async Task<IActionResult> ResumeJob(Guid id)
        {
            var job = await _db.Jobs.FindAsync(id);
            if (job == null)
                return NotFound();

            if (job.Status != JobStatus.Paused)
                return BadRequest("Job is not paused");

            job.Status = JobStatus.Active;
            job.NextRunTime = DateTime.UtcNow.AddSeconds(job.Schedule);

            await _db.SaveChangesAsync();

            return Ok(new { jobId = job.Id, status = job.Status });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteJob(Guid id)
        {
            var job = await _db.Jobs.FindAsync(id);
            if (job == null)
                return NotFound();

            _db.Jobs.Remove(job);
            await _db.SaveChangesAsync();

            return NoContent();
        }

    }
}


