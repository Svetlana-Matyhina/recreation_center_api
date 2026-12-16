namespace PracticeApi.Contracts;

public record Note(int Id, string Title, bool IsDone);
public record CreateNoteRequest(string Title);
public record UpdateNoteRequest(string Title, bool IsDone);