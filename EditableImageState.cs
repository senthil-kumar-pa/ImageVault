using System.IO;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImageVault
{
    public class EditableImageState
    {
        public int Rotation { get; set; } = 0; // degrees
        public bool FlipX { get; set; } = false;
        public int Brightness { get; set; } = 0; // +/-

        private BitmapSource SourceBitmap;

        public static EditableImageState LoadFromImageControl(Image ctrl)
        {
            var src = ctrl.Source as BitmapSource;
            var clone = src?.Clone();
            return new EditableImageState { SourceBitmap = clone };
        }

        public BitmapSource ToBitmapImage()
        {
            if (SourceBitmap == null) return null;
            BitmapSource working = SourceBitmap;
            // rotate
            if (Rotation != 0)
            {
                var t = new TransformedBitmap(working, new RotateTransform(Rotation));
                working = t;
            }
            if (FlipX)
            {
                var t = new TransformedBitmap(working, new ScaleTransform(-1, 1, 0.5, 0.5));
                working = t;
            }
            // simple brightness adjust by pixel shader would be complex; do naive approach by drawing into format and manipulating pixels
            if (Brightness != 0)
            {
                var wb = new WriteableBitmap(working);
                int stride = wb.BackBufferStride;
                int size = wb.PixelHeight * stride;
                byte[] pixels = new byte[size];
                wb.CopyPixels(pixels, stride, 0);
                for (int i = 0; i < size; i += 4)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        int idx = i + c;
                        int val = pixels[idx] + Brightness;
                        if (val < 0) val = 0; if (val > 255) val = 255;
                        pixels[idx] = (byte)val;
                    }
                }
                var outWb = new WriteableBitmap(wb.PixelWidth, wb.PixelHeight, wb.DpiX, wb.DpiY, wb.Format, null);
                outWb.WritePixels(new System.Windows.Int32Rect(0, 0, wb.PixelWidth, wb.PixelHeight), pixels, stride, 0);
                working = outWb;
            }
            return working;
        }
    }
}