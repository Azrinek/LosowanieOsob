using System.Diagnostics;
using LosowanieOsob.Models;

namespace LosowanieOsob.Services;

public class TxtClassStorageService
{
    private readonly string _classesDirectory;

    public TxtClassStorageService()
    {
        _classesDirectory = Path.Combine(FileSystem.AppDataDirectory, "classes");
        try
        {
            Directory.CreateDirectory(_classesDirectory);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error creating directory: {ex.Message}");
        }
    }

    public IEnumerable<string> GetClassNames()
    {
        try
        {
            return Directory
                .GetFiles(_classesDirectory, "*.txt")
                .Select(path => Path.GetFileNameWithoutExtension(path) ?? string.Empty)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .OrderBy(name => name);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error getting class names: {ex.Message}");
            return Enumerable.Empty<string>();
        }
    }

    public ClassroomList LoadClass(string className)
    {
        var path = GetPathForClass(className);
        var classroom = new ClassroomList { ClassName = className };

        try
        {
            if (!File.Exists(path))
            {
                return classroom;
            }

            var lines = File.ReadAllLines(path);
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var parts = line.Split('|');
                if (parts.Length < 2)
                {
                    continue;
                }

                _ = int.TryParse(parts[0], out var number);
                var fullName = parts[1];

                classroom.Students.Add(new Student
                {
                    Number = number,
                    FullName = fullName
                });
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error loading class {className}: {ex.Message}");
        }

        return classroom;
    }

    public void SaveClass(ClassroomList classroom)
    {
        ArgumentNullException.ThrowIfNull(classroom);

        var path = GetPathForClass(classroom.ClassName);
        var lines = new List<string>();

        foreach (var student in classroom.Students.OrderBy(s => s.Number))
        {
            lines.Add($"{student.Number}|{student.FullName}");
        }

        try
        {
            File.WriteAllLines(path, lines);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error saving class {classroom.ClassName}: {ex.Message}");
            throw new InvalidOperationException($"Nie udało się zapisać klasy.", ex);
        }
    }

    private string GetPathForClass(string className)
    {
        if (string.IsNullOrWhiteSpace(className))
        {
            throw new InvalidOperationException("Nazwa klasy nie moze byc pusta.");
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        var safeName = new string(className.Select(ch => invalidChars.Contains(ch) ? '_' : ch).ToArray());
        return Path.Combine(_classesDirectory, $"{safeName}.txt");
    }
}
