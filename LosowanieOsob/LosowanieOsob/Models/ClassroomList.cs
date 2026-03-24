using System.Collections.ObjectModel;

namespace LosowanieOsob.Models;

public class ClassroomList
{
    public string ClassName { get; set; } = string.Empty;

    public ObservableCollection<Student> Students { get; set; } = new();
}
