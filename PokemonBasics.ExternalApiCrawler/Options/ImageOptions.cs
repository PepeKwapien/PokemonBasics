namespace PokemonBasics.ExternalApiCrawler.Options
{
    public class ImageOptions
    {
        public const string SectionName = "ImageSettings";

        public bool DownloadImages { get; set; }
        public bool UploadImages { get; set; }
        public string ImagesLocation { get; set; } = null!;
        public string PokemonImagesLocation { get; set; } = null!;
        public string PokeballImagesLocation { get; set; } = null!;
        public string ImgurUrl { get; set; } = null!;
        public string AccessToken { get; set; } = null!;
        public string ClientId { get; set; } = null!;
    }
}
