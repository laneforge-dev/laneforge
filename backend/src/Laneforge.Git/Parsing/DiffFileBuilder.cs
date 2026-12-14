namespace Laneforge.Git.Parsing;

internal sealed class DiffFileBuilder
{
    private readonly List<DiffFile> _files = [];
    private string? _path;
    private GitChangeKind _kind;
    private int _additions;
    private int _deletions;
    private bool _binary;
    private List<GitLineRange> _hunks = [];

    public bool HasFile => _path is not null;

    public void Start(string path)
    {
        Flush();
        _path = path;
        _kind = GitChangeKind.Modified;
        _additions = 0;
        _deletions = 0;
        _binary = false;
        _hunks = [];
    }

    public void Kind(GitChangeKind kind) => _kind = kind;

    public void Binary() => _binary = true;

    public void Hunk(GitLineRange range, int additions, int deletions)
    {
        _hunks.Add(range);
        _additions += additions;
        _deletions += deletions;
    }

    public IReadOnlyList<DiffFile> Complete()
    {
        Flush();
        return _files;
    }

    public IReadOnlyList<GitFileDiff> CompletePublic()
    {
        Flush();
        var result = new GitFileDiff[_files.Count];
        for (var index = 0; index < _files.Count; index++)
        {
            result[index] = _files[index].ToPublic();
        }

        return result;
    }

    private void Flush()
    {
        if (_path is not null)
        {
            _files.Add(new DiffFile(_path, _kind, _additions, _deletions, _hunks, _binary));
        }

        _path = null;
    }
}
