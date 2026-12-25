using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Threading.Tasks;
using System;

namespace EngineeringLogisticService.Services
{
    public class FtpService : IFtpService
    {
        private readonly string _server;
        private readonly string _basePath;
        private readonly string _username;
        private readonly string _password;
        private readonly ILogger<FtpService> _logger;

        public FtpService(IConfiguration configuration, ILogger<FtpService> logger)
        {
            _logger = logger;

            var ftpSettings = configuration.GetSection("FtpSettings");
            _server = ftpSettings["Server"];
            _basePath = ftpSettings["BasePath"];
            _username = ftpSettings["Username"];
            _password = ftpSettings["Password"];

            if (string.IsNullOrEmpty(_server) || string.IsNullOrEmpty(_basePath) || string.IsNullOrEmpty(_username))
            {
                _logger.LogError("FTP Settings (Server, BasePath, Username) are not configured properly in appsettings.json.");
            }
        }

        public async Task<string> UploadFileAsync(IFormFile file, string targetFileName)
        {

            string fullServerPath = _server.TrimEnd('/') + "/" + _basePath.Trim('/') + "/";
            string fullFileUri = fullServerPath + targetFileName;

            _logger.LogInformation("Attempting to upload to FTP URI: {FtpUri}", fullFileUri);

            try
            {
                var request = (FtpWebRequest)WebRequest.Create(fullFileUri);
                request.Method = WebRequestMethods.Ftp.UploadFile;
                request.Credentials = new NetworkCredential(_username, _password);
                request.UseBinary = true;
                request.UsePassive = true;
                using (var ftpStream = await request.GetRequestStreamAsync())
                using (var fileStream = file.OpenReadStream())
                {
                    await fileStream.CopyToAsync(ftpStream);
                }
                using (var response = (FtpWebResponse)await request.GetResponseAsync())
                {
                   _logger.LogInformation("FTP Upload successful for {FileName}. Status: {StatusDescription}", targetFileName, response.StatusDescription);
                }

                _logger.LogInformation("Successfully uploaded file to {FtpUri}", fullFileUri);
                return targetFileName;
            }
            catch (WebException ex)
            {

                string statusDescription = "N/A";
                if (ex.Response is FtpWebResponse ftpResponse)
                {
                    statusDescription = ftpResponse.StatusDescription;
                }
                _logger.LogError(ex, "FTP Upload failed for URI: {FtpUri}. Status: {Status}", fullFileUri, statusDescription);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during FTP Upload for URI: {FtpUri}", fullFileUri);
                throw;
            }
        }

        public async Task<byte[]> DownloadFileBytesAsync(string fileName)
        {
            string fullServerPath = _server.TrimEnd('/') + "/" + _basePath.Trim('/') + "/";
            string remoteFileUri = fullServerPath + fileName;

            _logger.LogInformation("Attempting to download from FTP URI: {FtpUri}", remoteFileUri);

            var request = (FtpWebRequest)WebRequest.Create(remoteFileUri);
            request.Method = WebRequestMethods.Ftp.DownloadFile;
            request.Credentials = new NetworkCredential(_username, _password);
            request.UsePassive = true;
            request.UseBinary = true;

            try
            {
                using var response = (FtpWebResponse)await request.GetResponseAsync();
                using var stream = response.GetResponseStream();
                using var memoryStream = new MemoryStream();

                await stream.CopyToAsync(memoryStream);
                _logger.LogInformation("Successfully downloaded file: {FileName} from {FtpUri}", fileName, remoteFileUri);
                return memoryStream.ToArray();
            }
            catch (WebException ex)
            {
                string statusDescription = "N/A";
                if (ex.Response is FtpWebResponse ftpResponse)
                {
                    statusDescription = ftpResponse.StatusDescription;
                }
                _logger.LogError(ex, "FTP Download failed for URI: {FtpUri}. Status: {Status}", remoteFileUri, statusDescription);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during FTP Download for URI: {FtpUri}", remoteFileUri);
                throw;
            }
        }
        public async Task DeleteFileAsync(string fileName)
        {
            string fullServerPath = _server.TrimEnd('/') + "/" + _basePath.Trim('/') + "/";
            string remoteFileUri = fullServerPath + fileName;

            _logger.LogInformation("Attempting to delete FTP file at URI: {FtpUri}", remoteFileUri);

            var request = (FtpWebRequest)WebRequest.Create(remoteFileUri);
            request.Method = WebRequestMethods.Ftp.DeleteFile;
            request.Credentials = new NetworkCredential(_username, _password);
            request.UsePassive = true;

            try
            {
                using var response = (FtpWebResponse)await request.GetResponseAsync();
                _logger.LogInformation("Successfully deleted file: {FileName}. Status: {StatusDescription}", fileName, response.StatusDescription);
            }
            catch (WebException ex)
            {
                string statusDescription = "N/A";
                if (ex.Response is FtpWebResponse ftpResponse)
                {
                    statusDescription = ftpResponse.StatusDescription;
                }
                _logger.LogError(ex, "FTP Delete failed for URI: {FtpUri}. Status: {Status}", remoteFileUri, statusDescription);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during FTP Delete for URI: {FtpUri}", remoteFileUri);
                throw;
            }
        }
    }
}
