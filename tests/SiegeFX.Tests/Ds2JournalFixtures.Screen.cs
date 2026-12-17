using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

internal static partial class Ds2JournalFixtures
{
    internal static Ds2JournalScreen NewScreen()
    {
        var docs = new Dictionary<string, Ds2PanelDocument>(StringComparer.OrdinalIgnoreCase);
        void Add(string path, string gas)
        {
            var lib = Ds2PanelLibrary.FromSources(new[] { gas });
            docs[path] = lib.LoadText(gas, path);
        }
        Add(Book, JournalGas());
        Add(QuestBook, QuestBookGas());
        Add(Handbook, LibraryGas("handbook"));
        Add(Summary, SummaryGas());
        Add(Tasks, TasksGas());
        Add(TaskList, TaskListGas());
        Add(Stats, StatsGas());
        Add(HandbookPage, HandbookPageGas());
        return new Ds2JournalScreen(path =>
            docs.TryGetValue(path, out var doc) ? doc : null);
    }

}
