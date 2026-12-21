namespace StarlightLab.VTS
{
    public record Valuebind
    {
        public string parameter;
        public float value;

        public Valuebind(string[] parts)
        {
            parameter = parts[0].Replace("\"", "");
            value = float.Parse(parts[1].Replace("\"", ""));
        }

        public string ToConfigLine()
        {
            return $"{parameter} {value}";
        }
    }
}