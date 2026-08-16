using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.UI.Views;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.DependencyInjection;

namespace SimpleOfflineGarageCRM.UI.ViewModels;

/// <summary>
/// ViewModel for the Templates list page.
/// </summary>
public partial class TemplateListViewModel : ViewModelBase
{
    private readonly ITemplateService _templateService;
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditTemplateCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteTemplateCommand))]
    private TemplateDto? _selectedTemplate;

    public ObservableCollection<TemplateDto> Templates { get; } = new();

    private bool HasSelectedTemplate => SelectedTemplate is not null;

    public TemplateListViewModel(ITemplateService templateService, IServiceProvider serviceProvider)
    {
        _templateService = templateService;
        _serviceProvider = serviceProvider;
        _ = LoadTemplatesAsync();
    }

    private async Task LoadTemplatesAsync(int? selectId = null)
    {
        IsLoading = true;
        try
        {
            var templates = await _templateService.GetAllAsync();
            Templates.Clear();
            foreach (var t in templates) Templates.Add(t);

            if (selectId.HasValue)
                SelectedTemplate = Templates.FirstOrDefault(t => t.Id == selectId.Value);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load templates: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task AddTemplateAsync()
    {
        var vm = _serviceProvider.GetRequiredService<TemplateDetailViewModel>();
        await vm.InitialiseAsync(null);

        var result = await DialogHost.Show(new TemplateDetailView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        try
        {
            var added = await _templateService.AddAsync(vm.ToDto());
            await LoadTemplatesAsync(added.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save template: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedTemplate))]
    private async Task EditTemplateAsync()
    {
        if (SelectedTemplate is null) return;

        var vm = _serviceProvider.GetRequiredService<TemplateDetailViewModel>();
        await vm.InitialiseAsync(SelectedTemplate);

        var result = await DialogHost.Show(new TemplateDetailView { DataContext = vm }, "RootDialog");
        if (result is not true) return;

        try
        {
            var dto = vm.ToDto();
            await _templateService.UpdateAsync(dto);
            await LoadTemplatesAsync(dto.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to update template: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedTemplate))]
    private async Task DeleteTemplateAsync()
    {
        if (SelectedTemplate is null) return;

        var confirm = MessageBox.Show(
            $"Delete template \"{SelectedTemplate.Name}\"?",
            "Delete Template", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _templateService.DeleteAsync(SelectedTemplate.Id);
            SelectedTemplate = null;
            await LoadTemplatesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to delete template: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
