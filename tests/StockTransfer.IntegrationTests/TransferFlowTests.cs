using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using StockTransfer.Application.Dtos;
using StockTransfer.Domain.Entities;

namespace StockTransfer.IntegrationTests
{
    public class TransferFlowTests : IClassFixture<ApiFactory>
    {
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly HttpClient _client;

        public TransferFlowTests(ApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task MovesStockFromOneStoreToAnother()
        {
            StoreResponse origin = await CreateStore("Sorocaba");
            StoreResponse destination = await CreateStore("Sorocaba");
            ProductResponse product = await CreateProduct();
            await SetStock(origin.Id, product.Id, quantity: 100, minimum: 20);

            TransferResponse transfer = await Send<TransferResponse>(HttpMethod.Post, "api/transfers",
                new CreateTransferRequest(product.Id, origin.Id, destination.Id, 30, "Weekend promotion"), HttpStatusCode.Created);
            Assert.Equal(TransferStatus.Requested, transfer.Status);

            await Send<TransferResponse>(HttpMethod.Post, $"api/transfers/{transfer.Id}/approve", null, HttpStatusCode.OK);
            StockItemResponse reserved = await GetStock(origin.Id, product.Id);
            Assert.Equal(30, reserved.Reserved);
            Assert.Equal(70, reserved.Available);

            await Send<TransferResponse>(HttpMethod.Post, $"api/transfers/{transfer.Id}/ship", null, HttpStatusCode.OK);
            TransferResponse received = await Send<TransferResponse>(HttpMethod.Post, $"api/transfers/{transfer.Id}/receive", null, HttpStatusCode.OK);

            Assert.Equal(TransferStatus.Received, received.Status);
            Assert.Equal(4, received.History.Count);
            Assert.Equal(70, (await GetStock(origin.Id, product.Id)).Quantity);
            Assert.Equal(30, (await GetStock(destination.Id, product.Id)).Quantity);
        }

        [Fact]
        public async Task RefusesATransferBiggerThanTheAvailableStock()
        {
            StoreResponse origin = await CreateStore("Itu");
            StoreResponse destination = await CreateStore("Sorocaba");
            ProductResponse product = await CreateProduct();
            await SetStock(origin.Id, product.Id, quantity: 10, minimum: 0);

            HttpResponseMessage response = await _client.PostAsJsonAsync("api/transfers",
                new CreateTransferRequest(product.Id, origin.Id, destination.Id, 11, null), Json);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        [Fact]
        public async Task CannotShipARequestThatWasNotApproved()
        {
            StoreResponse origin = await CreateStore("Itu");
            StoreResponse destination = await CreateStore("Itu");
            ProductResponse product = await CreateProduct();
            await SetStock(origin.Id, product.Id, quantity: 10, minimum: 0);
            TransferResponse transfer = await Send<TransferResponse>(HttpMethod.Post, "api/transfers",
                new CreateTransferRequest(product.Id, origin.Id, destination.Id, 5, null), HttpStatusCode.Created);

            HttpResponseMessage response = await _client.PostAsync($"api/transfers/{transfer.Id}/ship", null);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task CancellingAnApprovedTransferReleasesTheStock()
        {
            StoreResponse origin = await CreateStore("Votorantim");
            StoreResponse destination = await CreateStore("Sorocaba");
            ProductResponse product = await CreateProduct();
            await SetStock(origin.Id, product.Id, quantity: 40, minimum: 0);
            TransferResponse transfer = await Send<TransferResponse>(HttpMethod.Post, "api/transfers",
                new CreateTransferRequest(product.Id, origin.Id, destination.Id, 15, null), HttpStatusCode.Created);
            await Send<TransferResponse>(HttpMethod.Post, $"api/transfers/{transfer.Id}/approve", null, HttpStatusCode.OK);

            TransferResponse cancelled = await Send<TransferResponse>(HttpMethod.Post, $"api/transfers/{transfer.Id}/cancel", null, HttpStatusCode.OK);

            Assert.Equal(TransferStatus.Cancelled, cancelled.Status);
            Assert.Equal(40, (await GetStock(origin.Id, product.Id)).Available);
        }

        [Fact]
        public async Task ReturnsNotFoundForAnUnknownTransfer()
        {
            HttpResponseMessage response = await _client.GetAsync("api/transfers/99999");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task ValidatesTheRequestBody()
        {
            HttpResponseMessage response = await _client.PostAsJsonAsync("api/transfers",
                new CreateTransferRequest(0, 1, 2, 0, null), Json);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task SuggestsWhereToBringStockFrom()
        {
            StoreResponse needy = await CreateStore("Campinas");
            StoreResponse neighbour = await CreateStore("Campinas");
            StoreResponse farAway = await CreateStore("Santos");
            ProductResponse product = await CreateProduct();
            await SetStock(needy.Id, product.Id, quantity: 5, minimum: 50);
            await SetStock(neighbour.Id, product.Id, quantity: 80, minimum: 50);
            await SetStock(farAway.Id, product.Id, quantity: 300, minimum: 100);

            List<ReplenishmentSuggestionResponse> suggestions = await Send<List<ReplenishmentSuggestionResponse>>(
                HttpMethod.Get, $"api/replenishment/suggestions?productId={product.Id}", null, HttpStatusCode.OK);

            ReplenishmentSuggestionResponse suggestion = Assert.Single(suggestions);
            Assert.Equal(needy.Id, suggestion.StoreId);
            Assert.Equal(45, suggestion.Shortage);
            Assert.Equal(neighbour.Id, suggestion.Sources[0].OriginStoreId);
            Assert.Equal(30, suggestion.Sources[0].Quantity);
            Assert.Equal(farAway.Id, suggestion.Sources[1].OriginStoreId);
            Assert.Equal(15, suggestion.Sources[1].Quantity);
        }

        [Fact]
        public async Task ShowsHowMuchEachStoreCanSendOfAProduct()
        {
            StoreResponse origin = await CreateStore("Sorocaba");
            StoreResponse destination = await CreateStore("Sorocaba");
            ProductResponse product = await CreateProduct();
            await SetStock(origin.Id, product.Id, quantity: 100, minimum: 60);
            await SetStock(destination.Id, product.Id, quantity: 10, minimum: 50);
            await Send<TransferResponse>(HttpMethod.Post, "api/transfers",
                new CreateTransferRequest(product.Id, origin.Id, destination.Id, 15, null), HttpStatusCode.Created);

            List<ProductStockResponse> stock = await Send<List<ProductStockResponse>>(
                HttpMethod.Get, $"api/products/{product.Id}/stock", null, HttpStatusCode.OK);

            ProductStockResponse first = stock[0];
            Assert.Equal(origin.Id, first.StoreId);
            Assert.Equal(15, first.PendingOutgoing);
            Assert.Equal(85, first.CanSend);
            Assert.Equal(25, first.Surplus);
            Assert.Equal(0, stock[1].Surplus);
        }

        private async Task<StoreResponse> CreateStore(string city)
        {
            string code = Guid.NewGuid().ToString("N")[..8];
            return await Send<StoreResponse>(HttpMethod.Post, "api/stores",
                new CreateStoreRequest(code, $"Store {code}", city), HttpStatusCode.Created);
        }

        private async Task<ProductResponse> CreateProduct()
        {
            string sku = Guid.NewGuid().ToString("N")[..10];
            return await Send<ProductResponse>(HttpMethod.Post, "api/products",
                new CreateProductRequest(sku, $"Product {sku}"), HttpStatusCode.Created);
        }

        private async Task SetStock(int storeId, int productId, int quantity, int minimum)
        {
            await Send<StockItemResponse>(HttpMethod.Put, $"api/stores/{storeId}/stock/{productId}",
                new SetStockRequest(quantity, minimum), HttpStatusCode.OK);
        }

        private async Task<StockItemResponse> GetStock(int storeId, int productId)
        {
            List<StockItemResponse> stock = await Send<List<StockItemResponse>>(
                HttpMethod.Get, $"api/stores/{storeId}/stock", null, HttpStatusCode.OK);
            return stock.Single(item => item.ProductId == productId);
        }

        private async Task<T> Send<T>(HttpMethod method, string url, object? body, HttpStatusCode expected)
        {
            using HttpRequestMessage request = new HttpRequestMessage(method, url);

            if (body != null)
            {
                request.Content = JsonContent.Create(body, body.GetType(), options: Json);
            }

            HttpResponseMessage response = await _client.SendAsync(request);
            string content = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == expected, $"{method} {url} returned {(int)response.StatusCode}: {content}");

            return JsonSerializer.Deserialize<T>(content, Json)!;
        }
    }
}
