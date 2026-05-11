using System.Collections.Concurrent;
using System.Threading;
using ErrorHandlingSample.Api.Models;

namespace ErrorHandlingSample.Api.Repositories;

public class InMemoryTodoRepository : ITodoRepository
{
    private readonly ConcurrentDictionary<int, TodoItem> _store = new();
    private int _nextId = 0;

    public InMemoryTodoRepository()
    {
        // seed with a couple items
        Create(new TodoItem { Title = "Buy milk", Description = "2 liters", IsComplete = false });
        Create(new TodoItem { Title = "Walk dog", Description = "Evening", IsComplete = true });
    }

    public IEnumerable<TodoItem> GetAll() => _store.Values.OrderBy(t => t.Id);

    public TodoItem? Get(int id) => _store.TryGetValue(id, out var item) ? item : null;

    public TodoItem Create(TodoItem item)
    {
        var id = Interlocked.Increment(ref _nextId);
        item.Id = id;
        _store[id] = item;
        return item;
    }

    public bool Update(int id, TodoItem item)
    {
        if (!_store.ContainsKey(id)) return false;
        item.Id = id;
        _store[id] = item;
        return true;
    }

    public bool Delete(int id) => _store.TryRemove(id, out _);
}
