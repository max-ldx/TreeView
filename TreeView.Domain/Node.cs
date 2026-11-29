namespace TreeView.Domain;

public class Node
{
    public int Id { get; set; }

    public int? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<Node> Children = [];
}