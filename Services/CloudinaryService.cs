
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using FarmShare.DTOs;
using FarmShare.Interfaces;
using Microsoft.AspNetCore.Http;

namespace FarmShare.Services
{
    public class CloudinaryService : ICloudinaryService
    {
        private readonly Cloudinary _cloudinary;

        private const long MaxFileSize = 5 * 1024 * 1024;

        public CloudinaryService(IConfiguration configuration)
        {
            var account = new Account(
                configuration["Cloudinary:CloudName"],
                configuration["Cloudinary:ApiKey"],
                configuration["Cloudinary:ApiSecret"]
            );

            _cloudinary = new Cloudinary(account);
            _cloudinary.Api.Secure = true;
        }

        public async Task<CloudinaryImage> UploadImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                throw new InvalidOperationException("Please select an image.");

            if (file.Length > MaxFileSize)
                throw new InvalidOperationException("Image size must not exceed 5 MB.");

            using var stream = file.OpenReadStream();

            byte[] header = new byte[12];
            int bytesRead = await stream.ReadAsync(header, 0, header.Length);

            bool isJpeg = bytesRead >= 3 &&
                          header[0] == 0xFF &&
                          header[1] == 0xD8 &&
                          header[2] == 0xFF;

            bool isPng = bytesRead >= 8 &&
                         header[0] == 0x89 &&
                         header[1] == 0x50 &&
                         header[2] == 0x4E &&
                         header[3] == 0x47 &&
                         header[4] == 0x0D &&
                         header[5] == 0x0A &&
                         header[6] == 0x1A &&
                         header[7] == 0x0A;

            bool isWebP = bytesRead >= 12 &&
                          header[0] == 'R' &&
                          header[1] == 'I' &&
                          header[2] == 'F' &&
                          header[3] == 'F' &&
                          header[8] == 'W' &&
                          header[9] == 'E' &&
                          header[10] == 'B' &&
                          header[11] == 'P';

            if (!isJpeg && !isPng && !isWebP)
                throw new InvalidOperationException(
                    "Only JPEG, PNG and WebP images are allowed.");

            stream.Position = 0;

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = "farmshare/equipment"
            };

            var result = await _cloudinary.UploadAsync(uploadParams);

            if (result.Error != null)
                throw new InvalidOperationException(result.Error.Message);

            return new CloudinaryImage
            {
                Url = result.SecureUrl.ToString(),
                PublicId = result.PublicId
            };
        }

        public async Task<bool> DeleteImageAsync(string publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
                return false;

            var result = await _cloudinary.DestroyAsync(
                new DeletionParams(publicId)
            );

            return result.Result == "ok";
        }
    }
}
