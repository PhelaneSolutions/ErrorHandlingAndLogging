using Microsoft.AspNetCore.Mvc;
using ErrorHandlingSample.Api.Models;
using ErrorHandlingSample.Api.Repositories;
using ErrorHandlingSample.Api.Exceptions;

namespace ErrorHandlingSample.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TodosController : ControllerBase
{
    private readonly ITodoRepository _repo;

    public TodosController(ITodoRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public ActionResult<IEnumerable<TodoItem>> GetAll()
    {
        return Ok(_repo.GetAll());
    }

    [HttpGet("{id:int}")]
    public ActionResult<TodoItem> Get(int id)
    {
        var item = _repo.Get(id);
        if (item == null) throw new NotFoundException($"Todo {id} not found");
        return Ok(item);
    }

    [HttpPost]
    public ActionResult<TodoItem> Create([FromBody] TodoItem dto)
    {
        var created = _repo.Create(new TodoItem { Title = dto.Title, Description = dto.Description, IsComplete = dto.IsComplete });
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] TodoItem dto)
    {
        var ok = _repo.Update(id, dto);
        if (!ok) throw new NotFoundException($"Todo {id} not found");
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var ok = _repo.Delete(id);
        if (!ok) throw new NotFoundException($"Todo {id} not found");
        return NoContent();
    }
}
