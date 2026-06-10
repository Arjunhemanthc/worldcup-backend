using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using worldcup_api.Data;
using worldcup_api.Models;

namespace worldcup_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("reveal")]
        public async Task<IActionResult> RevealResults([FromBody] RevealDto dto)
        {
            // First, clear any existing winners
            var currentWinners = await _context.Teams.Where(t => t.IsWinner).ToListAsync();
            foreach (var winner in currentWinners)
            {
                winner.IsWinner = false;
            }

            // Set the new winner
            var winningTeam = await _context.Teams.FindAsync(dto.WinningTeamId);
            if (winningTeam == null) return NotFound(new { message = "Team not found." });

            winningTeam.IsWinner = true;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Results have been revealed.", winningTeam });
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var totalUsers = await _context.Users.CountAsync(u => u.Role == "user");
            var voted = await _context.Polls.Select(p => p.UserId).Distinct().CountAsync();
            var notVoted = totalUsers - voted;

            var voteGroups = await _context.Polls
                .GroupBy(p => p.TeamId)
                .Select(g => new { TeamId = g.Key, Count = g.Count() })
                .OrderByDescending(g => g.Count)
                .ToListAsync();

            var topTeamGroup = voteGroups.FirstOrDefault();
            Team? topTeam = null;
            if (topTeamGroup != null)
            {
                topTeam = await _context.Teams.FindAsync(topTeamGroup.TeamId);
            }

            var totalVotes = await _context.Polls.CountAsync();
            var breakdown = new List<object>();
            foreach (var group in voteGroups)
            {
                var team = await _context.Teams.FindAsync(group.TeamId);
                var percentage = totalVotes > 0 ? (int)Math.Round((double)group.Count / totalVotes * 100) : 0;
                breakdown.Add(new { team, votes = group.Count, percentage });
            }

            var recentVotes = await _context.Polls
                .Include(p => p.User)
                .Include(p => p.Team)
                .OrderByDescending(p => p.CastAt)
                .Take(20)
                .Select(p => new { user = p.User!.Email, team = p.Team, votedAt = p.CastAt })
                .ToListAsync();

            return Ok(new
            {
                totalUsers,
                voted,
                notVoted,
                topTeam,
                votesByTeam = breakdown,
                recentVotes
            });
        }
    }

    public class RevealDto
    {
        public string WinningTeamId { get; set; } = string.Empty;
    }
}
