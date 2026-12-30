using PokemonBasics.Logger;
using System.Text.Json;

namespace PokemonBasics.ExternalApiCrawler.Helpers
{
    public class RequesterHelper
    {
        public static async Task DownloadImage(HttpClient client, string url, string filePath, ILogger? logger = null)
        {
            HttpResponseMessage result;
            try
            {
                result = await client.GetAsync(url);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                logger?.Error($"There was an error while getting image from path {url}. Error: {ex.Message}");
                throw;
            }

            using(var streamedContent = await result.Content.ReadAsStreamAsync())
            using(FileStream fileStream = new FileStream(filePath, FileMode.Create))
            {
                await streamedContent.CopyToAsync(fileStream);
            }

            logger?.Debug($"Image from {url} copied to file {filePath}");
        }

        public static async Task<string> UploadImage(HttpClient client, string url, string filePath, string authHeader, ILogger? logger = null)
        {
            client.DefaultRequestHeaders.Add("Authorization", authHeader);
            string link = "";

            try
            {
                byte[] imageData = File.ReadAllBytes(filePath);
                HttpResponseMessage httpResponseMessage;

                using (ByteArrayContent content = new ByteArrayContent(imageData))
                using(MultipartFormDataContent formData = new MultipartFormDataContent())
                {
                    formData.Add(content, "image");
                    logger?.Debug($"Uploading image {filePath} to {url}");
                    httpResponseMessage = await client.PostAsync(url, formData);
                    logger?.Debug($"Done uploading image {filePath} to {url}");
                }

                string responseContent = await httpResponseMessage.Content.ReadAsStringAsync();
                ImgurResponse? jsonResponse = JsonSerializer.Deserialize<ImgurResponse>(responseContent);
                link = jsonResponse.data.link;
            }
            catch (Exception ex)
            {
                logger?.Error($"There was error uploading the image: {ex.Message}");
            }

            return link;
        }

        public class ImgurResponse
        {
            public DataImgurResponse data { get; set; } = null!;
            public class DataImgurResponse
            {
                public string link { get; set; } = null!;
            }
        }
    }
}
