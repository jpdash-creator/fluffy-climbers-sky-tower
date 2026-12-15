using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FluffyClimbers.Economy
{
    /// <summary>Thrown by a strict <see cref="Catalog{T}"/> load when a file or an entry is bad (a lenient load skips the entry and records why).</summary>
    public sealed class CatalogException : Exception
    {
        public CatalogException(string catalog, string message) : base(catalog + ": " + message) { }
        public CatalogException(string catalog, string message, Exception inner) : base(catalog + ": " + message, inner) { }
    }

    /// <summary>
    /// GENERIC CORE (reusable by any game, no Fluffy Climbers names): a read-only, validated table of items found by a string id and listed in a stable order.
    /// Build it from objects (<see cref="Build"/>) or from a JSON array (<see cref="FromJson"/>); the item type, the id, the order key, the per-entry parser and the per-entry validator are hooks.
    /// An entry that fails parsing or validation, has an empty id or repeats an id is SKIPPED and written to <see cref="Skipped"/> (lenient, the default: a broken file never crashes a player),
    /// or throws <see cref="CatalogException"/> (strict: for tools and tests). Items with an equal order key keep the file order (stable). Pair it with <see cref="CatalogSource{T}"/> for a cached lazy load.
    /// </summary>
    public sealed class Catalog<T> where T : class
    {
        readonly List<T> all = new List<T>();
        readonly Dictionary<string, T> byId = new Dictionary<string, T>();
        readonly List<string> skipped = new List<string>();

        /// <summary>What this catalog is called in messages (usually the file name).</summary>
        public string Name { get; private set; }
        /// <summary>The items in order (order key, then file order).</summary>
        public IReadOnlyList<T> All { get { return all; } }
        public int Count { get { return all.Count; } }
        /// <summary>One line per skipped entry, "id or #index: reason" (empty when everything was accepted).</summary>
        public IReadOnlyList<string> Skipped { get { return skipped; } }

        Catalog(string name) { Name = name ?? ""; }

        /// <summary>The item with this id, or null.</summary>
        public T Get(string id)
        {
            T item;
            return id != null && byId.TryGetValue(id, out item) ? item : null;
        }

        public bool Contains(string id) { return id != null && byId.ContainsKey(id); }

        /// <summary>An empty catalog.</summary>
        public static Catalog<T> Empty(string name) { return new Catalog<T>(name); }

        /// <summary>
        /// Builds a catalog from items. <paramref name="orderOf"/> (null = keep the given order) sorts ascending and stably; <paramref name="validate"/> returns an error text or null.
        /// </summary>
        public static Catalog<T> Build(string name, IEnumerable<T> items, Func<T, string> idOf, Func<T, int> orderOf = null, Func<T, string> validate = null, bool strict = false)
        {
            var c = new Catalog<T>(name);
            if (items != null) foreach (T item in items) c.Add(item, c.all.Count + c.skipped.Count, idOf, validate, strict);
            c.SortStable(orderOf);
            return c;
        }

        /// <summary>
        /// Builds a catalog from a JSON array (or from the array under <paramref name="arrayKey"/> of a JSON object). <paramref name="parse"/> turns one entry into an item
        /// (it may return null or throw to reject the entry). Lenient: bad JSON gives an empty catalog with a note in <see cref="Skipped"/>.
        /// </summary>
        public static Catalog<T> FromJson(string name, string json, Func<JToken, T> parse, Func<T, string> idOf, Func<T, int> orderOf = null, Func<T, string> validate = null,
            bool strict = false, string arrayKey = null)
        {
            var c = new Catalog<T>(name);
            JArray arr;
            try
            {
                JToken root = JToken.Parse(json ?? "");
                arr = arrayKey == null ? root as JArray : (root as JObject) != null ? ((JObject)root)[arrayKey] as JArray : null;
                if (arr == null) return c.Fail(strict, arrayKey == null ? "the file is not a JSON array" : "no array '" + arrayKey + "'");
            }
            catch (JsonException e) { return c.Fail(strict, "invalid JSON: " + e.Message, e); }

            int index = 0;
            foreach (JToken t in arr)
            {
                T item = null;
                bool rejected = false;
                try { item = parse(t); }
                catch (Exception e) when (e is JsonException || e is FormatException || e is InvalidCastException || e is InvalidOperationException || e is ArgumentException)
                {
                    c.Reject(strict, "#" + index, "cannot read the entry: " + e.Message);
                    rejected = true;
                }
                if (item != null) c.Add(item, index, idOf, validate, strict);
                else if (!rejected) c.Reject(strict, "#" + index, "entry not accepted by the parser");
                index++;
            }
            c.SortStable(orderOf);
            return c;
        }

        Catalog<T> Fail(bool strict, string reason, Exception inner = null)
        {
            if (strict) throw inner != null ? new CatalogException(Name, reason, inner) : new CatalogException(Name, reason);
            skipped.Add("file: " + reason);
            return this;
        }

        void Reject(bool strict, string who, string reason)
        {
            if (strict) throw new CatalogException(Name, who + ": " + reason);
            skipped.Add(who + ": " + reason);
        }

        void Add(T item, int index, Func<T, string> idOf, Func<T, string> validate, bool strict)
        {
            string id = idOf(item);
            string who = string.IsNullOrEmpty(id) ? "#" + index : id;
            if (string.IsNullOrEmpty(id)) { Reject(strict, who, "empty id"); return; }
            if (byId.ContainsKey(id)) { Reject(strict, who, "repeated id"); return; }
            string error = validate != null ? validate(item) : null;
            if (error != null) { Reject(strict, who, error); return; }
            all.Add(item);
            byId[id] = item;
        }

        void SortStable(Func<T, int> orderOf)
        {
            if (orderOf == null || all.Count < 2) return;
            List<T> sorted = all.OrderBy(orderOf).ToList();   // LINQ OrderBy is stable
            all.Clear();
            all.AddRange(sorted);
        }
    }

    /// <summary>
    /// GENERIC CORE: the "load once, keep it" holder of a catalog. The loader is the hook (usually <c>() =&gt; Catalog&lt;T&gt;.FromJson(name, ContentTexts.Get(name), ...)</c>);
    /// <see cref="Value"/> runs it on first use, thread-safely, and returns the same instance afterwards. <see cref="Reset"/> drops the cache (tests, remote overrides).
    /// </summary>
    public sealed class CatalogSource<T> where T : class
    {
        readonly Func<T> load;
        readonly object gate = new object();
        T value;

        public CatalogSource(Func<T> load) { this.load = load; }

        public T Value
        {
            get
            {
                T v = value;
                if (v != null) return v;
                lock (gate) { return value ?? (value = load()); }
            }
        }

        public void Reset() { lock (gate) value = null; }
    }

    /// <summary>
    /// GENERIC CORE: where the text of a content file comes from. Name is the path below the content root without the extension, for example "economy/powerups".
    /// Order: the <see cref="Provider"/> hook when set (tests, remote content), then Unity Resources "Content/&lt;name&gt;" (a TextAsset copy under Assets/Resources/Content),
    /// then, outside Unity (dotnet tests, tools), the file Content/&lt;name&gt;.json found by walking up from the program folder. Missing file: <see cref="CatalogException"/> with the path tried.
    /// </summary>
    public static class ContentTexts
    {
        /// <summary>Optional override: returns the file text for a name, or null to fall through to the default sources.</summary>
        public static Func<string, string> Provider;

        public static string Get(string name)
        {
            if (Provider != null)
            {
                string t = Provider(name);
                if (t != null) return t;
            }
#if UNITY_2017_1_OR_NEWER
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("Content/" + name);
            if (asset == null) throw new CatalogException(name, "content file not found in Resources (Content/" + name + ")");
            return asset.text;
#else
            string rel = ("Content/" + name + ".json").Replace('/', System.IO.Path.DirectorySeparatorChar);
            string dir = AppContext.BaseDirectory;
            while (dir != null)
            {
                string path = System.IO.Path.Combine(dir, rel);
                if (System.IO.File.Exists(path)) return System.IO.File.ReadAllText(path);
                dir = System.IO.Path.GetDirectoryName(dir);
            }
            throw new CatalogException(name, "content file not found: " + rel);
#endif
        }
    }

    /// <summary>
    /// GENERIC CORE: small readers for the "one JSON object of tuning numbers" files (a table of prices, odds, ranges) that are not lists of items. Every reader names the file and the key in its
    /// <see cref="CatalogException"/>, so a broken or hand-edited file fails with a sentence instead of a null reference. Strict: these numbers drive money, so a bad file must not load half way.
    /// </summary>
    public static class ContentTable
    {
        /// <summary>The root object of the content file <paramref name="name"/> (see <see cref="ContentTexts"/>).</summary>
        public static JObject Load(string name)
        {
            try
            {
                var root = JToken.Parse(ContentTexts.Get(name)) as JObject;
                if (root == null) throw new CatalogException(name, "the file is not a JSON object");
                return root;
            }
            catch (JsonException e) { throw new CatalogException(name, "invalid JSON: " + e.Message, e); }
        }

        /// <summary>The array under <paramref name="key"/> of <paramref name="obj"/>; throws when it is missing or has fewer than <paramref name="minItems"/> entries.</summary>
        public static JArray Array(string name, JToken obj, string key, int minItems = 1)
        {
            var arr = obj[key] as JArray;
            if (arr == null || arr.Count < minItems) throw new CatalogException(name, "'" + key + "' must be an array with at least " + minItems + " entries");
            return arr;
        }

        /// <summary>A required whole number under <paramref name="key"/>.</summary>
        public static int Int(string name, JToken obj, string key)
        {
            JToken t = obj[key];
            if (t == null || t.Type != JTokenType.Integer) throw new CatalogException(name, "'" + key + "' must be a whole number");
            return (int)t;
        }

        /// <summary>A required decimal number under <paramref name="key"/>.</summary>
        public static double Number(string name, JToken obj, string key)
        {
            JToken t = obj[key];
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) throw new CatalogException(name, "'" + key + "' must be a number");
            return (double)t;
        }

        /// <summary>A required enum value written as its name (any case) under <paramref name="key"/>.</summary>
        public static TEnum Enum<TEnum>(string name, JToken obj, string key) where TEnum : struct
        {
            TEnum value;
            if (!System.Enum.TryParse((string)obj[key], true, out value)) throw new CatalogException(name, "'" + key + "' is not a " + typeof(TEnum).Name);
            return value;
        }
    }
}
