using System.ComponentModel.DataAnnotations;

namespace worldcup_api.Models
{
    public class Poll
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        [Required]
        public string TeamId { get; set; } = string.Empty;
        public Team? Team { get; set; }

        public DateTime CastAt { get; set; } = DateTime.UtcNow;
    }
}
