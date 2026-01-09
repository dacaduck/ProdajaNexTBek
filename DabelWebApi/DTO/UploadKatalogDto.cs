using System.ComponentModel.DataAnnotations;

namespace DabelWebApi.DTO
{
    public class UploadKatalogDto
    {
        [Required]
        public IFormFile Katalog { get; set; }
    }
}
