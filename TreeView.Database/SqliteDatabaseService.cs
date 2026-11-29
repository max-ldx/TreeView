using Microsoft.Data.Sqlite;
using TreeView.Domain;

namespace TreeView.Database;

public class SqliteDatabaseService(string connectionString) : IDatabaseService
{
    public async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);

        await using var createTableCommand = connection.CreateCommand();
        createTableCommand.CommandText = """
                                             CREATE TABLE IF NOT EXISTS Nodes (
                                                 Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                                 ParentId INTEGER NULL,
                                                 Name TEXT NOT NULL,
                                                 FOREIGN KEY (ParentId) REFERENCES Nodes(Id)
                                             );
                                         """;
        await createTableCommand.ExecuteNonQueryAsync(cancellationToken);

        await using var createIndexCommand = connection.CreateCommand();
        createIndexCommand.CommandText = "CREATE INDEX IF NOT EXISTS IX_Nodes_ParentId ON Nodes(ParentId);";
        await createIndexCommand.ExecuteNonQueryAsync(cancellationToken);

        await using var checkCommand = connection.CreateCommand();
        checkCommand.CommandText = "SELECT COUNT(*) FROM Nodes;";
        var count = (long)(await checkCommand.ExecuteScalarAsync(cancellationToken) ?? 0L);

        if (count == 0)
        {
            await using var insertCommand = connection.CreateCommand();
            insertCommand.CommandText = """
                                            -- Niveau 0 : Racine Unix
                                            INSERT INTO Nodes (ParentId, Name) VALUES (NULL, '/'); -- ID 1

                                            -- Niveau 1 : Dossiers principaux du système
                                            INSERT INTO Nodes (ParentId, Name) VALUES (1, 'home'); -- ID 2
                                            INSERT INTO Nodes (ParentId, Name) VALUES (1, 'etc');  -- ID 3
                                            INSERT INTO Nodes (ParentId, Name) VALUES (1, 'var');  -- ID 4
                                            INSERT INTO Nodes (ParentId, Name) VALUES (1, 'usr');  -- ID 5

                                            -- Niveau 2 : Enfants de 'home', 'etc', 'var'
                                            INSERT INTO Nodes (ParentId, Name) VALUES (2, 'alice'); -- ID 6
                                            INSERT INTO Nodes (ParentId, Name) VALUES (2, 'bob');   -- ID 7
                                            INSERT INTO Nodes (ParentId, Name) VALUES (3, 'nginx'); -- ID 8
                                            INSERT INTO Nodes (ParentId, Name) VALUES (3, 'ssh');   -- ID 9
                                            INSERT INTO Nodes (ParentId, Name) VALUES (4, 'log');   -- ID 10
                                            INSERT INTO Nodes (ParentId, Name) VALUES (4, 'www');   -- ID 11

                                            -- Niveau 3 : Enfants de 'alice', 'bob' et 'log'
                                            INSERT INTO Nodes (ParentId, Name) VALUES (6, 'documents'); -- ID 12
                                            INSERT INTO Nodes (ParentId, Name) VALUES (6, 'projects');  -- ID 13
                                            INSERT INTO Nodes (ParentId, Name) VALUES (7, 'downloads'); -- ID 14
                                            INSERT INTO Nodes (ParentId, Name) VALUES (7, 'music');     -- ID 15
                                            INSERT INTO Nodes (ParentId, Name) VALUES (10, 'syslog');   -- ID 16

                                            -- Niveau 4 : Enfants de 'projects' (alice) et 'music' (bob)
                                            INSERT INTO Nodes (ParentId, Name) VALUES (13, 'net');   -- ID 17
                                            INSERT INTO Nodes (ParentId, Name) VALUES (13, 'python'); -- ID 18
                                            INSERT INTO Nodes (ParentId, Name) VALUES (15, 'playlist.mp3'); -- ID 19

                                            -- Niveau 5 : Enfants de 'net'
                                            INSERT INTO Nodes (ParentId, Name) VALUES (17, 'blazor_app'); -- ID 20
                                            INSERT INTO Nodes (ParentId, Name) VALUES (17, 'api_service'); -- ID 21

                                            -- Niveau 6 : Enfants de 'blazor_app'
                                            INSERT INTO Nodes (ParentId, Name) VALUES (20, 'src');    -- ID 22
                                            INSERT INTO Nodes (ParentId, Name) VALUES (20, 'tests');  -- ID 23

                                            -- Niveau 7 : Enfants de 'src' et 'tests'
                                            INSERT INTO Nodes (ParentId, Name) VALUES (22, 'UI');       -- ID 24
                                            INSERT INTO Nodes (ParentId, Name) VALUES (22, 'Domain');   -- ID 25
                                            INSERT INTO Nodes (ParentId, Name) VALUES (23, 'UnitTests'); -- ID 26

                                            -- Niveau 8 : Enfants de 'UI' et 'Domain'
                                            INSERT INTO Nodes (ParentId, Name) VALUES (24, 'Components'); -- ID 27
                                            INSERT INTO Nodes (ParentId, Name) VALUES (24, 'Pages');      -- ID 28
                                            INSERT INTO Nodes (ParentId, Name) VALUES (25, 'Models');     -- ID 29
                                            INSERT INTO Nodes (ParentId, Name) VALUES (25, 'Services');   -- ID 30

                                            -- Niveau 9 : Enfants de 'Components' et 'Models'
                                            INSERT INTO Nodes (ParentId, Name) VALUES (27, 'Common');     -- ID 31
                                            INSERT INTO Nodes (ParentId, Name) VALUES (27, 'TreeView');   -- ID 32
                                            INSERT INTO Nodes (ParentId, Name) VALUES (29, 'Node.cs');    -- ID 33

                                            -- Niveau 10 : Enfants de 'TreeView' (fichiers finaux)
                                            INSERT INTO Nodes (ParentId, Name) VALUES (32, 'TreeViewNode.razor'); -- ID 34
                                            INSERT INTO Nodes (ParentId, Name) VALUES (32, 'TreeView.razor.cs');  -- ID 35
                                            INSERT INTO Nodes (ParentId, Name) VALUES (32, 'TreeView.razor.css'); -- ID 36
                                        """;
            await insertCommand.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    public async Task<Node?> GetRoot(CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);

        await using var getNodesCommand = connection.CreateCommand();
        getNodesCommand.CommandText = "SELECT Id, ParentId, Name FROM Nodes;";

        var reader = await getNodesCommand.ExecuteReaderAsync(cancellationToken);

        Dictionary<int, Node> nodes = [];

        while (await reader.ReadAsync(cancellationToken))
        {
            var node = new Node
            {
                Id = reader.GetInt32(0),
                ParentId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                Name = reader.GetString(2),
            };

            nodes.Add(node.Id, node);
        }

        Node? root = null;
        foreach (var node in nodes.Values)
        {
            if (node.ParentId is null)
            {
                root = node;
            }
            else
            {
                nodes[node.ParentId.Value].Children.Add(node);
            }
        }

        return root;
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL;";
        await command.ExecuteNonQueryAsync(cancellationToken);

        return connection;
    }
}