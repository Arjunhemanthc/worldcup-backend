using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using worldcup_api.Data;
using worldcup_api.Models;

namespace worldcup_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PollsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PollsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> Vote([FromBody] PollDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            // Check if user already voted
            if (await _context.Polls.AnyAsync(p => p.UserId == userId))
            {
                return BadRequest(new { message = "User has already voted. Only one vote allowed." });
            }

            var poll = new Poll
            {
                UserId = userId,
                TeamId = dto.TeamId,
                CastAt = DateTime.UtcNow
            };

            _context.Polls.Add(poll);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Vote recorded successfully.", poll });
        }

        [HttpGet("my-poll")]
        public async Task<IActionResult> GetMyPoll()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            var poll = await _context.Polls.Include(p => p.Team).FirstOrDefaultAsync(p => p.UserId == userId);
            return Ok(poll); // Returns null if not voted, frontend handles this
        }

        [HttpGet("result")]
        public async Task<IActionResult> GetResult()
        {
            var winner = await _context.Teams.FirstOrDefaultAsync(t => t.IsWinner);
            var totalVotes = await _context.Polls.CountAsync();
            
            if (winner == null)
            {
                return Ok(new { isRevealed = false, totalVotes, message = "Results are not revealed yet." });
            }

            // Calculate breakdown
            var voteGroups = await _context.Polls
                .GroupBy(p => p.TeamId)
                .Select(g => new { TeamId = g.Key, Count = g.Count() })
                .ToListAsync();

            var breakdown = new List<object>();
            foreach (var group in voteGroups.OrderByDescending(g => g.Count).Take(4))
            {
                var team = await _context.Teams.FindAsync(group.TeamId);
                var percentage = totalVotes > 0 ? (int)Math.Round((double)group.Count / totalVotes * 100) : 0;
                breakdown.Add(new { team, votes = group.Count, percentage });
            }

            // Others
            var top4Ids = voteGroups.OrderByDescending(g => g.Count).Take(4).Select(g => g.TeamId).ToList();
            var othersCount = voteGroups.Where(g => !top4Ids.Contains(g.TeamId)).Sum(g => g.Count);
            if (othersCount > 0)
            {
                var percentage = totalVotes > 0 ? (int)Math.Round((double)othersCount / totalVotes * 100) : 0;
                breakdown.Add(new { team = new { code = "🏴", name = "Others" }, votes = othersCount, percentage });
            }

            return Ok(new
            {
                isRevealed = true,
                winner,
                voteBreakdown = breakdown
            });
        }

        [HttpPost("reset")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> ResetPoll()
        {
            // 1. Delete all poll records
            var allPolls = await _context.Polls.ToListAsync();
            _context.Polls.RemoveRange(allPolls);

            // 2. Reset IsWinner flag on any winning teams
            var winningTeams = await _context.Teams.Where(t => t.IsWinner).ToListAsync();
            foreach (var team in winningTeams)
            {
                team.IsWinner = false;
                _context.Entry(team).State = EntityState.Modified;
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "Polls reset successfully." });
        }
    }

    public class PollDto
    {
        public string TeamId { get; set; } = string.Empty;
    }
}
