using FarmShare.DTOs;
using Microsoft.AspNetCore.Http;

namespace FarmShare.Interfaces
{
    public interface ICloudinaryService
    {
        Task<CloudinaryImage> UploadImageAsync(IFormFile file);

        Task<bool> DeleteImageAsync(string publicId);
    }
}