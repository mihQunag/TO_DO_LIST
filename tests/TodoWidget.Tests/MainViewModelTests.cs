using TodoWidget.Models;
using TodoWidget.Services;
using TodoWidget.ViewModels;

namespace TodoWidget.Tests;

public class MainViewModelTests
{
    [Fact]
    public void EmptyState_StartsInListViewWithEmptyRemainingText()
    {
        var vm = new MainViewModel();

        Assert.True(vm.IsEmpty);
        Assert.False(vm.HasAnyItems);
        Assert.True(vm.IsListView);
        Assert.False(vm.IsStatsView);
        Assert.Equal(string.Empty, vm.RemainingText);
    }

    [Fact]
    public void AddAndToggleItem_UpdatesRemainingTextAndStatsCounts()
    {
        var fixedDay = new DateOnly(2026, 12, 10);
        var store = new TodoStore(todayProvider: () => fixedDay);
        var vm = new MainViewModel(store);

        vm.NewItemText = "Do math homework";
        Assert.True(vm.AddNewItem());
        vm.NewItemText = "Do English homework";
        Assert.True(vm.AddNewItem());

        Assert.Equal("2 items remaining", vm.RemainingText);
        Assert.Equal(string.Empty, vm.NewItemText);

        vm.ToggleItem(vm.VisibleItems[0].Id);
        Assert.Equal("1 items remaining", vm.RemainingText);
        Assert.Equal(1, vm.CompletedTodayCount);
        Assert.Equal(1, vm.CompletedLast7DaysCount);
    }

    [Fact]
    public void ToggleStatsView_SwitchesBetweenListAndSevenDayChart()
    {
        var fixedDay = new DateOnly(2026, 12, 10);
        var state = new TodoState
        {
            DailyCompletionHistory =
            {
                ["2026-12-09"] = 3,
                ["2026-12-10"] = 2
            }
        };
        var vm = new MainViewModel(new TodoStore(state, () => fixedDay));

        Assert.True(vm.IsListView);
        vm.ToggleStatsView();

        Assert.True(vm.IsStatsView);
        Assert.False(vm.IsListView);
        Assert.Equal(7, vm.DailyStats.Count);
        Assert.Equal(2, vm.CompletedTodayCount);
        Assert.Equal(5, vm.CompletedLast7DaysCount);
        Assert.Contains("Today: 2", vm.StatsSummaryText);
        Assert.Contains("Last 7 days: 5", vm.StatsSummaryText);

        vm.ToggleStatsView();
        Assert.True(vm.IsListView);
        Assert.False(vm.IsStatsView);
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
    public void ReorderAndDelete_UpdateVisibleItems()
    {
        var vm = new MainViewModel();
        vm.NewItemText = "First";
        vm.AddNewItem();
        vm.NewItemText = "Second";
        vm.AddNewItem();

        var firstId = vm.VisibleItems[0].Id;
        var secondId = vm.VisibleItems[1].Id;

        vm.ReorderItems(secondId, firstId);
        Assert.Equal("Second", vm.VisibleItems[0].Text);

        vm.DeleteItem(secondId);
        Assert.Single(vm.VisibleItems);
        Assert.Equal("First", vm.VisibleItems[0].Text);
    }

    [Fact]
    public void CheckDailyReset_ClearsVisibleItemsAndRefreshesStatsOnNewDay()
    {
        var currentDay = new DateOnly(2026, 12, 14);
        var store = new TodoStore(todayProvider: () => currentDay);
        var vm = new MainViewModel(store);

        vm.NewItemText = "Today task";
        vm.AddNewItem();
        vm.ToggleItem(vm.VisibleItems[0].Id);
        Assert.Equal(1, vm.CompletedTodayCount);
        Assert.False(vm.CheckDailyReset());

        currentDay = new DateOnly(2026, 12, 15);
        Assert.True(vm.CheckDailyReset());
        Assert.True(vm.IsEmpty);
        Assert.Empty(vm.VisibleItems);
        Assert.Equal(0, vm.CompletedTodayCount);
        Assert.Equal(1, vm.CompletedLast7DaysCount);
        Assert.False(vm.CheckDailyReset());
    }
}
