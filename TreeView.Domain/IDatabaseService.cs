namespace TreeView.Domain;

public interface IDatabaseService
{
    Task EnsureInitializedAsync(CancellationToken cancellationToken);
    Task<bool> GetTree(CancellationToken cancellationToken);
}