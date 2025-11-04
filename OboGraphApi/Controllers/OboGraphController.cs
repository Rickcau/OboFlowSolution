using System.Net.Http.Headers;
using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client;
using OboGraphApi.Models;
using OboGraphApi.Services;

namespace OboGraphApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OboGraphController : ControllerBase
    {
        private readonly JobManager _jobManager;
        private readonly ILogger<OboGraphController> _logger;

        public OboGraphController(
            JobManager jobManager,
            ILogger<OboGraphController> logger)
        {
            _jobManager = jobManager;
            _logger = logger;
        }

        [HttpGet("health")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult HealthCheck()
        {
            return Ok(new
            {
                Status = "Healthy",
                Service = "OboGraphApi2",
                Timestamp = DateTime.UtcNow
            });
        }

        [HttpPost("submit")]
        [AllowAnonymous]
        [Consumes(MediaTypeNames.Application.Json)]
        [ProducesResponseType(typeof(JobSubmitResponse), StatusCodes.Status202Accepted)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult SubmitJob([FromBody] SharePointRetrievalRequest request)
        {
            try
            {
                _logger.LogInformation("Received job submission request");

                // Get the bearer token from the incoming request
                var incomingToken = HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                
                if (string.IsNullOrEmpty(incomingToken))
                {
                    return BadRequest(new { Error = "Authorization token is required" });
                }

                // Extract user ID from token (simplified - in production, decode JWT)
                var userId = "user-" + Guid.NewGuid().ToString().Substring(0, 8);

                // Create and queue the job
                var job = _jobManager.CreateJob(request, userId, incomingToken);

                var response = new JobSubmitResponse
                {
                    JobId = job.JobId,
                    Status = job.Status.ToString(),
                    Message = "Job has been queued for processing",
                    SubmittedAt = job.SubmittedAt
                };

                _logger.LogInformation($"Job {job.JobId} submitted successfully");

                return AcceptedAtAction(
                    nameof(GetJobStatus), 
                    new { jobId = job.JobId }, 
                    response);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error submitting job: {ex.Message}");
                return StatusCode(500, new
                {
                    Error = "Failed to submit job",
                    Details = ex.Message
                });
            }
        }

        [HttpPost("submit-sync")]
        [AllowAnonymous]
        [Consumes(MediaTypeNames.Application.Json)]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> SubmitJobSync([FromBody] SharePointRetrievalRequest request)
        {
            try
            {
                 

                // Get the bearer token from the incoming request
                var incomingToken = HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                
                if (string.IsNullOrEmpty(incomingToken))
                {
                    return BadRequest(new { Error = "Authorization token is required" });
                }

                // Execute synchronously for easier debugging
                var result = await _jobManager.ExecuteSyncAsync(request, incomingToken);

                _logger.LogInformation("Synchronous request completed successfully");

                return Ok(new
                {
                    Success = true,
                    Message = "Data retrieved successfully",
                    Data = result,
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (MsalException msalEx)
            {
                _logger.LogError($"MSAL Error: {msalEx.Message}");
                return StatusCode(500, new
                {
                    Error = "Authentication error",
                    Details = msalEx.Message,
                    ErrorCode = msalEx.ErrorCode
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in synchronous submission: {ex.Message}");
                return StatusCode(500, new
                {
                    Error = "Failed to retrieve data",
                    Details = ex.Message
                });
            }
        }

        [HttpGet("status/{jobId}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(JobStatusResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult GetJobStatus(Guid jobId)
        {
            try
            {
                var job = _jobManager.GetJob(jobId);

                if (job == null)
                {
                    return NotFound(new { Error = $"Job {jobId} not found" });
                }

                var response = new JobStatusResponse
                {
                    JobId = job.JobId,
                    Status = job.Status.ToString(),
                    SubmittedAt = job.SubmittedAt,
                    CompletedAt = job.CompletedAt,
                    Result = job.Result,
                    Error = job.Error
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error retrieving job status: {ex.Message}");
                return StatusCode(500, new
                {
                    Error = "Failed to retrieve job status",
                    Details = ex.Message
                });
            }
        }

        [HttpPost("resume/{jobId}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult ResumeJob(Guid jobId)
        {
            try
            {
                _logger.LogInformation($"Received resume request for job {jobId}");

                // Get the fresh bearer token from the incoming request
                var freshToken = HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                
                if (string.IsNullOrEmpty(freshToken))
                {
                    return BadRequest(new { Error = "Authorization token is required" });
                }

                // Attempt to resume the job
                var success = _jobManager.ResumeJob(jobId, freshToken);

                if (!success)
                {
                    var job = _jobManager.GetJob(jobId);
                    if (job == null)
                    {
                        return NotFound(new { Error = $"Job {jobId} not found" });
                    }

                    return BadRequest(new 
                    { 
                        Error = "Job cannot be resumed",
                        Details = $"Job status is {job.Status}. Only Failed jobs with TokenExpired error can be resumed.",
                        CurrentStatus = job.Status.ToString(),
                        CurrentError = job.Error
                    });
                }

                _logger.LogInformation($"Job {jobId} resumed successfully");

                return Ok(new
                {
                    JobId = jobId,
                    Message = "Job has been resumed with fresh token",
                    Status = "Pending"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error resuming job: {ex.Message}");
                return StatusCode(500, new
                {
                    Error = "Failed to resume job",
                    Details = ex.Message
                });
            }
        }
    }
}
