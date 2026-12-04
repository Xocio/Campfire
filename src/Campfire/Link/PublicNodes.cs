using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Campfire.Link.Runtime;
using Campfire.Localization;
using Campfire.Online;

namespace Campfire.Link
{
    /// <summary>One built-in public node. Pages show its region and provider, never its address.</summary>
    internal sealed class PublicNode
    {
        public PublicNode(string id, string url, string provider, bool limited = false)
        {
            Id = id;
            Url = url;
            Provider = provider;
            IsLimited = limited;
        }

        /// <summary>A node from the service list, with its region and network in Simplified, Traditional and English.</summary>
        public PublicNode(string id, string url, string provider, bool limited, string region, string regionTraditional, string regionEnglish)
            : this(id, url, provider, limited)
        {
            Region = region;
            RegionTraditional = regionTraditional;
            RegionEnglish = regionEnglish;
        }

        /// <summary>Stable name used in settings.</summary>
        public string Id { get; }

        public string Url { get; }

        public string Provider { get; }

        /// <summary>Whether the provider caps relayed traffic.</summary>
        public bool IsLimited { get; }

        /// <summary>Region and network from the service list, or <c>null</c> for a built-in node.</summary>
        public string Region { get; }

        public string RegionTraditional { get; }

        public string RegionEnglish { get; }

        /// <summary>Region and network in the display language.</summary>
        public string RegionText
        {
            get
            {
                if (string.IsNullOrEmpty(Region))
                    return Text.Get("Nodes.Region." + Id);
                if (Text.Language == AppLanguage.English)
                    return string.IsNullOrEmpty(RegionEnglish) ? Region : RegionEnglish;
                if (Text.IsTraditional)
                    return string.IsNullOrEmpty(RegionTraditional) ? Region : RegionTraditional;
                return Region;
            }
        }
    }

    internal enum NodeHealth
    {
        /// <summary>Not tested yet, or only custom nodes are in use.</summary>
        Unknown,
        Good,
        Slow,
        Down,
    }

    /// <summary>
    /// The built-in public nodes and their measured latency.
    /// </summary>
    internal static class PublicNodes
    {
        /// <summary>Results older than this are measured again when the list is shown.</summary>
        public static readonly TimeSpan Freshness = TimeSpan.FromMinutes(10);

        /// <summary>Round-trip time above which a node counts as slow.</summary>
        public const double HighLatencyMs = 150;

        private static readonly object Sync = new object();
        private static readonly Dictionary<string, double?> Latencies = new Dictionary<string, double?>();
        private static Task _test;

        /// <summary>
        /// Community nodes that relay traffic, from several providers. Used until the service list has been loaded once.
        /// </summary>
        private static readonly IReadOnlyList<PublicNode> BuiltIn = new[]
        {
            new PublicNode("sh-ct", "tcp://225284.xyz:11010", "海波"),
            new PublicNode("xm-ct", "tcp://easytier.weiai.org.cn:11010", "为爱，唯爱"),
            new PublicNode("cq-cm", "tcp://183.230.36.171:11010", "Just the Two of Us"),
            new PublicNode("zz-bgp", "udp://et.basd1.de:11010", "宇智波.希"),
            new PublicNode("sh-bgp", "tcp://et.sumnight.top:11010", "夏夜", limited: true),
            new PublicNode("cn-eo", "wss://et.chinokou.cn", "ChinoKou"),
            new PublicNode("yn-cu", "https://et-public.lctn.top", "凉城听暖"),
            new PublicNode("intl-cf", "wss://et.xn--6kr850c.com", "林然"),
            new PublicNode("intl-wk", "https://etnode.zkitefly.eu.org/node2", "zkitefly"),
        };

        private static readonly Regex NodeId = new Regex("^[a-z0-9][a-z0-9-]{0,31}$");

        /// <summary>The service list is fetched again after this time.</summary>
        private static readonly TimeSpan ListFreshness = TimeSpan.FromHours(6);

        private static IReadOnlyList<PublicNode> _all = LoadSavedList() ?? BuiltIn;
        private static DateTime? _listFetchedAt;

