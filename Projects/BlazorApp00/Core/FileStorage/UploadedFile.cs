namespace FileStorage;

public sealed record UploadedFile(string Url, string Name, long Size);
public sealed record SelectedFile(string Id, string Name, long Size, string Type, string? Preview);
