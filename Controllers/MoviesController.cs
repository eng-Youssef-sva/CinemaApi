using Microsoft.AspNetCore.Authorization;
using CinemaApi.DataAccess;
using CinemaApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CinemaApi.Controllers;
[ApiController]
[Route("api/[controller]")]
public class MoviesController(ApplicationDbContext db) : ControllerBase {
 private IQueryable<MovieDto> Query() => db.Movies.AsNoTracking().OrderBy(x=>x.Id)
 .Select(x=>new MovieDto(x.Id,x.Name,x.Description,x.Price,x.ImageUrl,x.StartDate,x.EndDate,x.CinemaId,x.CategoryId,
 x.ActorMovies.OrderBy(a=>a.ActorId).Select(a=>a.ActorId).ToArray()));
 [HttpGet] public async Task<ActionResult<List<MovieDto>>> GetAll() => Ok(await Query().ToListAsync());
 [HttpGet("{id:int}")] public async Task<ActionResult<MovieDto>> Get(int id) {
  var item=await Query().SingleOrDefaultAsync(x=>x.Id==id); return item is null ? NotFound() : Ok(item);
 }
 private async Task<string?> Validate(MovieInput i) {
  if(i.StartDate==default || i.EndDate<i.StartDate) return "Enter valid dates with the end on or after the start.";
  if(!await db.Cinemas.AnyAsync(x=>x.Id==i.CinemaId)) return "Cinema does not exist.";
  if(!await db.Categories.AnyAsync(x=>x.Id==i.CategoryId)) return "Category does not exist.";
  var ids=(i.ActorIds??[]).Distinct().ToArray();
  if(await db.Actors.CountAsync(x=>ids.Contains(x.Id))!=ids.Length) return "One or more actors do not exist.";
  return null;
 }
 private static void Apply(Movie m,MovieInput i) {
  m.Name=i.Name; m.Description=i.Description??""; m.Price=i.Price; m.ImageUrl=i.ImageUrl??"";
  m.StartDate=i.StartDate; m.EndDate=i.EndDate; m.CinemaId=i.CinemaId; m.CategoryId=i.CategoryId;
  var ids=(i.ActorIds??[]).Distinct().ToHashSet();
  foreach(var link in m.ActorMovies.Where(x=>!ids.Contains(x.ActorId)).ToList()) m.ActorMovies.Remove(link);
  var existing=m.ActorMovies.Select(x=>x.ActorId).ToHashSet();
  foreach(var id in ids.Where(id=>!existing.Contains(id))) m.ActorMovies.Add(new ActorMovie { ActorId=id });
 }
 [Authorize(Policy = "Manager"), HttpPost] public async Task<ActionResult<MovieDto>> Post(MovieInput input) {
  var error=await Validate(input); if(error is not null) return BadRequest(new { detail=error });
  var movie=new Movie(); Apply(movie,input); db.Movies.Add(movie);
  try { await db.SaveChangesAsync(); } catch(DbUpdateException) { return Conflict(new { detail="A related record changed. Refresh and try again." }); }
  return CreatedAtAction(nameof(Get),new { id=movie.Id },await Query().SingleAsync(x=>x.Id==movie.Id));
 }
 [Authorize(Policy = "Manager"), HttpPut("{id:int}")] public async Task<IActionResult> Put(int id,MovieInput input) {
  var movie=await db.Movies.Include(x=>x.ActorMovies).SingleOrDefaultAsync(x=>x.Id==id);
  if(movie is null) return NotFound();
  var error=await Validate(input); if(error is not null) return BadRequest(new { detail=error });
  Apply(movie,input);
  try { await db.SaveChangesAsync(); } catch(DbUpdateException) { return Conflict(new { detail="A related record changed. Refresh and try again." }); }
  return NoContent();
 }
 [Authorize(Policy = "Manager"), HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id) {
  var movie=await db.Movies.FindAsync(id); if(movie is null) return NotFound();
  db.Movies.Remove(movie); await db.SaveChangesAsync(); return NoContent();
 }
}
