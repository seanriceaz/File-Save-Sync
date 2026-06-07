using FileSaveSync.Core;
using Xunit;

namespace FileSaveSync.Core.Tests;

public class CurrentFolderStoreTests
{
    [Fact]
    public void SetCurrentFolder_SetsCurrentAndReturnsTrueOnChange()
    {
        var store = new CurrentFolderStore();

        Assert.True(store.SetCurrentFolder(@"C:\Projects\ClientA"));
        Assert.Equal(@"C:\Projects\ClientA", store.CurrentFolder);
    }

    [Fact]
    public void SetCurrentFolder_SameFolder_ReturnsFalse()
    {
        var store = new CurrentFolderStore();
        store.SetCurrentFolder(@"C:\Projects\ClientA");

        // Same path with trailing slash + different case is still "no change".
        Assert.False(store.SetCurrentFolder(@"c:\projects\clienta\"));
    }

    [Fact]
    public void SetCurrentFolder_BlankIsIgnored()
    {
        var store = new CurrentFolderStore();
        store.SetCurrentFolder(@"C:\Projects\ClientA");

        Assert.False(store.SetCurrentFolder("   "));
        Assert.False(store.SetCurrentFolder(null));
        Assert.Equal(@"C:\Projects\ClientA", store.CurrentFolder);
    }

    [Fact]
    public void Recent_DedupesAndPromotesNewestFirst()
    {
        var store = new CurrentFolderStore();
        store.SetCurrentFolder(@"C:\A");
        store.SetCurrentFolder(@"C:\B");
        store.SetCurrentFolder(@"C:\A"); // revisit A

        Assert.Equal(new[] { @"C:\A", @"C:\B" }, store.RecentFolders);
    }

    [Fact]
    public void Recent_IsCappedAtMax()
    {
        var store = new CurrentFolderStore();
        for (int i = 0; i < CurrentFolderStore.MaxRecent + 5; i++)
            store.SetCurrentFolder($@"C:\Folder{i}");

        Assert.Equal(CurrentFolderStore.MaxRecent, store.RecentFolders.Count);
        // Newest is first.
        Assert.Equal($@"C:\Folder{CurrentFolderStore.MaxRecent + 4}", store.RecentFolders[0]);
    }

    [Fact]
    public void CurrentFolderChanged_FiresWithNewValue()
    {
        var store = new CurrentFolderStore();
        string? observed = null;
        store.CurrentFolderChanged += v => observed = v;

        store.SetCurrentFolder(@"C:\X");

        Assert.Equal(@"C:\X", observed);
    }

    [Fact]
    public void RoundTripsThroughAppState()
    {
        var store = new CurrentFolderStore();
        store.SetCurrentFolder(@"C:\A");
        store.SetCurrentFolder(@"C:\B");

        var rehydrated = new CurrentFolderStore(store.ToState());

        Assert.Equal(@"C:\B", rehydrated.CurrentFolder);
        Assert.Equal(new[] { @"C:\B", @"C:\A" }, rehydrated.RecentFolders);
    }
}
