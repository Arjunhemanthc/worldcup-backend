using System.ComponentModel.DataAnnotations;

namespace worldcup_api.Models
{
    public class Team
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string Code { get; set; } = string.Empty;

        [Required]
        public string Name { get; set; } = string.Empty;

        public string Group { get; set; } = "Group A";

        public string Status { get; set; } = "Active"; // "Active" or "Inactive"
        
        public bool IsWinner { get; set; } = false;
    }
}
