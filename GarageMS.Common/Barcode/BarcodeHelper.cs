using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.Rendering;

namespace GarageMS.Common.Barcode
{
    /// <summary>
    /// BarcodeHelper - Sinh hình ảnh mã vạch (Code128, EAN13...) và QR Code
    /// sử dụng thư viện ZXing.Net.
    /// </summary>
    public static class BarcodeHelper
    {
        /// <summary>
        /// Sinh mã vạch Code128 dưới dạng Bitmap.
        /// </summary>
        public static Bitmap GenerateBarcode(string data, int width = 300, int height = 100)
        {
            var writer = new BarcodeWriterPixelData
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions
                {
                    Width = width,
                    Height = height,
                    Margin = 8,
                    PureBarcode = false
                }
            };
            var pixelData = writer.Write(data);
            return ToBitmap(pixelData);
        }

        /// <summary>
        /// Sinh QR Code dưới dạng Bitmap.
        /// </summary>
        public static Bitmap GenerateQrCode(string data, int size = 200)
        {
            var writer = new BarcodeWriterPixelData
            {
                Format = BarcodeFormat.QR_CODE,
                Options = new QrCodeEncodingOptions
                {
                    Width = size,
                    Height = size,
                    Margin = 2,
                    CharacterSet = "UTF-8",
                    ErrorCorrection = ZXing.QrCode.Internal.ErrorCorrectionLevel.M
                }
            };
            var pixelData = writer.Write(data);
            return ToBitmap(pixelData);
        }

        /// <summary>
        /// Sinh hình ảnh thẻ phụ tùng kèm barcode + QR.
        /// </summary>
        public static Bitmap GeneratePartLabel(string partCode, string partName, string barcodeText, decimal salePrice, int width = 550, int height = 350)
        {
            var bmp = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.White);

                var borderPen = new Pen(Color.FromArgb(30, 41, 59), 2);
                g.DrawRectangle(borderPen, 4, 4, width - 9, height - 9);

                using (var titleFont = new Font("Segoe UI", 14, FontStyle.Bold))
                using (var nameFont = new Font("Segoe UI", 11, FontStyle.Regular))
                using (var smallFont = new Font("Segoe UI", 10, FontStyle.Regular))
                using (var priceFont = new Font("Segoe UI", 14, FontStyle.Bold))
                {
                    g.DrawString("GARA MS - MÃ PHỤ TÙNG", titleFont, Brushes.Navy, 20, 16);

                    var barcode = GenerateBarcode(barcodeText, 260, 70);
                    g.DrawImage(barcode, 20, 60, 260, 70);

                    g.DrawString("Mã: " + partCode, smallFont, Brushes.Black, 20, 140);
                    g.DrawString("Tên: " + Truncate(partName, 42), nameFont, Brushes.Black, 20, 165);
                    g.DrawString("Giá bán: " + FormatPrice(salePrice), priceFont, Brushes.Red, 20, 195);

                    var qr = GenerateQrCode("PART:" + barcodeText, 110);
                    g.DrawImage(qr, width - 140, 60, 110, 110);

                    g.DrawString(barcodeText, smallFont, Brushes.Black, 20, 260);
                }
            }
            return bmp;
        }

        /// <summary>
        /// Lưu Bitmap ra file.
        /// </summary>
        public static void Save(Bitmap bmp, string filePath, ImageFormat format = null)
        {
            var fmt = format ?? ImageFormat.Png;
            var ext = fmt == ImageFormat.Png ? ".png" : fmt == ImageFormat.Jpeg ? ".jpg" : ".png";
            if (!filePath.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                filePath += ext;
            bmp.Save(filePath, fmt);
        }

        public static byte[] ToBytes(Bitmap bmp, ImageFormat format = null)
        {
            var fmt = format ?? ImageFormat.Png;
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, fmt);
                return ms.ToArray();
            }
        }

        private static Bitmap ToBitmap(PixelData pixelData)
        {
            var bmp = new Bitmap(pixelData.Width, pixelData.Height, PixelFormat.Format32bppRgb);
            var data = bmp.LockBits(new Rectangle(0, 0, pixelData.Width, pixelData.Height),
                                    ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            try
            {
                System.Runtime.InteropServices.Marshal.Copy(pixelData.Pixels, 0, data.Scan0, pixelData.Pixels.Length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return bmp;
        }

        private static string Truncate(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Length <= max ? s : s.Substring(0, max - 3) + "...";
        }

        private static string FormatPrice(decimal v)
        {
            return v.ToString("N0") + " đ";
        }
    }
}
