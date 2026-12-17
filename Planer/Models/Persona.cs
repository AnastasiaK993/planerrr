namespace Planer.Models
{
    public class Persona
    {
        public int IdPersona { get; set; }
        public string Name { get; set; } = "";
        public string? Stage { get; set; }
        public string? PhotoLink { get; set; }
        public int Experience { get; set; }
    }
}