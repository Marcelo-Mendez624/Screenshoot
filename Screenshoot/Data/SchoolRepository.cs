using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using EvidenceUploader.Models;


namespace EvidenceUploader.Data
{
    public class SchoolRepository
    {
        private readonly string _filePath;


        public SchoolRepository()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EvidenceUploader");
            Directory.CreateDirectory(dir);
            _filePath = Path.Combine(dir, "schools.json");
        }


        public async Task<List<School>> LoadAsync()
        {
            if (!File.Exists(_filePath)) return new List<School>();
            await using var fs = File.OpenRead(_filePath);
            var data = await JsonSerializer.DeserializeAsync<List<School>>(fs, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            return data ?? new List<School>();
        }


        public async Task SaveAsync(List<School> schools)
        {
            await using var fs = File.Create(_filePath);
            await JsonSerializer.SerializeAsync(fs, schools, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }
    }
}