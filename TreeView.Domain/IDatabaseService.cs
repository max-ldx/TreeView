namespace TreeView.Domain;

public interface IDatabaseService
{
    Task EnsureInitializedAsync(CancellationToken cancellationToken);
    Task<Node?> GetRoot(CancellationToken cancellationToken);
}