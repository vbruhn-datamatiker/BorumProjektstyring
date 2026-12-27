using BorumProjektstyring.Pages.Inputs;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class TaskInputTests
{
    [Fact]
    public void GoogleMapsUrl_BuildsEncodedSearchUrlFromAddressAndPostalCode()
    {
        var input = new TaskInput
        {
            Address = "Søndergade 12",
            PostalCode = "4000"
        };

        var expected = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString("Søndergade 12, 4000, Danmark")}";

        Assert.Equal(expected, input.GoogleMapsUrl);
    }

    [Fact]
    public void GoogleMapsUrl_ReturnsNullWhenAddressAndPostalCodeAreBlank()
    {
        var input = new TaskInput
        {
            Address = "   ",
            PostalCode = string.Empty
        };

        Assert.Null(input.GoogleMapsUrl);
    }

    [Fact]
    public void GoogleMapsUrl_DoesNotDuplicateCountryWhenAlreadyPresent()
    {
        var input = new TaskInput
        {
            Address = "Hovedgaden 5, Danmark",
            PostalCode = "4000"
        };

        var expected = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString("Hovedgaden 5, Danmark, 4000")}";

        Assert.Equal(expected, input.GoogleMapsUrl);
    }

    [Fact]
    public void GoogleMapsEmbedUrl_BuildsEncodedEmbedUrlFromAddressAndPostalCode()
    {
        var input = new TaskInput
        {
            Address = "Søndergade 12",
            PostalCode = "4000"
        };

        var expected = $"https://www.google.com/maps?q={Uri.EscapeDataString("Søndergade 12, 4000, Danmark")}&hl=da&output=embed";

        Assert.Equal(expected, input.GoogleMapsEmbedUrl);
    }

    [Fact]
    public void GoogleMapsEmbedUrl_ReturnsNullWhenAddressAndPostalCodeAreBlank()
    {
        var input = new TaskInput
        {
            Address = string.Empty,
            PostalCode = "  "
        };

        Assert.Null(input.GoogleMapsEmbedUrl);
    }
}

