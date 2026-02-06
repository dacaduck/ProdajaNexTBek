using System.ComponentModel.DataAnnotations;

namespace DabelWebApi.Core.DTO
{
    public class UploadKatalogDto
    {
        [Required]
        public IFormFile Katalog { get; set; }
    }
}
