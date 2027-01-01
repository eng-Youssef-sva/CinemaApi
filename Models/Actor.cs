namespace CinemaApi.Models
{
    public class Actor
    {
        public int Id { get; set; }
        public String FullName { get; set; } = string.Empty;
        public String Bio { get; set; } = string.Empty;
        public String ProfilePictureUrl { get; set; } = string.Empty;
        public ICollection<ActorMovie> ActorMovies { get; set; } = new List<ActorMovie>();
    }
}