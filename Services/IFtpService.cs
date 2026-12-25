using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace EngineeringLogisticService.Services
{
    public interface IFtpService
    {
        Task<string> UploadFileAsync(IFormFile file, string targetFileName);

        Task<byte[]> DownloadFileBytesAsync(string fileName);
        Task DeleteFileAsync(string fileName);
    }
}
