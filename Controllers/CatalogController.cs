using Microsoft.AspNetCore.Authorization;
using CinemaApi.DataAccess;
using CinemaApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CinemaApi.Controllers;
[ApiController]
[Route("api/[controller]")]
public abstract class CatalogController<TEntity,TInput,TDto>(ApplicationDbContext db) : ControllerBase where TEntity : class {
 protected ApplicationDbContext Db { get; } = db;
 protected abstract DbSet<TEntity> Set { get; }
 protected abstract IQueryable<TDto> Project(IQueryable<TEntity> q);
 protected abstract TEntity Create(TInput input);
 protected abstract void Apply(TEntity entity,TInput input);
 protected abstract int GetId(TEntity entity);
 protected virtual Task<bool> CanDelete(int id) => Task.FromResult(true);
 [HttpGet] public async Task<ActionResult<List<TDto>>> GetAll() => Ok(await Project(Set.AsNoTracking()).ToListAsync());
 [HttpGet("{id:int}")] public async Task<ActionResult<TDto>> Get(int id) {
  var item = await Project(Set.AsNoTracking().Where(e => EF.Property<int>(e,"Id") == id)).ToListAsync();
  return item.Count == 0 ? NotFound() : Ok(item[0]);
 }
 [Authorize(Policy = "Manager"), HttpPost] public async Task<ActionResult<TDto>> Post(TInput input) {
  var entity = Create(input); Set.Add(entity); await Db.SaveChangesAsync();
  var result = await Project(Set.AsNoTracking().Where(e => EF.Property<int>(e,"Id") == GetId(entity))).SingleAsync();
  return CreatedAtAction(nameof(Get), new { id = GetId(entity) }, result);
 }
 [Authorize(Policy = "Manager"), HttpPut("{id:int}")] public async Task<IActionResult> Put(int id,TInput input) {
  var entity = await Set.FindAsync(id); if (entity is null) return NotFound();
  Apply(entity,input); await Db.SaveChangesAsync(); return NoContent();
 }
 [Authorize(Policy = "Manager"), HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id) {
  var entity = await Set.FindAsync(id); if (entity is null) return NotFound();
  if (!await CanDelete(id)) return Conflict(new { detail = "Remove or reassign related movies first." });
  Set.Remove(entity);
  try { await Db.SaveChangesAsync(); } catch (DbUpdateException) { return Conflict(new { detail = "This record is still referenced." }); }
  return NoContent();
 }
}
public class ActorsController(ApplicationDbContext db) : CatalogController<Actor,ActorInput,ActorDto>(db) {
 protected override DbSet<Actor> Set => Db.Actors;
 protected override IQueryable<ActorDto> Project(IQueryable<Actor> q) => q.OrderBy(x=>x.Id).Select(x=>new ActorDto(x.Id,x.FullName,x.Bio,x.ProfilePictureUrl));
 protected override int GetId(Actor x) => x.Id;
 protected override Actor Create(ActorInput input) { var x=new Actor(); Apply(x,input); return x; }
 protected override void Apply(Actor x,ActorInput i) { x.FullName=i.FullName; x.Bio=i.Bio??""; x.ProfilePictureUrl=i.ProfilePictureUrl??""; }
}
public class CategoriesController(ApplicationDbContext db) : CatalogController<Category,CategoryInput,CategoryDto>(db) {
 protected override DbSet<Category> Set => Db.Categories;
 protected override IQueryable<CategoryDto> Project(IQueryable<Category> q) => q.OrderBy(x=>x.Id).Select(x=>new CategoryDto(x.Id,x.Name,x.Description));
 protected override int GetId(Category x) => x.Id;
 protected override Category Create(CategoryInput input) { var x=new Category(); Apply(x,input); return x; }
 protected override void Apply(Category x,CategoryInput i) { x.Name=i.Name; x.Description=i.Description??""; }
 protected override async Task<bool> CanDelete(int id) => !await Db.Movies.AnyAsync(x=>x.CategoryId==id);
}
public class CinemasController(ApplicationDbContext db) : CatalogController<Cinema,CinemaInput,CinemaDto>(db) {
 protected override DbSet<Cinema> Set => Db.Cinemas;
 protected override IQueryable<CinemaDto> Project(IQueryable<Cinema> q) => q.OrderBy(x=>x.Id).Select(x=>new CinemaDto(x.Id,x.Name,x.Description,x.Logo,x.Address));
 protected override int GetId(Cinema x) => x.Id;
 protected override Cinema Create(CinemaInput input) { var x=new Cinema(); Apply(x,input); return x; }
 protected override void Apply(Cinema x,CinemaInput i) { x.Name=i.Name; x.Description=i.Description??""; x.Logo=i.Logo??""; x.Address=i.Address??""; }
 protected override async Task<bool> CanDelete(int id) => !await Db.Movies.AnyAsync(x=>x.CinemaId==id);
}
