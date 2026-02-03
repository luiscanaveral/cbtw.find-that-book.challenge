namespace FindThatBook.Services;

public interface IMarkovChainService
{
    Task<List<string>> GetNextWordAsync(string currentWord);
}
