using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ImageVault
{
    public partial class SlideshowWindow : Window
    {
        private List<ImageItem> Items;
        private string MasterPassword;
        private int idx = 0;
        private bool running = true;

        public SlideshowWindow(List<ImageItem> items, string masterPassword)
        {
            InitializeComponent();
            Items = items;
            MasterPassword = masterPassword;
            this.Loaded += SlideshowWindow_Loaded;
            this.Closed += (s, e) => running = false;
        }

        private async void SlideshowWindow_Loaded(object sender, RoutedEventArgs e)
        {
            while (running)
            {
                if (Items.Count == 0) { Close(); return; }
                var it = Items[idx % Items.Count];
                var ms = EncryptionService.DecryptToMemory(it.EncryptedPath, MasterPassword);
                if (ms != null)
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.StreamSource = ms; bmp.EndInit();
                    SlideImage.Source = bmp;
                }
                idx++;
                await Task.Delay(2500);
            }
        }
    }
}