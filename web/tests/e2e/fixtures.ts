import type { Page, Route } from "@playwright/test";

// These responses exercise the browser UI. They do not replace the API integration tests.
export const stores = [
  { id: 1, code: "SOR01", name: "Sorocaba Centro", city: "Sorocaba" },
  { id: 2, code: "SOR02", name: "Sorocaba Campolim", city: "Sorocaba" },
  { id: 3, code: "ITU01", name: "Itu", city: "Itu" },
  { id: 4, code: "SPO01", name: "Sao Paulo Lapa", city: "Sao Paulo" },
];

export const products = [
  { id: 1, sku: "CEM-50", name: "Portland Cement 50kg" },
  { id: 2, sku: "ARG-20", name: "Tile Adhesive 20kg" },
];

export const suggestions = [
  {
    productId: 1,
    sku: "CEM-50",
    product: "Portland Cement 50kg",
    storeId: 2,
    store: "Sorocaba Campolim",
    available: 40,
    incoming: 0,
    minimumQuantity: 80,
    shortage: 40,
    sources: [
      { originStoreId: 1, originStore: "Sorocaba Centro", city: "Sorocaba", sameCity: true, quantity: 40 },
    ],
    uncovered: 0,
  },
  {
    productId: 2,
    sku: "ARG-20",
    product: "Tile Adhesive 20kg",
    storeId: 3,
    store: "Itu",
    available: 5,
    incoming: 0,
    minimumQuantity: 30,
    shortage: 25,
    sources: [
      { originStoreId: 4, originStore: "Sao Paulo Lapa", city: "Sao Paulo", sameCity: false, quantity: 10 },
    ],
    uncovered: 15,
  },
];

export const productStock = [
  { storeId: 4, store: "Sao Paulo Lapa", city: "Sao Paulo", quantity: 500, reserved: 0, available: 500, minimumQuantity: 200, pendingOutgoing: 0, canSend: 500, surplus: 300 },
  { storeId: 1, store: "Sorocaba Centro", city: "Sorocaba", quantity: 120, reserved: 0, available: 120, minimumQuantity: 100, pendingOutgoing: 0, canSend: 120, surplus: 20 },
  { storeId: 2, store: "Sorocaba Campolim", city: "Sorocaba", quantity: 40, reserved: 0, available: 40, minimumQuantity: 80, pendingOutgoing: 0, canSend: 40, surplus: 0 },
  { storeId: 3, store: "Itu", city: "Itu", quantity: 10, reserved: 10, available: 0, minimumQuantity: 60, pendingOutgoing: 0, canSend: 0, surplus: 0 },
];

function transfer(id: number, status: string, history: { status: string; note?: string }[]) {
  return {
    id,
    productId: 1,
    sku: "CEM-50",
    originStoreId: 1,
    originStore: "Sorocaba Centro",
    destinationStoreId: 2,
    destinationStore: "Sorocaba Campolim",
    quantity: 20,
    status,
    requestedAt: "2026-12-05T12:00:00Z",
    updatedAt: "2026-12-05T12:00:00Z",
    history: history.map((step, index) => ({
      status: step.status,
      occurredAt: `2026-12-05T1${index + 2}:00:00Z`,
      note: step.note ?? null,
    })),
  };
}

export const transfers = [
  transfer(3, "Requested", [{ status: "Requested", note: "Promoção de fim de semana" }]),
  transfer(2, "InTransit", [{ status: "Requested" }, { status: "Approved" }, { status: "InTransit" }]),
  transfer(1, "Received", [
    { status: "Requested" },
    { status: "Approved" },
    { status: "InTransit" },
    { status: "Received" },
  ]),
];

export const storeStock = [
  { storeId: 2, productId: 1, sku: "CEM-50", product: "Portland Cement 50kg", quantity: 40, reserved: 0, available: 40, minimumQuantity: 80, belowMinimum: true },
  { storeId: 2, productId: 2, sku: "ARG-20", product: "Tile Adhesive 20kg", quantity: 95, reserved: 20, available: 75, minimumQuantity: 40, belowMinimum: false },
];

export type Sent = { method: string; path: string; body: unknown };

type Handler = (route: Route, sent: Sent) => Promise<void> | void;

export async function mockApi(page: Page, overrides: Record<string, Handler> = {}) {
  const sent: Sent[] = [];
  await page.route("**/api/**", async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname.replace(/^\/api/, "");
    const call = { method: request.method(), path, body: request.postDataJSON() };
    sent.push(call);
    const override = overrides[`${call.method} ${path}`];
    if (override) return override(route, call);

    if (call.method === "GET") {
      if (path === "/stores") return route.fulfill({ json: stores });
      if (path === "/products") return route.fulfill({ json: products });
      if (path === "/replenishment/suggestions") return route.fulfill({ json: suggestions });
      if (path === "/transfers") {
        const status = url.searchParams.get("status");
        return route.fulfill({
          json: status ? transfers.filter((item) => item.status === status) : transfers,
        });
      }
      if (/^\/products\/\d+\/stock$/.test(path)) return route.fulfill({ json: productStock });
      if (/^\/stores\/\d+\/stock$/.test(path)) return route.fulfill({ json: storeStock });
    }
    if (call.method === "POST" && path === "/transfers")
      return route.fulfill({ status: 201, json: { ...transfers[0], id: 9 } });
    if (call.method === "POST" && /^\/transfers\/\d+\/\w+$/.test(path))
      return route.fulfill({ json: transfers[0] });
    if (call.method === "PUT") return route.fulfill({ json: storeStock[1] });

    throw new Error(`Unexpected API request in browser test: ${call.method} ${path}`);
  });
  return sent;
}
