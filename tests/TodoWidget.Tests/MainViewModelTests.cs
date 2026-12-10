using TodoWidget.Models;
using TodoWidget.ViewModels;

namespace TodoWidget.Tests;

public class MainViewModelTests
{
    [Fact]
    public void EmptyState_ShowsOnlyAllAndImportInSidebar()
    {
        var vm = new MainViewModel();

        Assert.True(vm.IsEmpty);
        Assert.False(vm.HasAnyItems);
        Assert.False(vm.ShowMarkAllDone);
        Assert.False(vm.ShowFilterTabs);
        Assert.False(vm.ShowFinishAll);
        Assert.False(vm.ShowClearCompleted);
        Assert.False(vm.ShowClearAll);
        Assert.False(vm.ShowExportData);
        Assert.Equal(string.Empty, vm.RemainingText);
    }

    [Fact]
    public void ActiveItemsOnly_ShowsFinishAllClearAllExport_HidesCompletedControls()
    {
        var vm = new MainViewModel();
        vm.NewItemText = "Do math homework";
        Assert.True(vm.AddNewItem());
        vm.NewItemText = "Do English homework";
        Assert.True(vm.AddNewItem());

        Assert.False(vm.IsEmpty);
        Assert.True(vm.ShowMarkAllDone);
        Assert.False(vm.ShowFilterTabs);
        Assert.True(vm.ShowFinishAll);
        Assert.False(vm.ShowClearCompleted);
        Assert.True(vm.ShowClearAll);
        Assert.True(vm.ShowExportData);
        Assert.Equal("2 items remaining", vm.RemainingText);
        Assert.Equal(string.Empty, vm.NewItemText);
    }

    [Fact]
    public void MixedActiveAndCompleted_ShowsFullSidebarMenu()
    {
        var vm = new MainViewModel();
        vm.NewItemText = "Task 1";
        vm.AddNewItem();
        vm.NewItemText = "Task 2";
        vm.AddNewItem();

        vm.ToggleItem(vm.VisibleItems[0].Id);

        Assert.True(vm.ShowFilterTabs);
        Assert.True(vm.ShowFinishAll);
        Assert.True(vm.ShowClearCompleted);
        Assert.Equal("1 items remaining", vm.RemainingText);

        vm.ActiveFilter = TodoFilter.Completed;
        Assert.Single(vm.VisibleItems);
        Assert.True(vm.IsCompletedSelected);

        vm.ActiveFilter = TodoFilter.InProgress;
        Assert.Single(vm.VisibleItems);
        Assert.True(vm.IsInProgressSelected);
    }

    [Fact]
    public void ClearCompleted_ResetsFilterToAllAndUpdatesState()
    {
        var vm = new MainViewModel();
        vm.NewItemText = "Done task";
        vm.AddNewItem();
        vm.NewItemText = "Open task";
        vm.AddNewItem();

        vm.ToggleItem(vm.VisibleItems[0].Id);
        vm.ActiveFilter = TodoFilter.Completed;
        vm.ClearCompleted();

        Assert.Equal(TodoFilter.All, vm.ActiveFilter);
        Assert.Single(vm.VisibleItems);
        Assert.Equal("Open task", vm.VisibleItems[0].Text);
        Assert.False(vm.ShowClearCompleted);
    }

    [Fact]
    public void InlineEdit_TaskAndSlogan_CommitAndCancelWork()
    {
        var vm = new MainViewModel();
        vm.NewItemText = "Initial task";
        vm.AddNewItem();

        var item = vm.VisibleItems[0];
        vm.BeginEditItem(item);
        item.EditBuffer = "Edited task";
        vm.CommitEditItem(item);
        Assert.Equal("Edited task", vm.VisibleItems[0].Text);

        vm.BeginEditSlogan();
        vm.SloganEditBuffer = "Custom Slogan!";
        vm.CancelEditSlogan();
        Assert.Equal(TodoState.DefaultSlogan, vm.Slogan);

        vm.BeginEditSlogan();
        vm.SloganEditBuffer = "Focus Mode";
        vm.CommitEditSlogan();
        Assert.Equal("Focus Mode", vm.Slogan);
    }

    [Fact]
    public void ImportContent_AddsItemsAndRefreshesView()
    {
        var vm = new MainViewModel();
        var added = vm.ImportContent("[x] Imported done\n[ ] Imported open", ".txt");

        Assert.Equal(2, added);
        Assert.Equal(2, vm.VisibleItems.Count);
        Assert.Equal("1 items remaining", vm.RemainingText);
        Assert.True(vm.ShowFilterTabs);
    }
}
