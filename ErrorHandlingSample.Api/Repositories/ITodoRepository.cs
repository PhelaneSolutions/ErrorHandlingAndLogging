using ErrorHandlingSample.Api.Models;

namespace ErrorHandlingSample.Api.Repositories;

public interface ITodoRepository
{
    IEnumerable<TodoItem> GetAll();
    TodoItem? Get(int id);
    TodoItem Create(TodoItem item);
    bool Update(int id, TodoItem item);
    bool Delete(int id);
}
