using System.Text.Json;
using System.Text.RegularExpressions;
using Shop.Agent.Contracts;

namespace Shop.Agent;

internal sealed class FixtureShoppingModel : IShoppingModel
{
    public IShoppingSession Start(ShoppingRequest request, bool hasDetailsTool) => new Session(request, hasDetailsTool);

    private sealed class Session : IShoppingSession
    {
        private readonly int _budget;
        private readonly bool _hasDetailsTool;
        private readonly Queue<string> _terms;
        private readonly List<CatalogPick> _selected = [];
        private readonly Queue<Guid> _details = new();
        private int _calls;
        private bool _readingDetails;

        public Session(ShoppingRequest request, bool hasDetailsTool)
        {
            _budget = request.BudgetMinor;
            _hasDetailsTool = hasDetailsTool;
            _terms = new Queue<string>(Regex.Matches(request.Question, @"\b(mug|notebook|bottle|tote|pouch|tumbler)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Select(match => match.Value.ToLowerInvariant()).Distinct().Take(3));
        }

        public string Provider => "Local fixture";
        public string Model => "workshop-fixture-v1";

        public Task<ModelStep> NextAsync(IReadOnlyList<ToolResult> results, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (!_readingDetails && results.SelectMany(result => result.Products).FirstOrDefault(candidate =>
                    _selected.Sum(item => item.PriceMinor) + candidate.PriceMinor <= _budget &&
                    _selected.All(item => item.Id != candidate.Id)) is { } product)
            {
                _selected.Add(product);
                _details.Enqueue(product.Id);
            }
            if (_terms.TryDequeue(out var term)) return Tool("search_products", new { query = term });
            _readingDetails = true;
            if (_hasDetailsTool && _details.TryDequeue(out var id)) return Tool("get_product_details", new { id });
            return Task.FromResult(new ModelStep([], _selected.Select(item => item.Id).ToArray()));
        }

        private Task<ModelStep> Tool(string name, object arguments) => Task.FromResult(new ModelStep(
            [new ToolCall($"fixture-{++_calls}", name, JsonSerializer.SerializeToElement(arguments))], []));
    }
}
