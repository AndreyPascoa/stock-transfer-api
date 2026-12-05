namespace StockTransfer.Application.Replenishment
{
    /// <summary>
    /// Finds stores below their minimum and suggests which stores can send the missing units.
    /// It only suggests: a person still creates and approves each transfer.
    /// </summary>
    /// <remarks>
    /// Rules:
    /// - Units already on the way to a store count as stock it will have.
    /// - A store only gives its surplus (what it has above its own minimum),
    ///   minus what other requests already asked from it.
    /// - Stores in the same city come first because the freight is cheaper.
    ///   Among them, the one with the largest surplus comes first.
    /// - The largest shortages are covered first.
    /// </remarks>
    public class ReplenishmentPlanner
    {
        public IReadOnlyList<ReplenishmentSuggestion> Plan(
            IReadOnlyCollection<StockPosition> positions,
            IReadOnlyCollection<StoreLocation> stores,
            IReadOnlyCollection<OpenTransfer> openTransfers)
        {
            Dictionary<int, string> cityByStore = stores.ToDictionary(store => store.StoreId, store => store.City);
            List<ReplenishmentSuggestion> suggestions = new List<ReplenishmentSuggestion>();

            foreach (IGrouping<int, StockPosition> product in positions.GroupBy(position => position.ProductId))
            {
                List<OpenTransfer> transfers = openTransfers.Where(transfer => transfer.ProductId == product.Key).ToList();
                Dictionary<int, int> remainingSurplus = CalculateSurplus(product, transfers);

                foreach (StockPosition position in FindShortages(product, transfers))
                {
                    int incoming = IncomingTo(position.StoreId, transfers);
                    int shortage = position.MinimumQuantity - position.Available - incoming;
                    List<SuggestedSource> sources = Allocate(position.StoreId, shortage, remainingSurplus, cityByStore);

                    suggestions.Add(new ReplenishmentSuggestion(
                        position.ProductId,
                        position.StoreId,
                        position.Available,
                        incoming,
                        position.MinimumQuantity,
                        shortage,
                        sources));
                }
            }

            return suggestions;
        }

        private static Dictionary<int, int> CalculateSurplus(IEnumerable<StockPosition> positions, List<OpenTransfer> transfers)
        {
            Dictionary<int, int> surplus = new Dictionary<int, int>();

            foreach (StockPosition position in positions)
            {
                int alreadyRequested = transfers
                    .Where(transfer => transfer.OriginStoreId == position.StoreId && !transfer.IsReserved)
                    .Sum(transfer => transfer.Quantity);

                int available = position.Available - position.MinimumQuantity - alreadyRequested;

                if (available > 0)
                    surplus[position.StoreId] = available;
            }

            return surplus;
        }

        private static IEnumerable<StockPosition> FindShortages(IEnumerable<StockPosition> positions, List<OpenTransfer> transfers)
        {
            return positions
                .Select(position => new
                {
                    Position = position,
                    Shortage = position.MinimumQuantity - position.Available - IncomingTo(position.StoreId, transfers)
                })
                .Where(item => item.Shortage > 0)
                .OrderByDescending(item => item.Shortage)
                .ThenBy(item => item.Position.StoreId)
                .Select(item => item.Position);
        }

        private static int IncomingTo(int storeId, List<OpenTransfer> transfers)
        {
            return transfers
                .Where(transfer => transfer.DestinationStoreId == storeId)
                .Sum(transfer => transfer.Quantity);
        }

        private static List<SuggestedSource> Allocate(
            int destinationStoreId,
            int shortage,
            Dictionary<int, int> remainingSurplus,
            Dictionary<int, string> cityByStore)
        {
            string destinationCity = cityByStore.GetValueOrDefault(destinationStoreId, string.Empty);
            List<SuggestedSource> sources = new List<SuggestedSource>();
            int missing = shortage;

            IEnumerable<int> donors = remainingSurplus.Keys
                .Where(storeId => storeId != destinationStoreId)
                .OrderByDescending(storeId => IsSameCity(storeId, destinationCity, cityByStore))
                .ThenByDescending(storeId => remainingSurplus[storeId])
                .ThenBy(storeId => storeId)
                .ToList();

            foreach (int donor in donors)
            {
                if (missing == 0)
                    break;

                int units = Math.Min(missing, remainingSurplus[donor]);

                if (units == 0)
                    continue;

                sources.Add(new SuggestedSource(donor, units, IsSameCity(donor, destinationCity, cityByStore)));
                remainingSurplus[donor] -= units;
                missing -= units;
            }

            return sources;
        }

        private static bool IsSameCity(int storeId, string city, Dictionary<int, string> cityByStore)
        {
            return string.Equals(cityByStore.GetValueOrDefault(storeId), city, StringComparison.OrdinalIgnoreCase);
        }
    }
}
