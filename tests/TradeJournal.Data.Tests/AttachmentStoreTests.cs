using TradeJournal.Core.Demo;

namespace TradeJournal.Data.Tests;

public class AttachmentStoreTests
{
    private static string WriteFile(string folder, string name, byte[] content)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, content);
        return path;
    }

    [Fact]
    public async Task Same_image_on_two_trades_is_stored_once_and_removed_with_the_last_reference()
    {
        await using var j = await TempJournal.CreateAsync();
        var trades = DemoJournal.Generate(2);
        await j.Trades.AddAsync(trades);
        var store = new AttachmentStore(j.Database, Path.Combine(j.Folder, "attachments"));
        var png = WriteFile(j.Folder, "chart.PNG", [0x89, 0x50, 0x4E, 0x47, 1, 2, 3]);

        var a = await store.AddAsync(trades[0].Id, png);
        var b = await store.AddAsync(trades[1].Id, png);
        Assert.Equal(a.StoredName, b.StoredName);
        Assert.EndsWith(".png", a.StoredName, StringComparison.Ordinal);
        Assert.Equal("chart.PNG", a.OriginalName);
        Assert.Single(Directory.GetFiles(store.Folder));

        var loaded = await j.Trades.GetAsync(trades[0].Id);
        Assert.Single(loaded!.Attachments);

        await store.RemoveAsync(a.Id);
        Assert.True(File.Exists(store.PathOf(b)));
        await store.RemoveAsync(b.Id);
        Assert.False(File.Exists(store.PathOf(b)));
        await store.RemoveAsync(999);
    }

    [Fact]
    public async Task Deleting_a_trade_cascades_its_attachment_rows()
    {
        await using var j = await TempJournal.CreateAsync();
        var t = DemoJournal.Generate(1)[0];
        await j.Trades.AddAsync([t]);
        var store = new AttachmentStore(j.Database, Path.Combine(j.Folder, "att"));
        await store.AddAsync(t.Id, WriteFile(j.Folder, "x.jpg", [1, 2, 3]));
        await j.Trades.DeleteAsync(t.Id);
        await using var ctx = j.Database.CreateContext();
        Assert.Empty(ctx.Attachments);
    }

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("payload.exe")]
    [InlineData("vector.svg")]
    public async Task Non_images_are_refused(string name)
    {
        await using var j = await TempJournal.CreateAsync();
        var t = DemoJournal.Generate(1)[0];
        await j.Trades.AddAsync([t]);
        var store = new AttachmentStore(j.Database, Path.Combine(j.Folder, "att"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddAsync(t.Id, WriteFile(j.Folder, name, [1])));
    }

    [Fact]
    public async Task Missing_file_and_missing_trade_are_reported()
    {
        await using var j = await TempJournal.CreateAsync();
        var store = new AttachmentStore(j.Database, Path.Combine(j.Folder, "att"));
        await Assert.ThrowsAsync<FileNotFoundException>(() => store.AddAsync(Guid.NewGuid(), Path.Combine(j.Folder, "nope.png")));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => store.AddAsync(Guid.NewGuid(), WriteFile(j.Folder, "a.png", [1])));
    }
}
