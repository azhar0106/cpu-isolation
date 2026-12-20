using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CpuIsolation.Core;

namespace CpuIsolation.DesktopApp.Views;

public partial class TopologyItem(string label, string layer) : ObservableObject
{
    [ObservableProperty] private double headerHeight;
    public string Label => label;
    public string Layer => layer;
    public CpuCache[] L1 { get; init; } = [];
    public string? Details { get; init; }
    public bool IsTile => Cpu != null;
    public LogicalCpu? Cpu { get; init; }
    public CpuCache? Cache { get; init; }
    public List<TopologyItem> Children { get; } = [];
    [ObservableProperty] private bool highlighted;
}

public partial class CpuTopologyViewModel : ObservableObject
{
    [ObservableProperty] private string summary = "";
    [ObservableProperty] private string error = "";
    [ObservableProperty] private List<TopologyItem> sockets = [];

    [RelayCommand]
    private async Task RefreshAsync()
    {
        Error = "";
        try
        {
            var diagram = await Task.Run(() => Build(CpuTopologyProvider.GetTopology()));
            Summary = diagram.Title;
            Sockets = diagram.Roots;
        }
        catch (Exception e)
        {
            Error = $"Could not refresh topology. {e.Message} Try Refresh again.";
        }
    }

    private static string Value(object? value) => value?.ToString() ?? "Unknown";

    private static string CacheLabel(CpuCache cache)
    {
        string size = cache.Bytes switch
        {
            0 => "Unknown",
            >= 1048576 => $"{cache.Bytes / 1048576d:0.##} MB",
            _ => $"{cache.Bytes / 1024d:0.##} KB"
        };
        return $"L{cache.Level} {cache.Kind} #{cache.Id} · {size}";
    }

    private static (string Title, List<TopologyItem> Roots) Build(CpuTopology topology)
    {
        var cpus = topology.Processors;
        string Count<T>(Func<LogicalCpu, T?> key) where T : struct =>
            cpus.Any(c => key(c) == null) ? "Unknown" : cpus.Select(key).Distinct().Count().ToString();
        var title = $"{topology.Model}\nSockets  {Count(c => c.Socket)}     NUMA nodes  {Count(c => c.Node)}     " +
                    $"Cores  {Count(c => c.Core)}     Logical CPUs  {cpus.Length}";
        bool multiple = cpus.Any(c => c.Address.Group != 0);
        string Name(CpuAddress a) => multiple ? $"G{a.Group} CPU {a.Index}" : $"CPU {a.Index}";
        var roots = new List<TopologyItem>();
        var caches = topology.Caches.OrderByDescending(c => c.Level).ThenBy(c => c.Id).ToArray();
        foreach (var socket in cpus.GroupBy(c => c.Socket))
        {
            var package = new TopologyItem($"Socket {Value(socket.Key)}", "Socket");
            roots.Add(package);
            foreach (var node in socket.GroupBy(c => c.Node))
            {
                var numa = new TopologyItem($"NUMA node {Value(node.Key)}", "Node");
                package.Children.Add(numa);
                foreach (var cpu in node)
                {
                    var relevant = caches.Where(k => k.Members.Contains(cpu.Address)).ToArray();
                    var parent = numa;
                    // Reuse only matching paths so crossing cache domains retain their membership.
                    foreach (var cache in relevant.Where(k => k.Level > 1))
                    {
                        var group = parent.Children.FirstOrDefault(i => i.Cache == cache);
                        if (group == null)
                        {
                            bool shared = cpus.Where(c => cache.Members.Contains(c.Address))
                                .Select(c => c.Core).Distinct().Count() > 1;
                            group = new(CacheLabel(cache) + (shared ? " (Shared)" : ""), $"L{cache.Level}") { Cache = cache };
                            parent.Children.Add(group);
                        }
                        parent = group;
                    }

                    var label = $"Core {Value(cpu.Core)}";
                    var card = cpu.Core == null ? null : parent.Children.FirstOrDefault(i => i.Label == label);
                    if (card == null)
                    {
                        card = new(label, "Core");
                        parent.Children.Add(card);
                    }

                    var target = card;
                    var first = relevant.Where(k => k.Level == 1).ToArray();
                    if (first.Length > 0)
                    {
                        var l1 = card.Children.FirstOrDefault(i => i.L1.SequenceEqual(first));
                        if (l1 == null)
                        {
                            l1 = new(string.Join("\n", first.Select(CacheLabel)), "L1") { L1 = first };
                            card.Children.Add(l1);
                        }
                        target = l1;
                    }

                    var siblings = cpus.Where(c => c.Core == cpu.Core && c != cpu).Select(c => Name(c.Address));
                    string Flag(int mask) => cpu.Set == null ? "Unknown" : (cpu.Set.Flags & mask) != 0 ? "Yes" : "No";
                    var lines = relevant.Reverse().Where(k => k.Members.Contains(cpu.Address)).Select(k =>
                        $"{CacheLabel(k)} · Line {(k.LineSize == 0 ? "Unknown" : $"{k.LineSize} B")} · " +
                        (k.Ways switch { 0 => "Unknown", 255 => "Fully associative", _ => $"{k.Ways}-way" }) +
                        $"\nShared by {string.Join(", ", k.Members.OrderBy(a => a.Group).ThenBy(a => a.Index).Select(Name))}");
                    target.Children.Add(new(Name(cpu.Address), "Tile")
                    {
                        Cpu = cpu,
                        Details = $"""
                            {Name(cpu.Address)} · {topology.Model}
                            Socket {Value(cpu.Socket)} · NUMA node {Value(cpu.Node)} · Core {Value(cpu.Core)}
                            Die {Value(cpu.Die)} · Module {Value(cpu.Module)}
                            Processor group {cpu.Address.Group} · Logical index {cpu.Address.Index}
                            Efficiency class {Value(cpu.Efficiency)}
                            SMT siblings {(cpu.Core == null ? "Unknown" : string.Join(", ", siblings.DefaultIfEmpty("None")))}

                            Cache hierarchy
                            {string.Join("\n", lines.DefaultIfEmpty("Unknown"))}

                            Windows CPU set ID {Value(cpu.Set?.Id)}
                            Parked {Flag(1)} · Allocated {Flag(2)} · Real-time {Flag(8)}
                            """
                    });
                }
            }
        }
        return (title, roots);
    }

    public void Highlight(LogicalCpu? cpu)
    {
        var related = new HashSet<CpuAddress>();
        void Visit(TopologyItem item, bool collect)
        {
            if (collect && (item.Cache != null || item.L1.Length > 0))
            {
                item.Highlighted = false;
                foreach (var cache in item.Cache is null ? item.L1 : new[] { item.Cache })
                {
                    if (cpu == null || !cache.Members.Contains(cpu.Address)) continue;
                    item.Highlighted = true;
                    related.UnionWith(cache.Members);
                }
            }
            if (!collect && item.Cpu is { } other)
                item.Highlighted = cpu != null && (other == cpu || related.Contains(other.Address)
                    || cpu.Core != null && cpu.Core == other.Core);
            foreach (var child in item.Children) Visit(child, collect);
        }
        foreach (var socket in Sockets) Visit(socket, true);
        foreach (var socket in Sockets) Visit(socket, false);
    }
}




