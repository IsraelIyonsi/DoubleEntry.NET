using static DoubleEntry.Tests.Fixtures;

namespace DoubleEntry.Tests;

public class JournalStoreTests
{
    [Fact]
    public void Appends_enumerates_in_order_and_looks_up()
    {
        IJournalStore store = new InMemoryJournalStore();
        store.Append(Sale("a", 1, 1, "ka"));
        store.Append(Sale("b", 1, 2));
        store.Append(Sale("c", 1, 3, "kc"));
        Assert.Equal(new[] { "a", "b", "c" }, store.Enumerate().Select(e => e.EntryId));
        Assert.Equal("c", store.FindByIdempotencyKey("kc")!.EntryId);
        Assert.Equal("b", store.Find("b")!.EntryId);
        Assert.Null(store.Find("zzz"));
        Assert.Null(store.FindByIdempotencyKey("zzz"));
    }

    [Fact]
    public void Store_enforces_unique_ids_and_keys()
    {
        var store = new InMemoryJournalStore();
        store.Append(Sale("a", 1, 1, "ka"));
        Assert.Throws<DuplicateEntryException>(() => store.Append(Sale("a", 1, 1)));
        Assert.Throws<DuplicateEntryException>(() => store.Append(Sale("z", 1, 1, "ka")));
        Assert.Single(store.Enumerate());
        Assert.Null(store.Find("z"));
    }

    [Fact]
    public void Enumeration_is_a_snapshot()
    {
        var store = new InMemoryJournalStore();
        store.Append(Sale("a", 1, 1));
        var snapshot = store.Enumerate();
        store.Append(Sale("b", 1, 1));
        Assert.Single(snapshot);
    }

    [Fact]
    public void Null_append_throws() =>
        Assert.Throws<ArgumentNullException>(() => new InMemoryJournalStore().Append(null!));
}
