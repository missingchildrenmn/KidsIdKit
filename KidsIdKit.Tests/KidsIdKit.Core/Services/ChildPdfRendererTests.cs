using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Annot;
using iText.Kernel.Pdf.Canvas.Parser;
using KidsIdKit.Core.Data;
using KidsIdKit.Core.Services;
using Xunit;

namespace KidsIdKit.Tests.KidsIdKit.Core.Services;

public class ChildPdfRendererTests
{
    private readonly ChildPdfRenderer _renderer = new();

    private static Child CreateChild(params SocialMediaAccount[] socialMediaAccounts)
    {
        var child = new Child();
        child.ChildDetails.GivenName = "Pat";
        child.ChildDetails.FamilyName = "Sample";
        child.SocialMediaAccounts.AddRange(socialMediaAccounts);
        return child;
    }

    private static void AssertIsPdf(byte[] result)
    {
        Assert.NotNull(result);
        Assert.True(result.Length > 0, "Expected a non-empty PDF document.");
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(result, 0, 5));
    }

    [Fact]
    public void RenderChildToPdf_WhenChildIsNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _renderer.RenderChildToPdf(null!));
    }

    [Fact]
    public void RenderChildToPdf_WithFilledBrandLogo_PaintsGlyphFill()
    {
        // Filled brand logos (e.g., Facebook) declare no fill on their paths and
        // inherit it from the <svg> root. iText's SVG converter does not
        // propagate that inherited fill, so without an explicit fill the glyph
        // renders invisibly on the brand tile. Assert the glyph is painted with a
        // white fill (1 1 1 rg) followed by a fill operator.
        var child = CreateChild(
            new SocialMediaAccount { Platform = "Facebook", UserName = "pat.fb", Password = "pw" });

        var result = _renderer.RenderChildToPdf(child);

        var streams = GetXObjectContentStreams(result);
        Assert.Contains(streams, s =>
            s.Contains("1 1 1 rg") &&
            (s.Contains("\nf\n") || s.Contains("\nf*\n") || s.TrimEnd().EndsWith("f") || s.TrimEnd().EndsWith("f*")));
    }

    [Fact]
    public void RenderChildToPdf_WithDistinguishingFeatureLocation_IncludesLocation()
    {
        var child = CreateChild();
        child.DistinguishingFeatures.Add(new DistinguishingFeature
        {
            Description = "Birthmark",
            BodyLocation = "Front right thigh"
        });

        var result = _renderer.RenderChildToPdf(child);
        using var pdf = new PdfDocument(new PdfReader(new MemoryStream(result)));
        var extractedText = new StringBuilder();
        for (var pageNumber = 1; pageNumber <= pdf.GetNumberOfPages(); pageNumber++)
        {
            extractedText.Append(PdfTextExtractor.GetTextFromPage(pdf.GetPage(pageNumber))).Append(' ');
        }
        var pageText = string.Join(" ", extractedText.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        Assert.Contains("Front right thigh", pageText);
        Assert.Contains("Front view", pageText);
    }

    [Theory]
    [InlineData("Front")]
    [InlineData("Back")]
    [InlineData("Right side")]
    [InlineData("Left side")]
    public void RenderChildToPdf_WithFreeformBodyLocation_IncludesViewAndCoordinates(string view)
    {
        var child = CreateChild();
        child.DistinguishingFeatures.Add(new DistinguishingFeature
        {
            Description = "Birthmark",
            BodyLocationView = view,
            BodyLocationX = 0.45,
            BodyLocationY = 0.62
        });

        var result = _renderer.RenderChildToPdf(child);
        using var pdf = new PdfDocument(new PdfReader(new MemoryStream(result)));
        var extractedText = new StringBuilder();
        for (var pageNumber = 1; pageNumber <= pdf.GetNumberOfPages(); pageNumber++)
        {
            extractedText.Append(PdfTextExtractor.GetTextFromPage(pdf.GetPage(pageNumber))).Append(' ');
        }
        var pageText = string.Join(" ", extractedText.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        Assert.Contains($"{view} view", pageText);
        Assert.Contains("45", pageText);
        Assert.Contains("across", pageText);
        Assert.Contains("62", pageText);
        Assert.Contains("down", pageText);
        var streams = GetXObjectContentStreams(result);
        Assert.Contains(streams, stream => stream.Contains("0.87451 0.51373 0.09804 rg"));
    }

    [Fact]
    public void RenderChildToPdf_WithBrandedPlatforms_RendersBadgesWithoutError()
    {
        // Covers each branch of the brand badge rendering: a solid brand color
        // (Facebook), the CSS gradient approximation (Instagram), a dark glyph on
        // a light tile (Snapchat) and an outline glyph promoted from CSS classes
        // (Threads).
        var child = CreateChild(
            new SocialMediaAccount { Platform = "Facebook", UserName = "pat.fb", Password = "pw1" },
            new SocialMediaAccount { Platform = "Instagram", UserName = "pat.ig", Password = "pw2" },
            new SocialMediaAccount { Platform = "Snapchat", UserName = "pat.snap", Password = "pw3" },
            new SocialMediaAccount { Platform = "Threads", UserName = "pat.th", Password = "pw4" });

        var result = _renderer.RenderChildToPdf(child);

        AssertIsPdf(result);
    }

    [Fact]
    public void RenderChildToPdf_WithFreeTextPlatform_ProducesPdf()
    {
        // Unrecognized platforms have no brand icon and must still render.
        var child = CreateChild(
            new SocialMediaAccount { Platform = "MySpace", UserName = "pat.ms", Password = "pw" });

        var result = _renderer.RenderChildToPdf(child);

        AssertIsPdf(result);
    }

    [Fact]
    public void RenderChildToPdf_WithBrandedPlatform_LinksIconAndNameToProfile()
    {
        // The badge, the platform name, and the "Launch" button should all be
        // hyperlinks to the child's profile, built from the platform name and
        // username.
        var child = CreateChild(
            new SocialMediaAccount { Platform = "Facebook", UserName = "pat.fb", Password = "pw" });

        var result = _renderer.RenderChildToPdf(child);

        var uris = GetLinkUris(result);
        Assert.Contains("https://www.facebook.com/pat.fb", uris);
        Assert.Equal(3, uris.FindAll(u => u == "https://www.facebook.com/pat.fb").Count);
    }

    [Fact]
    public void RenderChildToPdf_WithFreeTextPlatform_HasNoProfileLink()
    {
        // A free-text platform has no badge, so there is nothing to link.
        var child = CreateChild(
            new SocialMediaAccount { Platform = "MySpace", UserName = "pat.ms", Password = "pw" });

        var result = _renderer.RenderChildToPdf(child);

        Assert.Empty(GetLinkUris(result));
    }

    private static List<string> GetLinkUris(byte[] pdfBytes)
    {
        var uris = new List<string>();
        using var reader = new PdfReader(new MemoryStream(pdfBytes));
        using var pdf = new PdfDocument(reader);
        for (var pageNumber = 1; pageNumber <= pdf.GetNumberOfPages(); pageNumber++)
        {
            foreach (var annotation in pdf.GetPage(pageNumber).GetAnnotations())
            {
                if (annotation is PdfLinkAnnotation link &&
                    link.GetAction() is { } action &&
                    action.GetAsString(PdfName.URI) is { } uri)
                {
                    uris.Add(uri.GetValue());
                }
            }
        }

        return uris;
    }

    // Collects the decoded content of every form XObject on every page,
    // recursing into nested XObjects, so tests can assert on the drawing
    // operators emitted for a brand glyph.
    private static List<string> GetXObjectContentStreams(byte[] pdfBytes)
    {
        var streams = new List<string>();
        using var reader = new PdfReader(new MemoryStream(pdfBytes));
        using var pdf = new PdfDocument(reader);
        for (var pageNumber = 1; pageNumber <= pdf.GetNumberOfPages(); pageNumber++)
        {
            var xobjects = pdf.GetPage(pageNumber).GetResources().GetResource(PdfName.XObject);
            if (xobjects == null)
            {
                continue;
            }

            foreach (var key in xobjects.KeySet())
            {
                CollectXObjectContent(xobjects.GetAsStream(key), streams);
            }
        }

        return streams;
    }

    private static void CollectXObjectContent(PdfStream? stream, List<string> streams)
    {
        if (stream == null)
        {
            return;
        }

        var bytes = stream.GetBytes();
        if (bytes != null)
        {
            streams.Add(Encoding.ASCII.GetString(bytes));
        }

        var nested = stream.GetAsDictionary(PdfName.Resources)?.GetAsDictionary(PdfName.XObject);
        if (nested != null)
        {
            foreach (var key in nested.KeySet())
            {
                CollectXObjectContent(nested.GetAsStream(key), streams);
            }
        }
    }
}
