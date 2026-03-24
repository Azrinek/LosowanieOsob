using LosowanieOsob.Models;
using LosowanieOsob.Services;

namespace LosowanieOsob.Views;

public partial class MainPage : ContentPage
{
    private readonly TxtClassStorageService _storageService = new();
    private readonly Random _random = new();
    private ClassroomList _currentClassroom = new();

    public ClassroomList CurrentClassroom
    {
        get => _currentClassroom;
        private set
        {
            _currentClassroom = value;
            OnPropertyChanged(nameof(CurrentClassroom));
        }
    }

    public MainPage()
    {
        InitializeComponent();
        DrawStudentButton.Clicked += OnDrawStudentClicked;
        BindingContext = this;
        InitializeStartupState();
    }

    private async void OnCreateOrSwitchClassClicked(object sender, EventArgs e)
    {
        var className = NewClassEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(className))
        {
            await DisplayAlert("Blad", "Podaj nazwe klasy.", "OK");
            return;
        }

        CurrentClassroom = _storageService.LoadClass(className);
        ResultLabel.Text = $"Aktywna klasa: {CurrentClassroom.ClassName}";
        _storageService.SaveClass(CurrentClassroom);
        RefreshClassPicker(CurrentClassroom.ClassName);
        NewClassEntry.Text = string.Empty;
    }

    private async void OnLoadClassClicked(object sender, EventArgs e)
    {
        var className = ClassPicker.SelectedItem as string;
        if (string.IsNullOrWhiteSpace(className))
        {
            className = _storageService.GetClassNames().FirstOrDefault();
            if (string.IsNullOrWhiteSpace(className))
            {
                await DisplayAlert("Blad", "Brak klas do wczytania. Najpierw utworz klase.", "OK");
                return;
            }
        }

        CurrentClassroom = _storageService.LoadClass(className);
        ResultLabel.Text = $"Wczytano klase: {CurrentClassroom.ClassName}";
        RefreshClassPicker(CurrentClassroom.ClassName);
    }

    private async void OnSaveClassClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CurrentClassroom.ClassName))
        {
            await DisplayAlert("Blad", "Najpierw utworz lub wczytaj klase.", "OK");
            return;
        }

        _storageService.SaveClass(CurrentClassroom);
        RefreshClassPicker(CurrentClassroom.ClassName);
        await DisplayAlert("OK", $"Zapisano klase {CurrentClassroom.ClassName} do pliku TXT.", "OK");
    }

    private async void OnAddStudentClicked(object sender, EventArgs e)
    {
        if (!EnsureActiveClass())
        {
            await DisplayAlert("Blad", "Najpierw utworz lub wczytaj klase.", "OK");
            return;
        }

        if (!int.TryParse(StudentNumberEntry.Text, out var number) || number <= 0)
        {
            await DisplayAlert("Blad", "Numer ucznia musi byc liczba dodatnia.", "OK");
            return;
        }

        if (CurrentClassroom.Students.Any(s => s.Number == number))
        {
            await DisplayAlert("Blad", $"Numer {number} juz istnieje w tej klasie. Podaj inny numer.", "OK");
            return;
        }

        var fullName = StudentNameEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            await DisplayAlert("Blad", "Podaj imie i nazwisko ucznia.", "OK");
            return;
        }

        CurrentClassroom.Students.Add(new Student
        {
            Number = number,
            FullName = fullName
        });

        StudentNumberEntry.Text = string.Empty;
        StudentNameEntry.Text = string.Empty;
    }

    private void OnDeleteStudentClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Student student)
        {
            CurrentClassroom.Students.Remove(student);
        }
    }

    private async void OnDrawStudentClicked(object? sender, EventArgs e)
    {
        try
        {
            if (!EnsureActiveClassForDraw())
            {
                await DisplayAlert("Blad", "Najpierw utworz lub wczytaj klase.", "OK");
                ResultLabel.Text = "Brak aktywnej klasy.";
                return;
            }

            if (CurrentClassroom.Students.Count == 0)
            {
                await DisplayAlert("Brak uczniow", "Ta klasa nie ma jeszcze uczniow.", "OK");
                ResultLabel.Text = "Brak uczniow do losowania.";
                return;
            }

            var candidates = CurrentClassroom.Students.ToList();

            var winner = candidates[_random.Next(candidates.Count)];
            ResultLabel.Text = $"Wylosowano: {winner.Number}. {winner.FullName}";
        }
        catch (Exception ex)
        {
            ResultLabel.Text = $"Blad losowania: {ex.Message}";
            await DisplayAlert("Blad", $"Nie udalo sie wylosowac ucznia: {ex.Message}", "OK");
        }
    }

    private void RefreshClassPicker(string? selectedClass = null)
    {
        var classNames = _storageService.GetClassNames().ToList();

        if (!string.IsNullOrWhiteSpace(selectedClass) && !classNames.Contains(selectedClass))
        {
            classNames.Add(selectedClass);
            classNames = classNames.OrderBy(name => name).ToList();
        }

        ClassPicker.ItemsSource = classNames;

        if (!string.IsNullOrWhiteSpace(selectedClass) && classNames.Contains(selectedClass))
        {
            ClassPicker.SelectedItem = selectedClass;
            return;
        }

        if (classNames.Count > 0)
        {
            ClassPicker.SelectedItem = classNames[0];
        }
    }

    private void InitializeStartupState()
    {
        RefreshClassPicker();
        var firstClass = _storageService.GetClassNames().FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(firstClass))
        {
            CurrentClassroom = _storageService.LoadClass(firstClass);
            ResultLabel.Text = $"Wczytano klase: {CurrentClassroom.ClassName}";
            RefreshClassPicker(CurrentClassroom.ClassName);
        }
        else
        {
            ResultLabel.Text = "Utworz klase, aby rozpoczac prace.";
        }
    }

    private bool EnsureActiveClass()
    {
        if (!string.IsNullOrWhiteSpace(CurrentClassroom.ClassName))
        {
            return true;
        }

        var selectedClass = ClassPicker.SelectedItem as string;
        if (string.IsNullOrWhiteSpace(selectedClass))
        {
            return false;
        }

        CurrentClassroom = _storageService.LoadClass(selectedClass);
        ResultLabel.Text = $"Aktywna klasa: {CurrentClassroom.ClassName}";
        RefreshClassPicker(CurrentClassroom.ClassName);
        return true;
    }

    private bool EnsureActiveClassForDraw()
    {
        if (!string.IsNullOrWhiteSpace(CurrentClassroom.ClassName))
        {
            return true;
        }

        var selectedClass = ClassPicker.SelectedItem as string;
        if (!string.IsNullOrWhiteSpace(selectedClass))
        {
            CurrentClassroom = _storageService.LoadClass(selectedClass);
            RefreshClassPicker(CurrentClassroom.ClassName);
            return true;
        }

        var newClassName = NewClassEntry.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(newClassName))
        {
            CurrentClassroom = _storageService.LoadClass(newClassName);
            RefreshClassPicker(CurrentClassroom.ClassName);
            return true;
        }

        return false;
    }
}
