using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ImageVault
{
    public class ImageItem
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string EncryptedPath { get; set; }
        public List<string> Tags { get; set; }
        // transient edit state
        public EditableImageState EditState { get; set; }
        public override string ToString() => DisplayName;
    }

    public class MetadataStore
    {
        public List<ImageItem> Items { get; set; } = new List<ImageItem>();

        private const string MetaFile = "metadata.json.enc";

        public void Save(string folder, string password)
        {
            var path = Path.Combine(folder, MetaFile);
            var json = JsonSerializer.Serialize(this);
            EncryptionService.EncryptBytes(System.Text.Encoding.UTF8.GetBytes(json), path, password);
        }

        public static MetadataStore Load(string folder, string password)
        {
            var path = Path.Combine(folder, MetaFile);
            if (!File.Exists(path)) return new MetadataStore();
            var data = EncryptionService.DecryptBytes(path, password);
            if (data == null) return new MetadataStore();
            var json = System.Text.Encoding.UTF8.GetString(data);
            try { return JsonSerializer.Deserialize<MetadataStore>(json) ?? new MetadataStore(); }
            catch { return new MetadataStore(); }
        }
    }
}