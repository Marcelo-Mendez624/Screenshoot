using System.Collections.Generic;


namespace EvidenceUploader.Models
{
    public class School
    {
        public string Name { get; set; } = string.Empty; // Nombre visible de la escuela
        public string RUEE { get; set; } = string.Empty; // ID de la escuela
        public string Group { get; set; } = string.Empty; // Lista de grupos (1A, 2B, etc.)
    }
}