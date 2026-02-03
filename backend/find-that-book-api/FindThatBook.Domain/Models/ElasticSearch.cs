namespace FindThatBook.Domain.Models;

public class SearchDocument
{
    public string Id { get; set; }           // "book_123", "author_456"
    public string Text { get; set; }         // Title or author name
    public string Type { get; set; }         // "book" | "author"
    public int Popularity { get; set; }      // Ranking boost
}