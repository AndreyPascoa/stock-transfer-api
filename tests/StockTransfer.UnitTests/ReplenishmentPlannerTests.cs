using StockTransfer.Application.Replenishment;

namespace StockTransfer.UnitTests
{
    public class ReplenishmentPlannerTests
    {
        private const int Cement = 1;
        private const int SorocabaCentro = 1;
        private const int SorocabaCampolim = 2;
        private const int Itu = 3;
        private const int SaoPaulo = 4;

        private static readonly List<StoreLocation> Stores = new List<StoreLocation>
        {
            new StoreLocation(SorocabaCentro, "Sorocaba"),
            new StoreLocation(SorocabaCampolim, "Sorocaba"),
            new StoreLocation(Itu, "Itu"),
            new StoreLocation(SaoPaulo, "Sao Paulo")
        };

        private readonly ReplenishmentPlanner _planner = new ReplenishmentPlanner();

        [Fact]
        public void PrefersStoresInTheSameCityAndKeepsTheirMinimum()
        {
            List<StockPosition> positions = new List<StockPosition>
            {
                new StockPosition(SorocabaCentro, Cement, Available: 120, MinimumQuantity: 100),
                new StockPosition(SorocabaCampolim, Cement, Available: 40, MinimumQuantity: 80),
                new StockPosition(SaoPaulo, Cement, Available: 500, MinimumQuantity: 200)
            };

            ReplenishmentSuggestion suggestion = Assert.Single(_planner.Plan(positions, Stores, new List<OpenTransfer>()));

            Assert.Equal(SorocabaCampolim, suggestion.StoreId);
            Assert.Equal(40, suggestion.Shortage);
            Assert.Collection(
                suggestion.Sources,
                first => Assert.Equal(new SuggestedSource(SorocabaCentro, 20, SameCity: true), first),
                second => Assert.Equal(new SuggestedSource(SaoPaulo, 20, SameCity: false), second));
            Assert.Equal(0, suggestion.Uncovered);
        }

        [Fact]
        public void CountsUnitsAlreadyOnTheWay()
        {
            List<StockPosition> positions = new List<StockPosition>
            {
                new StockPosition(SorocabaCampolim, Cement, Available: 40, MinimumQuantity: 80),
                new StockPosition(SaoPaulo, Cement, Available: 500, MinimumQuantity: 200)
            };
            List<OpenTransfer> openTransfers = new List<OpenTransfer>
            {
                new OpenTransfer(Cement, SaoPaulo, SorocabaCampolim, Quantity: 30, IsReserved: true)
            };

            ReplenishmentSuggestion suggestion = Assert.Single(_planner.Plan(positions, Stores, openTransfers));

            Assert.Equal(30, suggestion.Incoming);
            Assert.Equal(10, suggestion.Shortage);
        }

        [Fact]
        public void IgnoresStoresWhoseShortageIsAlreadyCovered()
        {
            List<StockPosition> positions = new List<StockPosition>
            {
                new StockPosition(Itu, Cement, Available: 20, MinimumQuantity: 60),
                new StockPosition(SaoPaulo, Cement, Available: 500, MinimumQuantity: 200)
            };
            List<OpenTransfer> openTransfers = new List<OpenTransfer>
            {
                new OpenTransfer(Cement, SaoPaulo, Itu, Quantity: 40, IsReserved: false)
            };

            Assert.Empty(_planner.Plan(positions, Stores, openTransfers));
        }

        [Fact]
        public void DoesNotOfferUnitsAlreadyRequestedFromTheStore()
        {
            List<StockPosition> positions = new List<StockPosition>
            {
                new StockPosition(SorocabaCentro, Cement, Available: 130, MinimumQuantity: 100),
                new StockPosition(SorocabaCampolim, Cement, Available: 70, MinimumQuantity: 80),
                new StockPosition(Itu, Cement, Available: 0, MinimumQuantity: 10)
            };
            List<OpenTransfer> openTransfers = new List<OpenTransfer>
            {
                new OpenTransfer(Cement, SorocabaCentro, Itu, Quantity: 25, IsReserved: false)
            };

            ReplenishmentSuggestion suggestion = Assert.Single(_planner.Plan(positions, Stores, openTransfers));

            Assert.Equal(SorocabaCampolim, suggestion.StoreId);
            Assert.Equal(new SuggestedSource(SorocabaCentro, 5, SameCity: true), Assert.Single(suggestion.Sources));
            Assert.Equal(5, suggestion.Uncovered);
        }

        [Fact]
        public void CoversTheLargestShortageFirstWhenSurplusIsScarce()
        {
            List<StockPosition> positions = new List<StockPosition>
            {
                new StockPosition(SaoPaulo, Cement, Available: 230, MinimumQuantity: 200),
                new StockPosition(SorocabaCampolim, Cement, Available: 70, MinimumQuantity: 80),
                new StockPosition(Itu, Cement, Available: 10, MinimumQuantity: 60)
            };

            IReadOnlyList<ReplenishmentSuggestion> suggestions = _planner.Plan(positions, Stores, new List<OpenTransfer>());

            Assert.Equal(new[] { Itu, SorocabaCampolim }, suggestions.Select(suggestion => suggestion.StoreId));
            Assert.Equal(30, suggestions[0].Sources.Sum(source => source.Quantity));
            Assert.Equal(20, suggestions[0].Uncovered);
            Assert.Empty(suggestions[1].Sources);
            Assert.Equal(10, suggestions[1].Uncovered);
        }
    }
}
