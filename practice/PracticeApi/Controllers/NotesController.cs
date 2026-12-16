using Microsoft.AspNetCore.Mvc;
using PracticeApi.Contracts;

namespace PracticeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotesController : ControllerBase
{
    private static readonly List<Note> _notes = new()
    {
        new(1, "Разобраться с контроллерами", false)
    };

    [HttpGet]
    public ActionResult<IEnumerable<Note>> GetAll([FromQuery] bool? isDone, [FromQuery] string? search)
    {
        IEnumerable<Note> query = _notes;

        if (isDone.HasValue)
            query = query.Where(n => n.IsDone == isDone.Value);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(n => n.Title.Contains(search, StringComparison.OrdinalIgnoreCase));

        return Ok(query.ToList());
    }

    [HttpGet("{id:int}")]
    public ActionResult<Note> GetById(int id)
    {
        var note = _notes.FirstOrDefault(n => n.Id == id);
        return note is null ? NotFound() : Ok(note);
    }

    [HttpPost]
    public ActionResult<Note> Create([FromBody] CreateNoteRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest("Поле Title не может быть пустым");

        var nextId = _notes.Count == 0 ? 1 : _notes.Max(n => n.Id) + 1;
        var note = new Note(nextId, req.Title.Trim(), false);
        _notes.Add(note);
        return CreatedAtAction(nameof(GetById), new { id = note.Id }, note);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Note> Update(int id, [FromBody] UpdateNoteRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest("Поле Title не может быть пустым");

        var index = _notes.FindIndex(n => n.Id == id);
        if (index == -1) return NotFound();

        var updated = new Note(id, req.Title.Trim(), req.IsDone);
        _notes[index] = updated;
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var note = _notes.FirstOrDefault(n => n.Id == id);
        if (note is null) return NotFound();

        _notes.Remove(note);
        return NoContent();
    }
}