using System.ComponentModel.DataAnnotations;
namespace CinemaApi.Models;
public class ActorInput {
 [Required, StringLength(200)] public string FullName { get; set; } = "";
 [StringLength(4000)] public string Bio { get; set; } = "";
 [StringLength(2048)] public string ProfilePictureUrl { get; set; } = "";
}
public class CategoryInput {
 [Required, StringLength(200)] public string Name { get; set; } = "";
 [StringLength(4000)] public string Description { get; set; } = "";
}
public class CinemaInput {
 [Required, StringLength(200)] public string Name { get; set; } = "";
 [StringLength(4000)] public string Description { get; set; } = "";
 [StringLength(2048)] public string Logo { get; set; } = "";
 [StringLength(500)] public string Address { get; set; } = "";
}
public class MovieInput {
 [Required, StringLength(200)] public string Name { get; set; } = "";
 [StringLength(4000)] public string Description { get; set; } = "";
 [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal Price { get; set; }
 [StringLength(2048)] public string ImageUrl { get; set; } = "";
 public DateTime StartDate { get; set; }
 public DateTime EndDate { get; set; }
 [Range(1, int.MaxValue)] public int CinemaId { get; set; }
 [Range(1, int.MaxValue)] public int CategoryId { get; set; }
 public int[] ActorIds { get; set; } = [];
}
public record ActorDto(int Id, string FullName, string Bio, string ProfilePictureUrl);
public record CategoryDto(int Id, string Name, string Description);
public record CinemaDto(int Id, string Name, string Description, string Logo, string Address);
public record MovieDto(int Id, string Name, string Description, decimal Price, string ImageUrl,
 DateTime StartDate, DateTime EndDate, int CinemaId, int CategoryId, int[] ActorIds);
