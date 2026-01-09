using PdfiumViewer;
using System.Drawing;
using System.Drawing.Imaging;

public class PdfThumbnailGenerator
{
    public string GenerateThumbnail(string pdfPath, string thumbnailsFolder)
    {
        if (!File.Exists(pdfPath))
            throw new FileNotFoundException("PDF fajl nije pronađen", pdfPath);

        if (!Directory.Exists(thumbnailsFolder))
            Directory.CreateDirectory(thumbnailsFolder);

        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(pdfPath);
        var thumbFileName = $"thumb_{fileNameWithoutExt}.jpg";
        var thumbPath = Path.Combine(thumbnailsFolder, thumbFileName);

        // ✅ Ovde koristiš eksplicitno PdfiumViewer.PdfDocument
        using (PdfiumViewer.PdfDocument document = PdfiumViewer.PdfDocument.Load(pdfPath))
        using (Image image = document.Render(0, 300, 300, true))
        {
            image.Save(thumbPath, ImageFormat.Jpeg);
        }

        return $"/katalozi/thumbnails/{thumbFileName}";
    }
}
