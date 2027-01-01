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

    public string? GetBodyLocationViewDisplay()
    {
        if (!string.IsNullOrWhiteSpace(BodyLocationView))
        {
            return $"{BodyLocationView} view";
        }

        var legacyLocation = BodyLocation?.Trim();
        if (string.IsNullOrWhiteSpace(legacyLocation))
        {
            return null;
        }

        if (legacyLocation.StartsWith("Front", StringComparison.OrdinalIgnoreCase))
        {
            return "Front view";
        }

        if (legacyLocation.StartsWith("Back", StringComparison.OrdinalIgnoreCase) ||
            legacyLocation.Equals("Upper back", StringComparison.OrdinalIgnoreCase) ||
            legacyLocation.Equals("Lower back", StringComparison.OrdinalIgnoreCase))
        {
            return "Back view";
        }

        if (legacyLocation.StartsWith("Left", StringComparison.OrdinalIgnoreCase))
        {
            return "Left side view";
        }

        if (legacyLocation.StartsWith("Right", StringComparison.OrdinalIgnoreCase))
        {
            return "Right side view";
        }

        return null;
    }

    public string? GetBodyLocationDisplay()
    {
        if (BodyLocationX is double x && double.IsFinite(x) &&
            BodyLocationY is double y && double.IsFinite(y))
        {
            return $"{Math.Clamp(x, 0d, 1d):P0} across, {Math.Clamp(y, 0d, 1d):P0} down";
        }

        return BodyLocation;
    }

    public string? GetBodyLocationSummary()
    {
        var location = GetBodyLocationDisplay();
        var view = GetBodyLocationViewDisplay();
        if (string.IsNullOrWhiteSpace(location))
        {
            return view;
        }

        return string.IsNullOrWhiteSpace(view) ? location : $"{view}: {location}";
    }

    [Display(Name = "Photo")]
    public Photo Photo { get; set; } = new();
}
