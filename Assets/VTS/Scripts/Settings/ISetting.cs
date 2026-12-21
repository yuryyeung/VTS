namespace StarlightLab.VTS
{
    public interface ISetting
    {
        string Category { get; }
        string FilePath { get; set; }

        bool TryApply(string[] parts);

        void Load();
        void Save();
        void Dispose();
    }
}