        /// <summary>The nodes offered in settings and used by rooms: the last service list, or the built-in one.</summary>
        public static IReadOnlyList<PublicNode> All => _all;

        /// <summary>Raised on the UI thread or a worker thread whenever a result or the testing state changes.</summary>
        public static event EventHandler Changed;

        /// <summary>Raised on a worker thread when <see cref="All"/> was replaced by a different list.</summary>
        public static event EventHandler ListChanged;

        private static string SavedListPath => Path.Combine(LinkSettings.DataDirectory, "nodes.json");

        /// <summary>Loads the node list from the service when the last one is older than six hours.</summary>
        public static async Task RefreshListAsync()
        {
            if (!OnlineService.IsAvailable || _listFetchedAt.HasValue && DateTime.Now - _listFetchedAt.Value < ListFreshness)
                return;
            string text;
            try
            {
                using (var timeout = new CancellationTokenSource())
                using (var response = await OnlineService.Client.GetAsync(OnlineService.BaseUrl + "/v1/nodes",
                           OnlineService.WithTimeout(timeout)).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode)
                        return;
                    text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                return;
            }

            var list = ParseList(text);
            if (list == null)
                return;
            _listFetchedAt = DateTime.Now;
            try
            {
                Directory.CreateDirectory(LinkSettings.DataDirectory);
                File.WriteAllText(SavedListPath, text, new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
            }
            Replace(list);
        }

        private static IReadOnlyList<PublicNode> LoadSavedList()
        {
            try
            {
                return File.Exists(SavedListPath) ? ParseList(File.ReadAllText(SavedListPath, Encoding.UTF8)) : null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>Reads the service list; returns <c>null</c> when it is malformed or holds no usable node.</summary>
        private static IReadOnlyList<PublicNode> ParseList(string text)
        {
            if (!(Json.TryParse(text) is Dictionary<string, object> json) || !json.TryGetValue("nodes", out var value) || !(value is object[] items))
                return null;
            var nodes = new List<PublicNode>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items.OfType<Dictionary<string, object>>())
            {
                string id = item.TryGetValue("id", out var i) ? i as string : null;
                string url = item.TryGetValue("url", out var u) ? u as string : null;
                string provider = item.TryGetValue("provider", out var p) ? p as string : null;
                var region = item.TryGetValue("region", out var r) ? r as Dictionary<string, object> : null;
                string zh = region != null && region.TryGetValue("zh", out var z) ? z as string : null;
                if (id == null || !NodeId.IsMatch(id) || !seen.Add(id) || string.IsNullOrEmpty(provider) || string.IsNullOrEmpty(zh)
                    || LinkSettings.ParseNodes(url, out var invalid).Count != 1 || invalid.Count > 0)
                    continue;
                string hant = region.TryGetValue("hant", out var h) ? h as string : null;
                string en = region.TryGetValue("en", out var e) ? e as string : null;
                bool limited = item.TryGetValue("limited", out var l) && l is bool flag && flag;
                nodes.Add(new PublicNode(id, url, provider, limited, zh, hant, en));
            }
            return nodes.Count > 0 ? nodes : null;
        }

        /// <summary>Puts a new list in place; test results of nodes whose address changed are dropped.</summary>
        private static void Replace(IReadOnlyList<PublicNode> list)
        {
            var old = _all;
            bool same = old.Count == list.Count && old.Zip(list, (a, b) => a.Id == b.Id && a.Url == b.Url && a.Provider == b.Provider
                && a.IsLimited == b.IsLimited && a.Region == b.Region && a.RegionTraditional == b.RegionTraditional
                && a.RegionEnglish == b.RegionEnglish).All(x => x);
            if (same)
                return;

            var kept = new HashSet<string>(list.Select(n => n.Id + " " + n.Url), StringComparer.Ordinal);
            lock (Sync)
            {
                foreach (var node in old.Where(n => !kept.Contains(n.Id + " " + n.Url)))
                    Latencies.Remove(node.Id);
                _all = list;
            }
            ListChanged?.Invoke(null, EventArgs.Empty);
            Evaluate();
            Changed?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>When the last complete test finished, or <c>null</c> before the first one.</summary>
        public static DateTime? TestedAt { get; private set; }

        /// <summary>How the enabled nodes did in the last complete test; kept while a new test runs.</summary>
        public static NodeHealth Health { get; private set; }

        /// <summary>Lowest latency among the enabled nodes in the last complete test.</summary>
        public static double? BestLatency { get; private set; }

        public static bool IsTesting
        {
            get
            {
                lock (Sync)
                    return _test != null;
            }
        }

        /// <summary>Whether <paramref name="node"/> has been measured, and its latency in milliseconds if it answered.</summary>
        public static bool TryGetLatency(PublicNode node, out double? latency)
        {
            lock (Sync)
                return Latencies.TryGetValue(node.Id, out latency);
        }

        /// <summary>Test results up to this age are used by <see cref="Pick"/>.</summary>
        public static readonly TimeSpan PickFreshness = TimeSpan.FromMinutes(60);

        /// <summary>
        /// The nodes of <paramref name="enabled"/> a room connects to. With a recent complete test: the ones that
        /// answered, fastest first and capped nodes last, or all of them when none answered. Without one: all of them
        /// in their usual order.
        /// </summary>
        public static IReadOnlyList<PublicNode> Pick(IReadOnlyList<PublicNode> enabled)
        {
            if (TestedAt == null || DateTime.Now - TestedAt.Value > PickFreshness || IsTesting)
                return enabled;

            var measured = new List<(PublicNode Node, double Latency)>();
            int skipped = 0;
            lock (Sync)
            {
                foreach (var node in enabled)
                {
                    if (!Latencies.TryGetValue(node.Id, out double? latency))
                        measured.Add((node, double.MaxValue));
                    else if (latency.HasValue)
                        measured.Add((node, latency.Value));
                    else
                        skipped++;
                }
            }
            if (measured.Count == 0)
                return enabled;
            if (skipped > 0)
                LinkLog.Info($"Leaving out {skipped} relay node(s) that did not answer the last test.");
            return measured.OrderBy(m => m.Node.IsLimited ? 1 : 0).ThenBy(m => m.Latency).Select(m => m.Node).ToList();
        }

        /// <summary>Measures every node at once. A test that is already running is joined rather than repeated.</summary>
        public static Task TestAsync()
        {
            lock (Sync)
            {
                if (_test == null)
                    _test = RunTestAsync();
                return _test;
            }
        }

        /// <summary>Works out <see cref="Health"/> again, for instance after the choice of nodes changed.</summary>
        public static void Evaluate()
        {
            if (TestedAt == null)
                return;

            List<double?> results;
            lock (Sync)
                results = All.Where(LinkSettings.IsNodeEnabled)
                    .Where(n => Latencies.ContainsKey(n.Id))
                    .Select(n => Latencies[n.Id])
                    .ToList();

            var reachable = results.Where(l => l.HasValue).Select(l => l.Value).ToList();
            BestLatency = reachable.Count > 0 ? reachable.Min() : (double?)null;
            Health = results.Count == 0 ? NodeHealth.Unknown
                : BestLatency == null ? NodeHealth.Down
                : BestLatency <= HighLatencyMs ? NodeHealth.Good
                : NodeHealth.Slow;
            Changed?.Invoke(null, EventArgs.Empty);
        }

        private static async Task RunTestAsync()
        {
            lock (Sync)
                Latencies.Clear();
            Changed?.Invoke(null, EventArgs.Empty);
            try
            {
                await EasyTierPackage.InstallAsync(null, CancellationToken.None).ConfigureAwait(false);
                await Task.WhenAll(_all.Select(async node =>
                {
                    double? latency = await NodeProbe.MeasureAsync(node.Url, CancellationToken.None).ConfigureAwait(false);
                    lock (Sync)
                        Latencies[node.Id] = latency;
                    Changed?.Invoke(null, EventArgs.Empty);
                })).ConfigureAwait(false);
                TestedAt = DateTime.Now;
                Evaluate();
            }
            catch (Exception ex)
            {
                LinkLog.Warn("Node test failed: " + ex.Message);
                throw;
            }
            finally
            {
                lock (Sync)
                    _test = null;
                Changed?.Invoke(null, EventArgs.Empty);
            }
        }
    }
}
