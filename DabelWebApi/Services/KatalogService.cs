//using Docnet.Core;
//using Docnet.Core.Models;
//using Microsoft.AspNetCore.Http;
//using PdfSharp.Pdf.IO;
//using System;
//using System.Drawing;
//using System.Drawing.Imaging;
//using System.IO;
//using System.Threading.Tasks;

//namespace DabelWebApi.Services
//{
//    public interface IKatalogService
//    {
//        Task<(string PdfPath, string ThumbnailPath)> SaveKatalogAsync(IFormFile katalogFile);
//    }

//    public class KatalogService : IKatalogService
//    {
//        private readonly string _baseFolder;

//        public KatalogService()
//        {
//            _baseFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "katalozi");
//            if (!Directory.Exists(_baseFolder))
//                Directory.CreateDirectory(_baseFolder);
//        }

//        public class SimpleImageBytesConverter : Docnet.Core.Converters.IImageBytesConverter
//        {
//            public void Convert(byte[] src, byte[] dest) => Array.Copy(src, dest, src.Length);
//            public void Convert(byte[] bytes) { }
//        }

//        public async Task<(string PdfPath, string ThumbnailPath)> SaveKatalogAsync(IFormFile katalogFile)
//        {
//            if (katalogFile == null || katalogFile.ContentType != "application/pdf")
//                throw new ArgumentException("Dozvoljen je samo PDF fajl.");

//            var guid = Guid.NewGuid().ToString();
//            var katalogFolderPath = Path.Combine(_baseFolder, guid);
//            Directory.CreateDirectory(katalogFolderPath);

//            var originalFileName = Path.GetFileName(katalogFile.FileName); 
//            var sanitizedFileName = originalFileName.Replace(" ", "_"); // Svaki razmak se pretvara u podvlaku

//            var pdfFileName = sanitizedFileName;
//            var pdfFullPath = Path.Combine(katalogFolderPath, pdfFileName);
//            var relativePdfPath = $"/katalozi/{guid}/{pdfFileName}";

//            byte[] pdfBytes;
//            using (var ms = new MemoryStream())
//            {
//                await katalogFile.CopyToAsync(ms);
//                pdfBytes = ms.ToArray();
//                await File.WriteAllBytesAsync(pdfFullPath, pdfBytes);
//            }

//            var thumbnailFileName = "thumbnail.jpg";
//            var thumbnailFullPath = Path.Combine(katalogFolderPath, thumbnailFileName);
//            var relativeThumbnailPath = $"/katalozi/{guid}/{thumbnailFileName}";

//            var (pageWidth, pageHeight) = GetPageDimensions(pdfBytes);

//            if (pageWidth <= 0 || pageHeight <= 0)
//                throw new Exception("Nevalidne dimenzije stranice PDF-a.");

//            using (var docReader = DocLib.Instance.GetDocReader(pdfBytes, new PageDimensions(pageWidth, pageHeight)))
//            using (var pageReader = docReader.GetPageReader(0))
//            {
//                var converter = new SimpleImageBytesConverter();
//                var rawBytes = pageReader.GetImage(converter);

//                int imageWidth = pageReader.GetPageWidth();
//                int imageHeight = pageReader.GetPageHeight();

//                if (rawBytes.Length != imageWidth * imageHeight * 4)
//                    throw new Exception("Neispravna veličina sirove slike.");

//                byte[] blendedBytes = new byte[rawBytes.Length];
//                for (int i = 0; i < rawBytes.Length; i += 4)
//                {
//                    byte b = rawBytes[i];
//                    byte g = rawBytes[i + 1];
//                    byte r = rawBytes[i + 2];
//                    byte a = rawBytes[i + 3];

//                    float alpha = a / 255f;
//                    byte R = (byte)(r * alpha + 255 * (1 - alpha));
//                    byte G = (byte)(g * alpha + 255 * (1 - alpha));
//                    byte B = (byte)(b * alpha + 255 * (1 - alpha));

//                    blendedBytes[i] = B;
//                    blendedBytes[i + 1] = G;
//                    blendedBytes[i + 2] = R;
//                    blendedBytes[i + 3] = 255;
//                }

//                using (var bitmap = new Bitmap(imageWidth, imageHeight, PixelFormat.Format32bppArgb))
//                {
//                    var bmpData = bitmap.LockBits(
//                        new Rectangle(0, 0, imageWidth, imageHeight),
//                        ImageLockMode.WriteOnly,
//                        bitmap.PixelFormat);

//                    System.Runtime.InteropServices.Marshal.Copy(blendedBytes, 0, bmpData.Scan0, blendedBytes.Length);
//                    bitmap.UnlockBits(bmpData);

//                    int thumbWidth = 300;
//                    float ratio = (float)imageHeight / imageWidth;
//                    int thumbHeight = (int)(thumbWidth * ratio);

//                    using (var thumbnail = new Bitmap(thumbWidth, thumbHeight))
//                    using (var graphicsThumb = Graphics.FromImage(thumbnail))
//                    {
//                        graphicsThumb.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
//                        graphicsThumb.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
//                        graphicsThumb.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
//                        graphicsThumb.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

//                        graphicsThumb.DrawImage(bitmap, 0, 0, thumbWidth, thumbHeight);
//                        thumbnail.Save(thumbnailFullPath, ImageFormat.Jpeg);
//                    }
//                }
//            }
//            return (relativePdfPath, relativeThumbnailPath);
//        }

//        private (int Width, int Height) GetPageDimensions(byte[] pdfBytes)
//        {
//            using (var ms = new MemoryStream(pdfBytes))
//            using (var document = PdfReader.Open(ms, PdfDocumentOpenMode.ReadOnly))
//            {
//                var page = document.Pages[0];
//                int width = (int)page.Width.Point;
//                int height = (int)page.Height.Point;
//                return (width, height);
//            }
//        }
//    }
//}
