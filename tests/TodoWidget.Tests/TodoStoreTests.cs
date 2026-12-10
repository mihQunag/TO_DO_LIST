using TodoWidget.Models;
using TodoWidget.Services;

namespace TodoWidget.Tests;

public class TodoStoreTests
{
    [Fact]
    public void Add_TrimsWhitespace_AndIgnoresBlank()
    {
        var store = new TodoStore();

        Assert.Null(store.Add("   "));
        Assert.Null(store.Add(null));
        var item = store.Add("  Do math homework  ");

        Assert.NotNull(item);
        Assert.Equal("Do math homework", item!.Text);
        Assert.False(item.IsCompleted);
        Assert.Equal(1, store.TotalCount);
        Assert.Equal(1, store.RemainingCount);
    }

    [Fact]
    public void Toggle_FlipsCompletionAndUpdatesCounts()
    {
        var store = new TodoStore();
        var item = store.Add("Read book")!;

        Assert.True(store.Toggle(item.Id));
        Assert.True(item.IsCompleted);
        Assert.Equal(0, store.RemainingCount);
        Assert.Equal(1, store.CompletedCount);

        Assert.True(store.Toggle(item.Id));
        Assert.False(item.IsCompleted);
        Assert.Equal(1, store.RemainingCount);
        Assert.Equal(0, store.CompletedCount);
    }

    [Fact]
    public void Edit_UpdatesText_AndRejectsBlank()
    {
        var store = new TodoStore();
        var item = store.Add("Old task")!;

        Assert.False(store.Edit(item.Id, "   "));
        Assert.Equal("Old task", item.Text);

        Assert.True(store.Edit(item.Id, "  Updated task  "));
        Assert.Equal("Updated task", item.Text);
    }

    [Fact]
    public void Delete_RemovesTargetItem()
    {
        var store = new TodoStore();
        var first = store.Add("First")!;
        var second = store.Add("Second")!;

        Assert.True(store.Delete(first.Id));
        Assert.False(store.Delete("missing-id"));
        Assert.Single(store.Items);
        Assert.Equal(second.Id, store.Items[0].Id);
    }

    [Fact]
    public void Reorder_MovesItemToTargetPosition()
    {
        var store = new TodoStore();
        var a = store.Add("A")!;
        var b = store.Add("B")!;
        var c = store.Add("C")!;

        Assert.True(store.Reorder(c.Id, a.Id));
        Assert.Equal(new[] { "C", "A", "B" }, store.Items.Select(i => i.Text));

        Assert.False(store.Reorder(a.Id, a.Id));
        Assert.False(store.Reorder("missing", a.Id));
    }

    [Fact]
    public void MarkAllDone_ClearCompleted_ClearAll_WorkAsExpected()
    {
        var store = new TodoStore();
        var a = store.Add("Task A")!;
        store.Add("Task B");

        store.Toggle(a.Id);
        Assert.Equal(1, store.ClearCompleted());
        Assert.Single(store.Items);
        Assert.Equal("Task B", store.Items[0].Text);

        Assert.True(store.MarkAllDone());
        Assert.False(store.MarkAllDone());
        Assert.Equal(0, store.RemainingCount);

        Assert.Equal(1, store.ClearAll());
        Assert.Empty(store.Items);
    }

    [Fact]
    public void GetFiltered_ReturnsExpectedSubset()
    {
        var store = new TodoStore();
        var done = store.Add("Done")!;
        var active = store.Add("Active")!;
        store.Toggle(done.Id);

        Assert.Equal(2, store.GetFiltered(TodoFilter.All).Count);
        Assert.Single(store.GetFiltered(TodoFilter.InProgress), i => i.Id == active.Id);
        Assert.Single(store.GetFiltered(TodoFilter.Completed), i => i.Id == done.Id);
    }

    [Fact]
    public void SetSlogan_FallsBackToDefaultWhenBlank()
    {
        var store = new TodoStore();
        store.SetSlogan("  Focus Today  ");
        Assert.Equal("Focus Today", store.Slogan);

        store.SetSlogan("   ");
        Assert.Equal(TodoState.DefaultSlogan, store.Slogan);
    }
}
