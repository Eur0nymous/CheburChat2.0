using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace CheburChat.Application.Services
{
    public class FileService
    {
        private readonly string _uploadFolder;
        private readonly string[] _allowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private readonly string[] _allowedVideoExtensions = { ".mp4", ".webm", ".ogg", ".mov", ".avi" };
        private readonly string[] _allowedAudioExtensions = { ".mp3", ".wav", ".ogg", ".webm", ".m4a", ".aac" };
        private const long MaxFileSize = 50 * 1024 * 1024;

        public FileService()
        {
            _uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(_uploadFolder);
            Directory.CreateDirectory(Path.Combine(_uploadFolder, "avatars"));
            Directory.CreateDirectory(Path.Combine(_uploadFolder, "images"));
            Directory.CreateDirectory(Path.Combine(_uploadFolder, "videos"));
            Directory.CreateDirectory(Path.Combine(_uploadFolder, "audio"));
        }

        // ===== СОХРАНЕНИЕ IFormFile =====
        public async Task<string?> SaveFileAsync(IFormFile file, string subFolder = "images")
        {
            Console.WriteLine($"📁 SaveFileAsync вызван: {file?.FileName}, размер: {file?.Length}");

            if (file == null || file.Length == 0)
            {
                Console.WriteLine("❌ Файл пустой");
                return null;
            }

            if (file.Length > MaxFileSize)
                throw new InvalidOperationException($"Файл слишком большой. Максимальный размер: {MaxFileSize / 1024 / 1024} MB");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var isImage = _allowedImageExtensions.Contains(extension);
            var isVideo = _allowedVideoExtensions.Contains(extension);
            var isAudio = _allowedAudioExtensions.Contains(extension);

            if (!isImage && !isVideo && !isAudio)
                throw new InvalidOperationException("Неподдерживаемый формат файла");

            if (isImage) subFolder = "images";
            else if (isVideo) subFolder = "videos";
            else if (isAudio) subFolder = "audio";

            var folderPath = Path.Combine(_uploadFolder, subFolder);
            Directory.CreateDirectory(folderPath);

            var newFileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(folderPath, newFileName);

            Console.WriteLine($"💾 Сохранение файла: {filePath}");

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            Console.WriteLine($"✅ Файл сохранён: /uploads/{subFolder}/{newFileName}");

            return $"/uploads/{subFolder}/{newFileName}";
        }

        // ===== СОХРАНЕНИЕ BASE64 (НОВЫЙ МЕТОД!) =====
        public async Task<string?> SaveBase64FileAsync(byte[] content, string fileName, string subFolder = "images")
        {
            if (content == null || content.Length == 0 || string.IsNullOrEmpty(fileName))
                return null;

            if (content.Length > MaxFileSize)
                throw new InvalidOperationException($"Файл слишком большой. Максимальный размер: {MaxFileSize / 1024 / 1024} MB");

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            var isImage = _allowedImageExtensions.Contains(extension);
            var isVideo = _allowedVideoExtensions.Contains(extension);
            var isAudio = _allowedAudioExtensions.Contains(extension);

            if (!isImage && !isVideo && !isAudio)
                throw new InvalidOperationException("Неподдерживаемый формат файла");

            if (isImage) subFolder = "images";
            else if (isVideo) subFolder = "videos";
            else if (isAudio) subFolder = "audio";

            var folderPath = Path.Combine(_uploadFolder, subFolder);
            Directory.CreateDirectory(folderPath);

            var newFileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(folderPath, newFileName);

            await File.WriteAllBytesAsync(filePath, content);
            Console.WriteLine($"💾 Сохранён Base64 файл: {filePath}");

            return $"/uploads/{subFolder}/{newFileName}";
        }

        // ===== УДАЛЕНИЕ ФАЙЛА =====
        public void DeleteFile(string? filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return;

            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", filePath.TrimStart('/'));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                Console.WriteLine($"🗑️ Файл удалён: {fullPath}");
            }
        }

        // ===== ПРОВЕРКИ =====
        public bool IsValidImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return _allowedImageExtensions.Contains(extension);
        }

        public bool IsValidVideo(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return _allowedVideoExtensions.Contains(extension);
        }

        public bool IsValidAudio(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return false;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return _allowedAudioExtensions.Contains(extension);
        }
    }
}