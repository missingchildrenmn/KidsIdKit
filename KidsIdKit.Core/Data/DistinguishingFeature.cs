using System.ComponentModel.DataAnnotations;

namespace KidsIdKit.Core.Data;

public class DistinguishingFeature
{
    public int Id { get; set; }
    
    [Required]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "Body location")]
    public string? BodyLocation { get; set; }

    public string? BodyLocationView { get; set; }

    public double? BodyLocationX { get; set; }

    public double? BodyLocationY { get; set; }

    public string? GetBodyLocationDisplay()
    {
        if (!string.IsNullOrWhiteSpace(BodyLocationView) &&
            BodyLocationX is double x && double.IsFinite(x) &&
            BodyLocationY is double y && double.IsFinite(y))
        {
            return $"{BodyLocationView} view ({Math.Clamp(x, 0d, 1d):P0} across, {Math.Clamp(y, 0d, 1d):P0} down)";
        }

        return BodyLocation;
    }

    [Display(Name = "Photo")]
    public Photo Photo { get; set; } = new();
}
