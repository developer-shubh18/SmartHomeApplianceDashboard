using System.ComponentModel.DataAnnotations;

namespace ApplianceDashboard.Models;

public class Appliance
{
    public int Id { get; set; }

    [Required] public string Name { get; set; } = string.Empty;
    [Required] public string Room { get; set; } = string.Empty;
    public bool IsOn { get; set; }
    [Range(1, 10000)] public int PowerWatts { get; set; }
}
