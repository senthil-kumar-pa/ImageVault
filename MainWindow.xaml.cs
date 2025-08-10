using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace ImageVault
{
    public partial class MainWindow : Window
    {
        private readonly string MasterPassword;
        private ObservableCollection<ImageItem> Images = new ObservableCollection<ImageItem>();
        private string VaultFolder = string.Empty;
        private MetadataStore Metadata;

        public MainWindow(string masterPassword)
        {
            InitializeComponent();
            MasterPassword = masterPassword;
            ListImages.ItemsSource = Images;
        }

        private async void BtnSelectImages_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog();
            var res = dlg.ShowDialog();
            if (res != System.Windows.Forms.DialogResult.OK) return;
            var srcFolder = dlg.SelectedPath;

            var ofd = new System.Windows.Forms.FolderBrowserDialog { Description = "Choose vault (destination) folder" };
            if (ofd.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            VaultFolder = ofd.SelectedPath;

            var files = Directory.GetFiles(srcFolder).Where(f => IsImageFile(f)).ToArray();
            if (!files.Any()) { MessageBox.Show("No image files found in source folder."); return; }

            Directory.CreateDirectory(VaultFolder);
            Metadata = MetadataStore.Load(VaultFolder, MasterPassword);

            int count = 0;
            foreach (var f in files)
            {
                var dest = Path.Combine(VaultFolder, Path.GetFileName(f) + ".encimg");
                await Task.Run(() => EncryptionService.EncryptFile(f, dest, MasterPassword));
                var item = new ImageItem { Id = Guid.NewGuid().ToString(), EncryptedPath = dest, DisplayName = Path.GetFileName(f) };
                Metadata.Items.Add(item);
                count++;
            }
            Metadata.Save(VaultFolder, MasterPassword);
            MessageBox.Show($"Encrypted {count} files into vault.");
            RefreshList();
        }

        private void BtnLoadVault_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog();
            if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            VaultFolder = dlg.SelectedPath;
            Metadata = MetadataStore.Load(VaultFolder, MasterPassword);
            RefreshList();
        }

        private void RefreshList()
        {
            Images.Clear();
            if (Metadata == null) return;
            foreach (var it in Metadata.Items)
                Images.Add(it);
        }

        private void ListImages_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var sel = ListImages.SelectedItem as ImageItem;
            if (sel == null) { ImgViewer.Source = null; TxtTags.Text = ""; return; }
            var ms = EncryptionService.DecryptToMemory(sel.EncryptedPath, MasterPassword);
            if (ms == null) { MessageBox.Show("Failed to decrypt image."); return; }
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = ms;
            bitmap.EndInit();
            ImgViewer.Source = bitmap;

            List<string> tags = sel.Tags;
            if(sel.Tags != null)
            {
                TxtTags.Text = string.Join(", ", sel.Tags);
            }

            
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            if (Metadata == null) return;
            var q = (TxtSearchTags.Text ?? string.Empty).Trim().ToLowerInvariant();
            var matches = Metadata.Items.Where(it => it.DisplayName.ToLowerInvariant().Contains(q) || (it.Tags != null && it.Tags.Any(t => t.ToLowerInvariant().Contains(q)))).ToList();
            Images.Clear();
            foreach (var m in matches) Images.Add(m);
        }

        private async void BtnSlideshow_Click(object sender, RoutedEventArgs e)
        {
            if (!Images.Any()) { MessageBox.Show("No images to show. Load a vault first."); return; }
            var dlg = new SlideshowWindow(Images.ToList(), MasterPassword);
            dlg.Owner = this;
            dlg.ShowDialog();
        }

        private void BtnRotate_Click(object sender, RoutedEventArgs e)
        {
            ApplyEdit(img =>
            {
                img.Rotation = (img.Rotation + 90) % 360;
                //return img;
            });
        }

        private void BtnFlip_Click(object sender, RoutedEventArgs e)
        {
            ApplyEdit(img =>
            {
                img.FlipX = !img.FlipX;
                //return img;
            });
        }

        private void BtnBrightness_Click(object sender, RoutedEventArgs e)
        {
            ApplyEdit(img =>
            {
                img.Brightness += 10;
                //return img;
            });
        }

        private void ApplyEdit(Action<EditableImageState> edit)
        {
            var sel = ListImages.SelectedItem as ImageItem;
            if (sel == null) return;
            // load into temp state
            var state = EditableImageState.LoadFromImageControl(ImgViewer);
            edit(state);
            ImgViewer.Source = state.ToBitmapImage();
            sel.EditState = state; // keep in memory until save
        }

        private void BtnSaveEdits_Click(object sender, RoutedEventArgs e)
        {
            var sel = ListImages.SelectedItem as ImageItem;
            if (sel == null) return;
            if (sel.EditState == null) { MessageBox.Show("No edits to save."); return; }
            // Save edited image to temp file and re-encrypt
            var temp = Path.GetTempFileName();
            using (var fs = File.OpenWrite(temp))
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(sel.EditState.ToBitmapImage()));
                encoder.Save(fs);
            }
            // overwrite encrypted file
            EncryptionService.EncryptFile(temp, sel.EncryptedPath, MasterPassword);
            File.Delete(temp);
            sel.EditState = null;
            MessageBox.Show("Saved edits and re-encrypted image.");
        }

        private void BtnAddTag_Click(object sender, RoutedEventArgs e)
        {
            var sel = ListImages.SelectedItem as ImageItem;
            if (sel == null) return;
            var tag = (TxtTag.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(tag)) return;
            sel.Tags = sel.Tags ?? new System.Collections.Generic.List<string>();
            sel.Tags.Add(tag);
            Metadata.Save(VaultFolder, MasterPassword);
            TxtTags.Text = string.Join(", ", sel.Tags);
            TxtTag.Text = "";
        }

        private static bool IsImageFile(string f)
        {
            var ex = Path.GetExtension(f).ToLowerInvariant();
            return ex == ".jpg" || ex == ".jpeg" || ex == ".png" || ex == ".bmp" || ex == ".gif";
        }
    }
}